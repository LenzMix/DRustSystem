using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using HarmonyLib;
using SDG.Unturned;
using System;
using System.Linq;

namespace DRustSystem
{
    /// <summary>
    /// Зеркалирование:
    /// - PAGE 0 → PAGE 2 (x=0,y=0)
    /// - PAGE 1 → PAGE 2 (x=2,y=0)
    /// - Обратно: PAGE 2 (x=0,y=0) → PAGE 0, PAGE 2 (x=2,y=0) → PAGE 1
    /// - Синхронизация amount/quality/state обе стороны.
    /// 
    /// ВАЖНО: не использовать Receive* (клиентские), только server-side: update*/send*.
    /// </summary>
    internal static class HotbarMirror
    {
        // Анти-петля на время внутренних правок
        [ThreadStatic] private static bool _suppress;

        private static readonly byte PAGE_PRIMARY = 0;
        private static readonly byte PAGE_SECONDARY = 1;
        private static readonly byte PAGE_HANDS = 2;
        private static readonly byte[] EXTRA_X = new byte[] { 4, 6, 8, 10 };

        private static readonly (byte page, byte x, byte y) MirrorSlotPrimary = (PAGE_HANDS, 0, 0);
        private static readonly (byte page, byte x, byte y) MirrorSlotSecondary = (PAGE_HANDS, 2, 0);

        // Public API для патчей
        public static void OnItemAdded(PlayerInventory inv, Item item, byte page, byte x, byte y, byte rot)
        {
            if (_suppress) return;

            // Первичное добавление в 0/1 → отзеркалить в Page2
            if (page == PAGE_PRIMARY || page == PAGE_SECONDARY)
            {
                var mirror = (page == PAGE_PRIMARY) ? MirrorSlotPrimary : MirrorSlotSecondary;
                MirrorInto(inv, item, mirror.page, mirror.x, mirror.y);
                return;
            }

            // Добавление в PAGE 2 только если это один из зеркальных слотов (x=0 или 2; y=0)
            if (page == PAGE_HANDS && y == 0 && (x == 0 || x == 2))
            {
                byte targetPage = (x == 0) ? PAGE_PRIMARY : PAGE_SECONDARY;

                var asset = item.GetAsset();
                if (asset != null) // фильтр: можно ли использовать
                {
                    MirrorInto(inv, item, targetPage, 0, 0, forceSlot: true); // Primary/Secondary — всегда (0,0)
                }
                else
                {
                    // Если предмет не подходит для Primary/Secondary — удаляем зеркальную попытку
                    RemoveIfExists(inv, targetPage, x, y);
                }
                return;
            }

            if (page == PAGE_HANDS && y == 0 && (x % 2 == 0) && x > 2)
            {
                var asset = item.GetAsset();
                if (asset != null && asset.canPlayerEquip) // фильтр: можно ли использовать
                {
                }
            }
        }

        public static void OnItemRemoved(PlayerInventory inv, byte page, byte index)
        {
            if (_suppress) return;

            // Удалили из Primary/Secondary → снести зеркало в Page2
            if (page == PAGE_PRIMARY || page == PAGE_SECONDARY)
            {
                var mirror = (page == PAGE_PRIMARY) ? MirrorSlotPrimary : MirrorSlotSecondary;
                RemoveIfExists(inv, mirror.page, mirror.x, mirror.y);
                return;
            }

            // Удалили из PAGE 2 зеркальный слот → снести из Primary/Secondary
            if (page == PAGE_HANDS)
            {
                var jar = SafeGet(inv, page, index); // уже удалён — index невалиден; работаем по координатам через копию
                if (jar == null) return; // ничего не знаем — выходим

                if (jar.y == 0 && (jar.x == 0 || jar.x == 2))
                {
                    byte targetPage = (jar.x == 0) ? PAGE_PRIMARY : PAGE_SECONDARY;
                    ClearPageSlot(inv, targetPage);
                }
            }
        }

