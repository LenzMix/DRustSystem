using HarmonyLib;
using Rocket.Core.Assets;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    // Очередная проверка на стакинг

    [HarmonyPatch(typeof(PlayerInventory), "tryAddItem", new[] { typeof(SDG.Unturned.Item), typeof(byte), typeof(byte), typeof(byte), typeof(byte) })]
    public class Patch_TryAddItem_Item_Bool
    {
        /*[HarmonyPostfix]
        public static void Postfix(PlayerInventory __instance, SDG.Unturned.Item item, byte x, byte y, byte page, byte rot, ref bool __result)
        {
            Console.WriteLine("PlayerInventory.tryAddItem Post Patch work");
            if (__result == false) return;
            if (page > 2) return;
            if (page < 2)
            {
                Console.WriteLine(" Page - Primary or secondary");
                if (__instance.items.Count() < 2) return;
                Items pageHand = __instance.items[2];
                List<ItemJar> items = pageHand.items.FindAll(l => (l.x == page * 2 || l.x == page * 2 + 1) && l.y < 2);
                if (items.Exists(l => l.x == page * 2 && l.y == 0 && l.item == item)) return;
                foreach (ItemJar jar in items)
                {
                    byte index = __instance.items[2].getIndex(jar.x, jar.y);
                    if (index == byte.MaxValue) continue;
                    __instance.items[2].removeItem(index);
                    Console.WriteLine(" Page - Delete item with index " + index);
                }
                Console.WriteLine(" Page - AddItem");
                __instance.items[2].addItem(Convert.ToByte(page * 2), 0, rot, item);
                Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
                return;
            }
            Console.WriteLine(" Page - Inventory");
            int handPage = x / 2;
            if (handPage <= 1) return;
            Items handPageItems = __instance.items[handPage];
            while (handPageItems.items.Count() > 0)
            {
                ItemJar jar = handPageItems.items[0];
                byte index = handPageItems.getIndex(jar.x, jar.y);
                handPageItems.removeItem(index);
                Console.WriteLine(" Page - Delete item with index " + index);
            }
            Console.WriteLine(" Page - AddIten");
            handPageItems.addItem(0,0,0,item);
            ItemAsset asset = item.GetAsset();
            if (asset.canPlayerEquip) __instance.player.equipment.ServerBindItemHotkey(Convert.ToByte(handPage), asset, 2, x, y);
            Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
            return;
        }*/


        [HarmonyPrefix]
        public static bool Prefix(PlayerInventory __instance, SDG.Unturned.Item item, byte x, byte y, byte page, byte rot, ref bool __result)
        {
            Console.WriteLine("PlayerInventory.tryAddItem Prefix Patch work");
            __result = false;
            if (page >= PlayerInventory.PAGES - 1)
            {
                return false;
            }

            if (item == null)
            {
                return false;
            }

            ItemAsset asset = item.GetAsset();
            if (asset == null || asset.isPro)
            {
                return false;
            }

            if (page < PlayerInventory.SLOTS && !asset.slot.canEquipInPage(page))
            {
                return false;
            }

            if (page < PlayerInventory.SLOTS)
            {
                rot = 0;
            }

            if (x == byte.MaxValue && y == byte.MaxValue)
            {
                Console.WriteLine("TryAdd Patch - GetItem without page and x and y");
                EItemType type = asset.type;

                if (type != EItemType.BOX
                    && type != EItemType.FARM
                    && type != EItemType.MAGAZINE
                    && type != EItemType.MEDICAL
                    && type != EItemType.REFILL
                    && type != EItemType.SUPPLY
                    && type != EItemType.THROWABLE
                    && type != EItemType.WATER
                    && type != EItemType.FOOD
                    && type != EItemType.CLOUD
                    )
                {
                    Console.WriteLine("TryAdd Patch - Type is usual");
                    if (!__instance.items[page].tryAddItem(item))
                    {
                        __result = false;
                        return false;
                    }
                }
                else
                {
                    Console.WriteLine("TryAdd Patch - Type is amountable");
                    int currentCount = item.amount;
                    int maxCount = asset.MaxAmount;
                    Console.WriteLine("TryAdd Patch - MaxAmount" + asset.MaxAmount);
                    foreach (Items items in __instance.items)
                    {
                        foreach (ItemJar itemJar in items.items)
                        {
                            if (itemJar.item.id != item.id) continue;
                            if (itemJar.item.amount >= maxCount) continue;
                            int emptyCount = maxCount - Convert.ToInt32(itemJar.item.amount);
                            if (emptyCount < currentCount)
                            {
                                itemJar.item.amount = asset.MaxAmountAsByte;
                                currentCount -= emptyCount;
                            }
                            else
                            {
                                itemJar.item.amount += Convert.ToByte(currentCount);
                                currentCount = 0;
                            }
                            byte index = items.getIndex(itemJar.x, itemJar.y);
                            __instance.ReceiveUpdateAmount(items.page, index, itemJar.item.amount);
                            __instance.updateAmount(items.page, index, itemJar.item.amount);
                            __instance.sendUpdateAmount(items.page, itemJar.x, itemJar.y, itemJar.item.amount);
                            if (currentCount <= 0) break;
                        }
                        if (currentCount <= 0) break;
                    }
                    if (currentCount > 0)
                    {
                        item.amount = (byte)currentCount; // GPT предложени
                        if (!__instance.items[page].tryAddItem(item))
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(item.id, Convert.ToByte(currentCount), item.quality, item.state), __instance.player.transform.position, true, true, true);
                            __result = true;
                            //Postfix(__instance, item, x, y, page, rot, ref __result);
                            return false;
                        }
                    }

                }
            }
            else
            {
                if (__instance.items[page].getItemCount() >= 200)
                {
                    __result = false;
                    return false;
                }

                if (!__instance.items[page].checkSpaceEmpty(x, y, asset.size_x, asset.size_y, rot))
                {
                    __result = false;
                    return false;
                }

                __instance.items[page].addItem(x, y, rot, item);
                __instance.sendUpdateInvState(page, x, y, item.state); // ChatGPT предложка
            }

            if (page < PlayerInventory.SLOTS)
            {
                __instance.player.equipment.sendSlot(page);
            }

            __result = true;
            //Postfix(__instance, item, x, y, page, rot, ref __result);
            return false;
        }
    }
}
