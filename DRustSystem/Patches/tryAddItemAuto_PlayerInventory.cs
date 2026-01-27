using HarmonyLib;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    [HarmonyPatch(typeof(PlayerInventory), "tryAddItemAuto", new[] { typeof(SDG.Unturned.Item), typeof(bool), typeof(bool), typeof(bool), typeof(bool) })]
    public class Patch_TryAddItemAuto_Item_Bool
    {
        [HarmonyPrefix]
        public static bool Prefix(PlayerInventory __instance, SDG.Unturned.Item item, bool autoEquipWeapon, bool autoEquipUseable, bool autoEquipClothing, bool playEffect, ref bool __result)
        {
            Console.WriteLine("PlayerInventory.tryAddItemAuto Prefix Patch work");
            __result = false;
            if (item == null)
            {
                __result = false;
                return false;
            }

            ItemAsset asset = item.GetAsset();
            if (asset == null || asset.isPro)
            {
                __result = false;
                return false;
            }

            if (autoEquipWeapon && asset.canPlayerEquip)
            {
                if (asset.slot.canEquipAsSecondary() && tryAddItemEquip(1))
                {
                    __result = true;
                    return false;
                }

                if (asset.slot.canEquipAsPrimary() && tryAddItemEquip(0))
                {
                    __result = true;
                    return false;
                }
            }

            if (autoEquipClothing)
            {
                if (__instance.player.clothing.hatAsset == null && asset.type == EItemType.HAT)
                {
                    __instance.player.clothing.askWearHat(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.shirtAsset == null && asset.type == EItemType.SHIRT)
                {
                    __instance.player.clothing.askWearShirt(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.pantsAsset == null && asset.type == EItemType.PANTS)
                {
                    __instance.player.clothing.askWearPants(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.backpackAsset == null && asset.type == EItemType.BACKPACK)
                {
                    __instance.player.clothing.askWearBackpack(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.vestAsset == null && asset.type == EItemType.VEST)
                {
                    __instance.player.clothing.askWearVest(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.maskAsset == null && asset.type == EItemType.MASK)
                {
                    __instance.player.clothing.askWearMask(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }

                if (__instance.player.clothing.glassesAsset == null && asset.type == EItemType.GLASSES)
                {
                    __instance.player.clothing.askWearGlasses(item.id, item.quality, item.state, playEffect);
                    __result = true;
                    return false;
                }
            }

            for (byte b = 2; b < 7; b++)
            {
                if (tryAddItemPPage(__instance, b, item))
                {
                    if (autoEquipUseable && !__instance.player.equipment.HasValidUseable && asset.slot.canEquipInPage(b) && asset.canPlayerEquip)
                    {
                        ItemJar item2 = __instance.items[b].getItem((byte)(__instance.items[b].getItemCount() - 1));
                        __instance.player.equipment.ServerEquip(b, item2.x, item2.y);
                    }
                    __result = true;
                    return false;
                }
            }

            __result = false;
            return false;

            bool tryAddItemEquip(byte page)
            {
                if (__instance.items[page].tryAddItem(item))
                {
                    __instance.player.equipment.sendSlot(page);
                    if (!__instance.player.equipment.HasValidUseable)
                    {
                        __instance.player.equipment.ServerEquip(page, 0, 0);
                    }

                    return true;
                }

                return false;
            }
        }

        // Кэшируем делегат к приватному методу fillSlot(ItemJar,bool)
        private static readonly Action<Items, ItemJar, bool> FillSlot =
            AccessTools.MethodDelegate<Action<Items, ItemJar, bool>>(
                AccessTools.Method(typeof(Items), "fillSlot", new[] { typeof(ItemJar), typeof(bool) })
            );

        public static bool tryAddItemPPage(PlayerInventory inventory, byte page, Item item)
        {
            Items invPage = inventory.items[page];
            Console.WriteLine("Items.tryAddItem Prefix Patch work");
            if (invPage.getItemCount() >= 250)
            {
                return false;
            }

            SDG.Unturned.Item itemUpt = item;
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, itemUpt.id);


            if (asset != null && (asset.type == EItemType.BOX
                || asset.type == EItemType.FARM
                || asset.type == EItemType.MAGAZINE
                || asset.type == EItemType.MEDICAL
                || asset.type == EItemType.REFILL
                || asset.type == EItemType.SUPPLY
                || asset.type == EItemType.THROWABLE
                || asset.type == EItemType.WATER
                || asset.type == EItemType.FOOD
                || asset.type == EItemType.CLOUD
                ))
            {
                Console.WriteLine("TryAdd Patch - Type is amountable");
                int currentCount = itemUpt.amount;
                int maxCount = asset.MaxAmount;
                Console.WriteLine("TryAdd Patch - MaxAmount" + asset.MaxAmount);
                foreach (ItemJar itemJarLock in invPage.items)
                {
                    if (itemJarLock.item.id != item.id) continue;
                    if (itemJarLock.item.amount >= maxCount) continue;
                    int emptyCount = maxCount - Convert.ToInt32(itemJarLock.item.amount);
                    if (emptyCount < currentCount)
                    {
                        itemJarLock.item.amount = asset.MaxAmountAsByte;
                        currentCount -= emptyCount;
                    }
                    else
                    {
                        itemJarLock.item.amount += Convert.ToByte(currentCount);
                        currentCount = 0;
                    }
                    byte index = invPage.getIndex(itemJarLock.x, itemJarLock.y);
                    invPage.updateAmount(index, itemJarLock.item.amount);
                    inventory.ReceiveUpdateAmount(page, index, itemJarLock.item.amount);
                    inventory.sendUpdateAmount(page, itemJarLock.x, itemJarLock.y, itemJarLock.item.amount);
                    if (currentCount <= 0) break;
                }
                if (currentCount <= 0)
                {
                    return true;
                }
                itemUpt.amount = Convert.ToByte(currentCount);
            }

            ItemJar itemJar = new ItemJar(itemUpt);
            item.amount = itemUpt.amount;
            if (!invPage.tryFindSpace(itemJar.size_x, itemJar.size_y, out var x, out var y, out var rot))
            {
                return false;
            }

            itemJar.x = x;
            itemJar.y = y;
            itemJar.rot = rot;
            FillSlot(invPage, itemJar, true);
            invPage.items.Add(itemJar);
            try
            {
                invPage.onItemAdded?.Invoke(invPage.page, (byte)(invPage.items.Count - 1), itemJar);
            }
            catch (Exception e)
            {
                UnturnedLog.exception(e, $"Caught exception during tryAddItem ({itemUpt?.id}):");
            }

            if (true)
            {
                invPage.onStateUpdated?.Invoke();
            }

            return true;
        }
    }
}