        public static void OnSwap(PlayerInventory inv, byte page0, byte x0, byte y0, byte page1, byte x1, byte y1)
        {
            if (_suppress) return;

            // Любой swap, затрагивающий Primary/Secondary или зеркальные ячейки, пересобираем зеркала по факту
            ResyncPair(inv, PAGE_PRIMARY, MirrorSlotPrimary);
            ResyncPair(inv, PAGE_SECONDARY, MirrorSlotSecondary);
        }

        public static void OnStateChanged(PlayerInventory inv, byte page, byte x, byte y)
        {
            if (_suppress) return;

            // Синхронизация состояния — двусторонняя
            // Если изменился Primary → протолкнуть в его зеркало
            if (page == PAGE_PRIMARY || page == PAGE_SECONDARY)
            {
                var sourceJar = GetByXY(inv, page, x, y);
                if (sourceJar == null) return;

                var mirror = (page == PAGE_PRIMARY) ? MirrorSlotPrimary : MirrorSlotSecondary;
                var mirrorJar = GetByXY(inv, mirror.page, mirror.x, mirror.y);
                if (mirrorJar == null) return;

                var src = GetByXY(inv, page, x, y);
                if (src != null) CopyStateByXY(inv, src, mirror.page, mirror.x, mirror.y);
                return;
            }

            // Если изменился один из зеркальных в PAGE2 → протолкнуть в соответствующий основной
            if (page == PAGE_HANDS && y == 0 && (x == 0 || x == 2))
            {
                byte targetPage = (x == 0) ? PAGE_PRIMARY : PAGE_SECONDARY;

                var src = GetByXY(inv, PAGE_HANDS, x, y);
                var dst = GetByXY(inv, targetPage, 0, 0);
                if (src == null || dst == null) return;

                if (src != null) CopyStateByXY(inv, src, targetPage, 0, 0);
            }
        }

        // ============================ ВНУТРЕННЕЕ ============================

        private static ItemJar GetByXY(PlayerInventory inv, byte page, byte x, byte y)
        {
            if (page >= inv.items.Count()) return null;
            return inv.items[page]?.items.FirstOrDefault(it => it.x == x && it.y == y);
        }

        private static ItemJar SafeGet(PlayerInventory inv, byte page, byte index)
        {
            if (page >= inv.items.Count()) return null;
            if (index == byte.MaxValue) return null;
            var items = inv.items[page];
            if (items == null) return null;
            if (index >= items.items.Count) return null;
            return items.getItem(index);
        }

        internal static void RemoveIfExists(PlayerInventory inv, byte page, byte x, byte y)
        {
            if (page >= inv.items.Count()) return;
            var items = inv.items[page];
            if (items == null) return;

            var jar = items.items.FirstOrDefault(it => it.x == x && it.y == y);
            if (jar == null) return;

            WithSuppress(() =>
            {
                var idx = items.getIndex(x, y);
                if (idx != byte.MaxValue)
                {
                    items.removeItem(idx);
                    // перетащили “в никуда” (валидная сигнатура):
                    inv.sendDragItem(page, x, y, byte.MaxValue, byte.MaxValue, byte.MaxValue, 0);
                }
            });
        }


        private static void MirrorInto(PlayerInventory inv, Item item, byte page, byte x, byte y, bool forceSlot = false)
        {
            if (page >= inv.items.Count()) return;

            WithSuppress(() =>
            {
                // 1) снести, что было
                RemoveIfExists(inv, page, x, y);

                // 2) положить
                var rot = (byte)0;
                inv.items[page].addItem(x, y, rot, item);
                inv.sendUpdateInvState(page, x, y, item.state);
                inv.sendUpdateAmount(page, x, y, item.amount);
                inv.sendUpdateQuality(page, x, y, item.quality);

                // 3) если кладём в Primary/Secondary (forceSlot), убедиться, что там ровно (0,0)
                if (forceSlot && page < PlayerInventory.SLOTS)
                {
                    inv.player.equipment.sendSlot(page);
                }
            });
        }

