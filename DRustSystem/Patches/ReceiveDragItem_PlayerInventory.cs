using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
/*
namespace DRustSystem
{
    // Проверка свапа предметов для стаков

    [HarmonyPatch(typeof(PlayerInventory), "ReceiveDragItem")]
    public static class ReceiveDragItempPatch
    {
        [HarmonyPrefix]
        public static bool Prefix(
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
            Console.WriteLine("PlayerInventory.ReceiveDragItem Prefix Patch work");
            var oldIndex = __instance.getIndex(page_0, x_0, y_0);
            var newIndex = __instance.getIndex(page_1, x_1, y_1);
            if (oldIndex == byte.MaxValue || newIndex == byte.MaxValue) return true;
            var oldJar = __instance.getItem(page_0, oldIndex);
            var newJar = __instance.getItem(page_1, newIndex);
            if (oldJar == null || newJar == null) return true;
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
            if (oldJar.item.quality != newJar.item.quality) return true;
            var s1 = oldJar.item.state; var s2 = newJar.item.state;
            if (s1 == null ^ s2 == null) return true;
            if (s1 != null && (s1.Length != s2.Length || !s1.SequenceEqual(s2))) return true;
            if (asset.MaxAmountAsByte <= 1)
                return true;
            Console.WriteLine("Swap Patch - MaxAmount > 0");
            if (oldJar.item.amount >= asset.MaxAmountAsByte || newJar.item.amount >= asset.MaxAmountAsByte)
                return true;
            Console.WriteLine("Swap Patch - Noone have max amount");
            int emptySpace = asset.MaxAmountAsByte - oldJar.item.amount;
            if (emptySpace >= Convert.ToInt32(newJar.item.amount))
            {
                oldJar.item.amount += newJar.item.amount;
                __instance.updateAmount(page_0, oldIndex, oldJar.item.amount);
                __instance.sendUpdateAmount(page_0, x_0, y_0, oldJar.item.amount);
                __instance.ReceiveUpdateAmount(page_0, oldIndex, oldJar.item.amount);
                __instance.removeItem(page_1, newIndex);
                __instance.ReceiveItemRemove(page_1, x_1, y_1);
            }
            else
            {
                oldJar.item.amount = asset.MaxAmountAsByte;
                __instance.updateAmount(page_0, oldIndex, oldJar.item.amount);
                __instance.ReceiveUpdateAmount(page_0, oldIndex, oldJar.item.amount);
                __instance.sendUpdateAmount(page_0, x_0, y_0, oldJar.item.amount);
                newJar.item.amount = Convert.ToByte((int)newJar.item.amount - emptySpace);
                __instance.updateAmount(page_1, newIndex, newJar.item.amount);
                __instance.ReceiveUpdateAmount(page_1, newIndex, newJar.item.amount);
                __instance.sendUpdateAmount(page_1, x_1, y_1, newJar.item.amount);
            }
            Console.WriteLine("Swap Patch - Finished");
            return false;
        }
    }
}*/
