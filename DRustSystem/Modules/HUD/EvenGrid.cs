using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SDG.Unturned;
using UnityEngine;

namespace DRustSystem
{
    internal static class EvenGrid
    {
        public const byte PAGE_TARGET = 2; // ограничиваем только PAGE 2 (Hands)

        public static bool IsTargetPage(byte page) => page >= 2;

        public static bool IsEven(byte v) => (v & 1) == 0;

        /// Найти ближайшую допустимую чётную позицию (x,y), начиная с "желательной".
        /// Возвращает true, если нашлась свободная подходящая позиция.
        public static bool TryFindNearestEvenFree(PlayerInventory inv, byte page,
                                                  byte sizeX, byte sizeY, byte rot,
                                                  byte wantX, byte wantY,
                                                  out byte rx, out byte ry)
        {
            rx = 255; ry = 255;
            if (!IsTargetPage(page)) return false;

            int W = inv.getWidth(page);
            int H = inv.getHeight(page);
            if (W <= 0 || H <= 0) return false;

            // Приводим старт к ближайшему чётному (вниз)
            int sx = (wantX & ~1);
            int sy = (wantY & ~1);

            // По кольцам с шагом 2 (чтобы оставались чётные)
            // Радиус в клетках (2,4,6...) — ограничим по габаритам
            int maxR = Math.Max(W, H);
            IEnumerable<(int x, int y)> EnumCandidates()
            {
                yield return (sx, sy);
                for (int r = 2; r <= maxR; r += 2)
                {
                    // прямоугольное кольцо по периметру
                    for (int dx = -r; dx <= r; dx += 2)
                    {
                        yield return (sx + dx, sy - r);
                        yield return (sx + dx, sy + r);
                    }
                    for (int dy = -r + 2; dy <= r - 2; dy += 2)
                    {
                        yield return (sx - r, sy + dy);
                        yield return (sx + r, sy + dy);
                    }
                }
            }

            foreach (var (xx, yy) in EnumCandidates())
            {
                if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                if (!IsEven((byte)xx) || !IsEven((byte)yy)) continue;

                if (inv.checkSpaceEmpty(page, (byte)xx, (byte)yy, sizeX, sizeY, rot))
                {
                    rx = (byte)xx;
                    ry = (byte)yy;
                    return true;
                }
            }
            return false;
        }

        /// Снэп: если x/y нечётные — ищем ближайшую допустимую позицию.
        /// Если не нашлось — возвращаем false (действие надо отменить).
        public static bool SnapOrCancel(PlayerInventory inv, Item item,
                                        ref byte page, ref byte x, ref byte y, ref byte rot)
        {
            if (!IsTargetPage(page)) return true; // другие страницы не трогаем

            if (IsEven(x) && IsEven(y)) return true; // уже ок

            var asset = item?.GetAsset();
            if (asset == null) return false;

            if (TryFindNearestEvenFree(inv, page, asset.size_x, asset.size_y, rot, x, y, out var nx, out var ny))
            {
                x = nx; y = ny; return true;
            }
            return false; // некуда поставить → отменяем
        }
    }

