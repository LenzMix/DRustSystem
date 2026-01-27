using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using DRustSystem.Component;
using DRustSystem.Modules.Locker;
using HarmonyLib;
using Rocket.Core.Assets;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using static SDG.Provider.UnturnedEconInfo;

namespace DRustSystem.Modules.Modifies
{
    /*
    [HarmonyPatch(typeof(PlayerInventory), nameof(PlayerInventory.sendUpdateInvState))]
    public class Patch_UpdateState
    {
        [HarmonyPostfix]
        public static void Postfix(PlayerInventory __instance, byte page, byte x, byte y, byte[] state)
        {
            //Console.WriteLine("UpdateAmount - Patch work");
            if (Plugin.Instance.hudModule == null) return;
            //Console.WriteLine("UpdateAmount - HUDModule is active");
            byte index = __instance.getIndex(page, x, y);
            ItemJar itemJar = __instance.getItem(page, index);
            if (itemJar == null) return;
            //Console.WriteLine("UpdateAmount - IteemJar Exists with x" + itemJar.x + " y" + itemJar.y);
            ItemAsset asset = itemJar.GetAsset();
            HotKeySimple hk = __instance.player.GetComponent<HUDComponent>().hotkeys.Find(l => l.x == x && l.y == y && l.page == page && l.id == itemJar.item.id);
            if (hk == null) return;
            //Console.WriteLine("UpdateAmount - HotKey Found");
            if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_text", "x" + (asset.type != EItemType.GUN ? Convert.ToInt32(itemJar.item.amount).ToString() : Convert.ToInt32(itemJar.item.state[10]).ToString()));
            else
                EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(__instance.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_text", "");
            hk.amount = Convert.ToByte(itemJar.item.state[10]);
            hk.isWaitForEdit = true;
            //Plugin.Instance.hudModule.OnHotkeyUpdate(__instance.player, false);
        }
    }*/
}
