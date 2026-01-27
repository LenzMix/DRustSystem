using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem
{
    // Очередная проверка на стакинг

    [HarmonyPatch(typeof(PlayerInventory ), "removeItem", new[] { typeof(byte), typeof(byte) })]
    public class Patch_removeItem_Item_Bool
    {
        /*[HarmonyPostfix]
        public static void Postfix(PlayerInventory __instance, byte page, byte index)
        {
            Console.WriteLine("PlayerInventory.removeItem Postfix Patch work");
            if (page > 1) return;
            if (__instance.items.Count() < 2) return;
            Items pageHand = __instance.items[2];
            List<ItemJar> items = pageHand.items.FindAll(l => (l.x == page * 2 || l.x == page * 2 + 1) && l.y < 2);
            foreach (ItemJar jar in items)
            {
                if (jar.x != page * 2 || jar.y > 0) continue;
                byte indexN = __instance.items[2].getIndex(jar.x, jar.y);
                if (indexN == byte.MaxValue) continue;
                __instance.items[2].removeItem(indexN);
                Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, true);
            }
            return;
        }

        [HarmonyPrefix]
        public static bool Prefix(PlayerInventory __instance, byte page, byte index)
        {
            if (page != 2) return true;
            ItemJar jarl = __instance.items[2].getItem(index);
            if (jarl.y > 0) return true;
            int handPage = jarl.x / 2;
            if (handPage > 1) return true;
            Items handPageItems = __instance.items[handPage];
            while (handPageItems.items.Count() > 0)
            {
                ItemJar jar = handPageItems.items[0];
                byte indexl = handPageItems.getIndex(jar.x, jar.y);
                handPageItems.removeItem(indexl);
            }
            return true;
        }*/
    }
}