    // ---------- 1) Прямое добавление (tryAddItem) ----------
    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.tryAddItem),
                  new[] { typeof(Item), typeof(byte), typeof(byte), typeof(byte), typeof(byte) })]
    internal static class Patch_TryAddItem_SnapToEven
    {
        // Префикс может подменить x,y; если вернуть false + __result=false, добавление отменится.
        static bool Prefix(PlayerInventory __instance, Item item, ref byte x, ref byte y, ref byte page, ref byte rot, ref bool __result)
        {
            // только явное размещение (x/y != 255)
            if (x == byte.MaxValue || y == byte.MaxValue) return true;

            if (!EvenGrid.IsTargetPage(page)) return true;

            if (!EvenGrid.IsEven(x) || !EvenGrid.IsEven(y))
            {
                if (!EvenGrid.SnapOrCancel(__instance, item, ref page, ref x, ref y, ref rot))
                {
                    __result = false;
                    return false; // отменить оригинал
                }
            }
            return true; // продолжить оригинал с подменёнными координатами
        }
    }

    // ---------- 2) Перетаскивание (ReceiveDragItem) ----------
    [HarmonyPatch(typeof(PlayerInventory), "ReceiveDragItem")]
    internal static class Patch_Drag_SnapToEven
    {
        static bool Prefix(PlayerInventory __instance,
                           byte page_0, byte x_0, byte y_0,
                           ref byte page_1, ref byte x_1, ref byte y_1, ref byte rot_1)
        {
            if (!EvenGrid.IsTargetPage(page_1)) return true;

            // Получаем перетаскиваемый предмет, чтобы знать его размер
            if (page_0 >= PlayerInventory.PAGES - 1 || __instance.items[page_0] == null) return true;
            byte idx = __instance.items[page_0].getIndex(x_0, y_0);
            if (idx == byte.MaxValue) return true;
            var jar = __instance.items[page_0].getItem(idx);
            if (jar == null || jar.item == null) return true;

            if (!EvenGrid.IsEven(x_1) || !EvenGrid.IsEven(y_1))
            {
                if (!EvenGrid.SnapOrCancel(__instance, jar.item, ref page_1, ref x_1, ref y_1, ref rot_1))
                    return false; // отменить drag
            }
            return true;
        }
    }

    // ---------- 3) Обмен местами (ReceiveSwapItem) ----------
    [HarmonyPatch(typeof(PlayerInventory), "ReceiveSwapItem")]
    internal static class Patch_Swap_SnapToEven
    {
        static bool Prefix(PlayerInventory __instance,
                           ref byte page_0, ref byte x_0, ref byte y_0, ref byte rot_0,
                           ref byte page_1, ref byte x_1, ref byte y_1, ref byte rot_1)
        {
            // Подправляем только те стороны, где целевая страница — PAGE 2 и координаты нечётные.
            bool need0 = EvenGrid.IsTargetPage(page_0) && (!EvenGrid.IsEven(x_0) || !EvenGrid.IsEven(y_0));
            bool need1 = EvenGrid.IsTargetPage(page_1) && (!EvenGrid.IsEven(x_1) || !EvenGrid.IsEven(y_1));
            if (!need0 && !need1) return true;

            // Достаём оба предмета (нужны размеры)
            ItemJar jar0 = null, jar1 = null;

            if (page_0 < PlayerInventory.PAGES - 1 && __instance.items[page_0] != null)
            {
                byte i0 = __instance.items[page_0].getIndex(x_0, y_0);
                if (i0 != byte.MaxValue) jar0 = __instance.items[page_0].getItem(i0);
            }
            if (page_1 < PlayerInventory.PAGES - 1 && __instance.items[page_1] != null)
            {
                byte i1 = __instance.items[page_1].getIndex(x_1, y_1);
                if (i1 != byte.MaxValue) jar1 = __instance.items[page_1].getItem(i1);
            }

            // Снэпаем каждую сторону независимо
            if (need0 && jar0 != null && jar0.item != null)
            {
                if (!EvenGrid.SnapOrCancel(__instance, jar0.item, ref page_0, ref x_0, ref y_0, ref rot_0))
                    return false; // отмена swap
            }
            if (need1 && jar1 != null && jar1.item != null)
            {
                if (!EvenGrid.SnapOrCancel(__instance, jar1.item, ref page_1, ref x_1, ref y_1, ref rot_1))
                    return false; // отмена swap
            }

            return true;
        }
    }

    // ---------- 4) Авто-поиск места: сканировать только чётные клетки ----------
    // Items.tryFindSpace(byte size_x, byte size_y, out byte x, out byte y, out byte rot)

    [HarmonyPatch]
    internal static class Patch_Items_TryFindSpace_EvenOnly
    {        // ← Вместо указания типов в атрибуте
        static MethodBase TargetMethod()
        {
            // Items.tryFindSpace(byte size_x, byte size_y, out byte x, out byte y, out byte rot)
            return AccessTools.Method(typeof(Items), "tryFindSpace",
                new Type[] {
                typeof(byte),
                typeof(byte),
                typeof(byte).MakeByRefType(), // out x
                typeof(byte).MakeByRefType(), // out y
                typeof(byte).MakeByRefType()  // out rot
                });
        }

        static bool Prefix(Items __instance, byte size_x, byte size_y,
                           ref byte x, ref byte y, ref byte rot, ref bool __result)
        {
            // если не удалось достать page — пусть идёт оригинал
            if (__instance.page == null) return true;

            byte page = __instance.page;

            // Ограничиваем только нужную страницу (Hands = 2)
            if (page < 2) return true;

            // Наш перебор только по чётным координатам
            byte W = __instance.width;
            byte H = __instance.height;

            for (byte yy = 0; yy < H; yy += 2)
            {
                for (byte xx = 0; xx < W; xx += 2)
                {
                    if (__instance.checkSpaceEmpty(xx, yy, size_x, size_y, rot))
                    {
                        x = xx; y = yy;
                        __result = true;
                        return false; // заменяем оригинальную реализацию
                    }
                }
            }

            __result = false;
            return false; // места нет → отменяем
        }
    }
}