        internal static void ClearPageSlot(PlayerInventory inv, byte page)
        {
            if (page >= inv.items.Count()) return;
            var items = inv.items[page];
            if (items == null || items.getItemCount() == 0) return;

            WithSuppress(() =>
            {
                // в слот-страницах предмет обычно лежит один, возьмём его координаты
                var jar = items.items[0];
                var idx = items.getIndex(jar.x, jar.y);
                if (idx != byte.MaxValue)
                {
                    items.removeItem(idx);
                    inv.sendDragItem(page, jar.x, jar.y, byte.MaxValue, byte.MaxValue, byte.MaxValue, 0);
                }
            });
        }

        private static void ResyncPair(PlayerInventory inv, byte mainPage, (byte page, byte x, byte y) mirror)
        {
            var mainJar = GetByXY(inv, mainPage, 0, 0);
            var mirrorJar = GetByXY(inv, mirror.page, mirror.x, mirror.y);

            if (mainJar == null && mirrorJar == null) return;

            if (mainJar != null && mirrorJar == null)
            {
                MirrorInto(inv, mainJar.item, mirror.page, mirror.x, mirror.y);
                return;
            }

            if (mainJar == null && mirrorJar != null)
            {
                var asset = mirrorJar.item.GetAsset();
                if (asset != null && asset.canPlayerEquip)
                    MirrorInto(inv, mirrorJar.item, mainPage, 0, 0, forceSlot: true);
                else
                {
                    RemoveIfExists(inv, mainPage, mirror.x, mirror.y);
                }
                return;
            }

            // оба есть — просто синканём состояние по main → mirror
            CopyStateByXY(inv, mainJar, mirror.page, mirror.x, mirror.y);
        }

        private static bool CanEquip(ItemJar jar)
        {
            var a = jar?.item?.GetAsset();
            return a != null && a.canPlayerEquip;
        }



        private static void BindHotkey(PlayerInventory inv, byte hkIndex, ItemJar jar, byte refPage, byte refX, byte refY)
        {
            if (!CanEquip(jar)) return;
            var asset = jar.item.GetAsset();
            inv.player.equipment.ServerBindItemHotkey(hkIndex, asset, refPage, refX, refY);
        }

        // Полная пересборка хоткеев 1..6
        public static void RebindAllHotkeys(PlayerInventory inv)
        {
            // HK1 (0): приоритет — Primary (page 0), иначе зеркало hands x=0
            /*var hk1 = GetByXY(inv, PAGE_PRIMARY, 0, 0);
            if (CanEquip(hk1))
                BindHotkey(inv, 0, 0, PAGE_HANDS, 0, 0);
            else
                BindHotkey(inv, 0, GetByXY(inv, PAGE_HANDS, 0, 0), PAGE_HANDS, 0, 0);

            // HK2 (1): приоритет — Secondary (page 1), иначе зеркало hands x=2
            var hk2 = GetByXY(inv, PAGE_SECONDARY, 0, 0);
            if (CanEquip(hk2))
                BindHotkey(inv, 1, 1, PAGE_HANDS, 2, 0);
            else
                BindHotkey(inv, 1, GetByXY(inv, PAGE_HANDS, 2, 0), PAGE_HANDS, 2, 0);*/

            // HK3..HK6 (2..5): строго PAGE 2 x=4/6/8/10
            foreach (var x in EXTRA_X)
            {
                var jar = GetByXY(inv, PAGE_HANDS, x, 0);
                if (jar == null) continue;
                byte hk = (byte)(x / 2);              // 4→2, 6→3, 8→4, 10→5
                BindHotkey(inv, Convert.ToByte(hk-2), jar, PAGE_HANDS, x, 0);
            }
        }


