using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using HarmonyLib;
using Newtonsoft.Json.Linq;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using static SDG.Provider.SteamGetInventoryResponse;
using static SDG.Unturned.GunAttachmentEventHook;

namespace DRustSystem
{
    [HarmonyPatch(typeof(PlayerInventory), "ReceiveSwapItem")]
    public static class SwapPatch
    {

        /*[HarmonyPatch(typeof(PlayerEquipment), "ReceiveItemHotkeySuggeston")]
        [HarmonyPrefix]
        public static bool ReceiveItemHotkeySuggeston(PlayerEquipment __instance, in ClientInvocationContext context, byte hotkeyIndex, Guid expectedAssetGuid, byte page, byte x, byte y)
        {
            Console.WriteLine("Hotkey Patch work");
            if (__instance.hotkeys == null || hotkeyIndex >= __instance.hotkeys.Length)
            {
                _hotkeys = new HotkeyInfo[8];
                for (byte b = 0; b < hotkeys.Length; b++)
                {
                    hotkeys[b] = new HotkeyInfo();
                }
            }

            return true;
        }*/

        [HarmonyPrefix]
        public static bool swap_Prefix(
              PlayerInventory __instance,
              byte page_0,
              byte x_0,
              byte y_0,
              byte rot_0,
              byte page_1,
              byte x_1,
              byte y_1,
              byte rot_1)
        {
            Console.WriteLine("Swap Patch work");
            byte old_index = __instance.getIndex(page_0, x_0, y_0);
            byte new_index = __instance.getIndex(page_1, x_1, y_1);
            ItemJar oldJar = __instance.getItem(page_0, old_index);
            ItemJar newJar = __instance.getItem(page_1, new_index);
            Console.WriteLine("Swap Patch - Find items");
            if (oldJar == null || newJar == null)
                return true;
            Console.WriteLine("Swap Patch - Not null items");
            if (oldJar.item.id != newJar.item.id)
                return true;
            Console.WriteLine("Swap Patch - Equivalent");
            EItemType type = newJar.item.GetAsset().type;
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
                return true;
            Console.WriteLine("Swap Patch - Type selected as need");
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, oldJar.item.id);
            Console.WriteLine("Swap Patch - Asset Get");
            if (asset.MaxAmountAsByte == null || asset.MaxAmountAsByte <= 1)
                return true;
            Console.WriteLine("Swap Patch - MaxAmount > 0");
            if (oldJar.item.amount >= asset.MaxAmountAsByte || newJar.item.amount >= asset.MaxAmountAsByte)
                return true;
            Console.WriteLine("Swap Patch - Noone have max amount");
            int emptySpace = asset.MaxAmountAsByte - oldJar.item.amount;
            if (emptySpace >= Convert.ToInt32(newJar.item.amount))
            {
                oldJar.item.amount += newJar.item.amount;
                __instance.ReceiveUpdateAmount(page_0, old_index, oldJar.item.amount);
                __instance.ReceiveItemRemove(page_1, x_1, y_1);
                __instance.sendUpdateAmount(page_0, x_0, y_0, oldJar.item.amount);
            }
            else
            {
                oldJar.item.amount = asset.MaxAmountAsByte;
                __instance.ReceiveUpdateAmount(page_0, old_index, oldJar.item.amount);
                newJar.item.amount = Convert.ToByte((int)newJar.item.amount - emptySpace);
                __instance.ReceiveUpdateAmount(page_1, new_index, newJar.item.amount);
                __instance.sendUpdateAmount(page_0, x_0, y_0, oldJar.item.amount);
                __instance.sendUpdateAmount(page_1, x_1, y_1, newJar.item.amount);
            }
            Console.WriteLine("Swap Patch - Finished");
            return false;
        }
    }

    [HarmonyPatch(typeof(PlayerInventory), "tryAddItem", new[] { typeof(SDG.Unturned.Item), typeof(byte), typeof(byte), typeof(byte), typeof(byte) })]
    public class Patch_TryAddItem_Item_Bool
    {
        [HarmonyPrefix]
        public static bool Prefix(PlayerInventory __instance, SDG.Unturned.Item item, byte x, byte y, byte page, byte rot, ref bool __result)
        {
            Console.WriteLine("tryAddItem Patch work");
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
                            __instance.ReceiveUpdateAmount(items.page, items.getIndex(itemJar.x, itemJar.y), itemJar.item.amount);
                            if (currentCount <= 0) break;
                        }
                        if (currentCount <= 0) break;
                    }
                    if (currentCount > 0)
                    {

                        if (!__instance.items[page].tryAddItem(item))
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(item.id, Convert.ToByte(currentCount), item.quality, item.state), __instance.player.transform.position, true, true, true);
                            __result = true;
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
            }

            if (page < PlayerInventory.SLOTS)
            {
                __instance.player.equipment.sendSlot(page);
            }

            __result = true;
            return false;
        }
    }
}
