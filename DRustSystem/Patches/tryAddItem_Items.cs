using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem
{
    // Патч добавляет автостакинг

    [HarmonyPatch(typeof(Items), "tryAddItem", new[] { typeof(SDG.Unturned.Item), typeof(bool) })]
    public class Patch_Items_Bool
    {
        // Кэшируем делегат к приватному методу fillSlot(ItemJar,bool)
        private static readonly Action<Items, ItemJar, bool> FillSlot =
            AccessTools.MethodDelegate<Action<Items, ItemJar, bool>>(
                AccessTools.Method(typeof(Items), "fillSlot", new[] { typeof(ItemJar), typeof(bool) })
            );

        [HarmonyPrefix]
        public static bool Prefix(Items __instance, SDG.Unturned.Item item, bool isStateUpdatable, ref bool __result)
        {
            Console.WriteLine("Items.tryAddItem Prefix Patch work");
            if (__instance.getItemCount() >= 250)
            {
                __result = false;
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
                foreach (ItemJar itemJarLock in __instance.items)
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
                    __instance.updateAmount(__instance.getIndex(itemJarLock.x, itemJarLock.y), itemJarLock.item.amount);
                    if (currentCount <= 0) break;
                }
                if (currentCount <= 0)
                {
                    __result = true;
                    return false;
                }
                itemUpt.amount = Convert.ToByte(currentCount);
            }

            ItemJar itemJar = new ItemJar(itemUpt);
            item.amount = itemUpt.amount;
            if (!__instance.tryFindSpace(itemJar.size_x, itemJar.size_y, out var x, out var y, out var rot))
            {
                __result = false;
                return false;
            }

            itemJar.x = x;
            itemJar.y = y;
            itemJar.rot = rot;
            FillSlot(__instance, itemJar, true);
            __instance.items.Add(itemJar);
            try
            {
                __instance.onItemAdded?.Invoke(__instance.page, (byte)(__instance.items.Count - 1), itemJar);
            }
            catch (Exception e)
            {
                UnturnedLog.exception(e, $"Caught exception during tryAddItem ({itemUpt?.id}):");
            }

            if (isStateUpdatable)
            {
                __instance.onStateUpdated?.Invoke();
            }

            __result = true;
            return false;
        }
    }
}