        private static void CopyStateByXY(PlayerInventory inv, ItemJar src, byte dstPage, byte dstX, byte dstY)
        {
            WithSuppress(() =>
            {
                var dst = GetByXY(inv, dstPage, dstX, dstY);
                if (dst == null)
                {
                    // если целевой ячейки нет — просто положим туда копию src
                    MirrorInto(inv, src.item, dstPage, dstX, dstY);
                    return;
                }

                // Если id не совпали — полная замена зеркала
                if (src.item.id != dst.item.id)
                {
                    RemoveIfExists(inv, dstPage, dstX, dstY);
                    MirrorInto(inv, src.item, dstPage, dstX, dstY);
                    return;
                }

                bool amountChanged = dst.item.amount != src.item.amount;
                bool qualityChanged = dst.item.quality != src.item.quality;
                bool stateChanged = !BytesEqual(dst.item.state, src.item.state);

                if (!(amountChanged || qualityChanged || stateChanged)) return;

                dst.item.amount = src.item.amount;
                dst.item.quality = src.item.quality;
                dst.item.state = (src.item.state == null) ? null : (byte[])src.item.state.Clone();

                byte index = inv.getIndex(dstPage, dstX, dstY);

                if (stateChanged) 
                { 
                    inv.sendUpdateInvState(dstPage, dstX, dstY, dst.item.state);
                    inv.updateState(dstPage, index, dst.item.state);
                }
                if (amountChanged) 
                { 
                    inv.sendUpdateAmount(dstPage, dstX, dstY, dst.item.amount);
                    inv.updateAmount(dstPage, index, dst.item.amount);
                }
                if (qualityChanged) 
                { 
                    inv.sendUpdateQuality(dstPage, dstX, dstY, dst.item.quality);
                    inv.updateQuality(dstPage, index, dst.item.quality);
                }
                inv.ReceiveUpdateInvState(dstPage, index, dst.item.state);
            });
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if (a[i] != b[i]) return false;
            return true;
        }

        /*private static void TryBindHotkey(PlayerInventory inv, byte mainPage, byte x)
        {
            ItemJar main = null;
            if (mainPage == 2)
            {
                main = GetByXY(inv, mainPage, x, 0);
                byte hotkey = Convert.ToByte(x / 2);
                if (main == null) return;

                var asset = main.item.GetAsset();
                if (asset == null) return;

                inv.player.equipment.ServerBindItemHotkey(
                    hotkey,           // хоткей 0/1
                    asset,
                    PAGE_HANDS,         // ссылка указывает на PAGE 2
                    x, 0
                );
            }

            if (mainPage < 2)
            {
                main = GetByXY(inv, mainPage, 0, 0);
                if (main == null) return;

                var asset = main.item.GetAsset();
                if (asset == null) return;

                // Привязка хоткея к предмету из PAGE 2, стоящему в зеркальной клетке — чтобы подсветка и переключение работали
                byte hx = (mainPage == PAGE_PRIMARY) ? (byte)0 : (byte)2;
                byte hy = 0;

                inv.player.equipment.ServerBindItemHotkey(
                    mainPage,           // хоткей 0/1
                    asset,
                    PAGE_HANDS,         // ссылка указывает на PAGE 2
                    hx, hy
                );
            }
        }*/

        private static void WithSuppress(System.Action act)
        {
            var old = _suppress;
            _suppress = true;
            try { act(); }
            finally { _suppress = old; }
        }
    }

