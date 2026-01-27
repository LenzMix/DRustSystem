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
    /*
    [HarmonyPatch(typeof(UseableGun), nameof(UseableGun.ReceivePlayShoot))]
    public static class Patch_GunFire
    {
        [HarmonyPostfix]
        public static void Postfix(UseableGun __instance)
        {
            Console.WriteLine("UseableGun.RecievePlayShoot Post Patch work");
            Player player = __instance.player;
            //Console.WriteLine($"🔫 Игрок {player.channel.owner.playerID.characterName} выстрелил");
            //Console.WriteLine("UpdateAmount - Patch work");
            if (Plugin.Instance.hudModule == null) return;
            //Console.WriteLine("UpdateAmount - HUDModule is active");
            byte index = player.inventory.getIndex(player.equipment.equippedPage, player.equipment.equipped_x, player.equipment.equipped_y);
            ItemJar itemJar = player.inventory.getItem(player.equipment.equippedPage, index);
            if (itemJar == null) return;

            if (player.equipment.equippedPage < 2)
            {
                byte x = Convert.ToByte(player.equipment.equippedPage * 2);
                ItemJar handJar = player.inventory.items[2].items.Find(l => l.x == x && l.y == 0);
                if (handJar == null || handJar.item.id != itemJar.item.id) return;
                handJar.item.amount = itemJar.item.amount;
                handJar.item.quality = itemJar.item.quality;
                handJar.item.state = itemJar.item.state;
                byte handIndex = player.inventory.getIndex(2, handJar.x, handJar.y);
                player.inventory.ReceiveUpdateAmount(2, handIndex, handJar.item.amount);
                player.inventory.ReceiveUpdateQuality(2, handIndex, handJar.item.quality);
                player.inventory.ReceiveUpdateInvState(2, handIndex, handJar.item.state);
                ItemAsset handAsset = itemJar.GetAsset();
                HotKeySimple handHK = __instance.player.GetComponent<HUDComponent>().hotkeys.Find(l => l.hk_id == player.equipment.equippedPage);
                if (handHK == null) return;
                //Console.WriteLine("UpdateAmount - HotKey Found");
                if (handAsset.type == EItemType.GUN || handAsset.type == EItemType.REFILL || handAsset.type == EItemType.SUPPLY || handAsset.type == EItemType.MAGAZINE)
                    EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (handHK.hk_id + 1).ToString() + "_text", "" + (handAsset.type != EItemType.GUN ? Convert.ToInt32(itemJar.item.amount).ToString() : Convert.ToInt32(itemJar.item.state[10]).ToString()));
                else
                    EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (handHK.hk_id + 1).ToString() + "_text", "");
                handHK.amount = Convert.ToByte(itemJar.item.state[10]);
                handHK.isWaitForEdit = true;
                return;
            }
            if (player.equipment.equippedPage != 2 || player.equipment.equipped_y > 0) return;
            //Console.WriteLine("UpdateAmount - IteemJar Exists with x" + itemJar.x + " y" + itemJar.y);
            ItemAsset asset = itemJar.GetAsset();
            HotKeySimple hk = __instance.player.GetComponent<HUDComponent>().hotkeys.Find(l => l.hk_id == (player.equipment.equipped_x / 2));
            if (hk == null) return;
            //Console.WriteLine("UpdateAmount - HotKey Found");
            if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_text", "x" + (asset.type != EItemType.GUN ? Convert.ToInt32(itemJar.item.amount).ToString() : Convert.ToInt32(itemJar.item.state[10]).ToString()));
            else
                EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_text", "");
            hk.amount = Convert.ToByte(itemJar.item.state[10]);
            hk.isWaitForEdit = true;
        }
    }*/
}
