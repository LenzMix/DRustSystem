using DRustSystem.Component;
using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{

    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.sendUpdateQuality))]
    public class Patch_UpdateQuality
    {
        [HarmonyPostfix]
        public static void Postfix(PlayerInventory __instance, byte page, byte x, byte y, byte quality)
        {
            Console.WriteLine("PlayerInventory.sendUpdateQuality Post Patch work");
            Player player = __instance.player;
            //Console.WriteLine("UpdateQuality - Patch work");
            if (Plugin.Instance.hudModule == null) return;
            //Console.WriteLine("UpdateQuality - HUDModule is active");
            byte index = player.inventory.getIndex(player.equipment.equippedPage, player.equipment.equipped_x, player.equipment.equipped_y);
            ItemJar itemJar = player.inventory.getItem(player.equipment.equippedPage, index);
            if (itemJar == null) return;

            if (player.equipment.equippedPage < 2)
            {
                byte xl = Convert.ToByte(player.equipment.equippedPage * 2);
                ItemJar handJar = player.inventory.items[2].items.Find(l => l.x == xl && l.y == 0);
                if (handJar == null || handJar.item.id != itemJar.item.id) return;
                handJar.item.quality = itemJar.item.quality;
                byte handIndex = player.inventory.getIndex(2, handJar.x, handJar.y);
                player.inventory.ReceiveUpdateQuality(2, handIndex, handJar.item.quality);
                ItemAsset handAsset = itemJar.GetAsset();
                HotKeySimple handHK = __instance.player.GetComponent<HUDComponent>().hotkeys.Find(l => l.hk_id == player.equipment.equippedPage);
                if (handHK == null) return;
                //Console.WriteLine("UpdateAmount - HotKey Found");
                handHK.quality.ChangeCount(__instance.player, quality);
                return;
            }
            if (page != 2 || y > 0) return;
            //Console.WriteLine("UpdateQuality - IteemJar Exists with x" + itemJar.x + " y" + itemJar.y);
            HotKeySimple hk = __instance.player.GetComponent<HUDComponent>().hotkeys.Find(l => l.hk_id == (player.equipment.equipped_x / 2));
            if (hk == null) return;
            //Console.WriteLine("UpdateQuality - HotKey Found");
            hk.quality.ChangeCount(__instance.player, quality);
        }
    }
}