    // ============================ HARMONY ПАТЧИ ============================

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.tryAddItem), new[] { typeof(Item), typeof(byte), typeof(byte), typeof(byte), typeof(byte) })]
    internal static class Mirror_TryAddItem
    {
        // Выполняем нашу логику ПОСЛЕ успешного добавления
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, Item item, byte x, byte y, byte page, byte rot, ref bool __result)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.tryAddItem - Postfix start");
            if (!__result || item == null) return;
            HotbarMirror.OnItemAdded(__instance, item, page, x, y, rot);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.removeItem), new[] { typeof(byte), typeof(byte) })]
    internal static class Mirror_RemoveItem
    {
        // Сохраняем координаты удаляемого предмета до удаления
        [HarmonyPrefix]
        static void Prefix(PlayerInventory __instance, byte page, byte index, ref (byte x, byte y, bool has)? __state)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.removeItem - Prefix start");
            __state = null;
            if (page >= __instance.items.Count()) return;

            var items = __instance.items[page];
            if (items == null) return;

            // если индекс валиден — запомним координаты
            if (index != byte.MaxValue && index < items.items.Count)
            {
                var jar = items.getItem(index);
                if (jar != null)
                    __state = (jar.x, jar.y, true);
                HotbarMirror.RebindAllHotkeys(__instance);
                Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
            }
        }

        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page, byte index, (byte x, byte y, bool has)? __state)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.removeItem - Postfix start");
            // Удаление из Primary/Secondary → снести зеркало
            if (page == 0 || page == 1)
            {
                var mirror = (page == 0) ? (page: (byte)2, x: (byte)0, y: (byte)0)
                                         : (page: (byte)2, x: (byte)2, y: (byte)0);
                HotbarMirror.RemoveIfExists(__instance, mirror.page, mirror.x, mirror.y);
                HotbarMirror.RebindAllHotkeys(__instance);
                Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
                return;
            }

            // Удаление из PAGE 2 зеркальных клеток → зачистить основной слот
            if (page == 2 && __state.HasValue && __state.Value.has)
            {
                var (x, y, _) = __state.Value;
                if (y == 0 && (x == 0 || x == 2))
                {
                    byte targetPage = (x == 0) ? (byte)0 : (byte)1;
                    HotbarMirror.ClearPageSlot(__instance, targetPage);
                }
                HotbarMirror.RebindAllHotkeys(__instance);
                Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
            }
        }
    }

    [HarmonyPatch(typeof(PlayerEquipment), nameof(PlayerEquipment.ReceiveEquipRequest), new[] { typeof(byte), typeof(byte), typeof(byte) })]
    internal static class Mirror_Equip
    {
        // Сохраняем координаты удаляемого предмета до удаления
        [HarmonyPrefix]
        static bool Prefix(PlayerEquipment __instance, byte page, byte x, byte y)
        {
            Console.WriteLine("MirrorHUD - PlayerEquipment.ReceiveEquipRequest - Prefix start");
            if (page > 1) return true;
            __instance.ServerEquip(2, Convert.ToByte(page * 2), y);
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), "ReceiveSwapItem")]
    internal static class Mirror_Swap
    {
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page_0, byte x_0, byte y_0, byte rot_0,
                                                     byte page_1, byte x_1, byte y_1, byte rot_1)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.ReceiveSwapItem - Postfix start");
            HotbarMirror.OnSwap(__instance, page_0, x_0, y_0, page_1, x_1, y_1);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

    // Слежение за изменением состояния (кол-во/качество/состояние)
    // Хукнемся в server-side отправители.
    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.updateAmount))]
    internal static class Mirror_UpdateAmount
    {
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page, byte index, byte newAmount)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.updateAmount - Postfix start");
            var jar = __instance.getItem(page, index);
            if (jar != null) HotbarMirror.OnStateChanged(__instance, page, jar.x, jar.y);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.updateQuality))]
    internal static class Mirror_UpdateQuality
    {
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page, byte index, byte newQuality)
        {   
            Console.WriteLine("MirrorHUD - PlayerInventory.updateQuality - Postfix start");
            var jar = __instance.getItem(page, index);
            if (jar != null) HotbarMirror.OnStateChanged(__instance, page, jar.x, jar.y);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.sendUpdateInvState))]
    internal static class Mirror_UpdateState
    {
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page, byte x, byte y, byte[] state)
        {
            Console.WriteLine("MirrorHUD - PlayerInventory.sendUpdateInvState - Postfix start");
            HotbarMirror.OnStateChanged(__instance, page, x, y);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

    // ЛОВИМ ЛЮБОЕ ДОБАВЛЕНИЕ ПРЕДМЕТА
    [HarmonyPatch(typeof(PlayerInventory), "onItemAdded", new[] { typeof(byte), typeof(byte), typeof(ItemJar) })]
    internal static class Mirror_OnItemAdded
    {
        [HarmonyPostfix]
        static void Postfix(PlayerInventory __instance, byte page, byte index, ItemJar jar)
        {
            // защита от мусора
            if (jar == null || jar.item == null) return;

            // сюда попадает корректная страница и точные координаты
            HotbarMirror.OnItemAdded(__instance, jar.item, page, jar.x, jar.y, jar.rot);
            HotbarMirror.RebindAllHotkeys(__instance);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
        }
    }

}
