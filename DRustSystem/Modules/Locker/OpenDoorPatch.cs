using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Modules.Locker;
using HarmonyLib;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace DRustSystem.Modules.Modifies
{
    public static class OpenDoorPatchMain
    {
        [HarmonyPatch(typeof(InteractableDoor), "checkToggle")]
        [HarmonyPrefix]
        private static bool CheckToggle(InteractableDoor __instance, CSteamID enemyPlayer)
        {
            StorageItem si = Plugin.Instance.lockerModule.storages.Find(x => x.instanceID == __instance.GetInstanceID());
            if (si == null) return true;
            if (si.players.Contains(enemyPlayer.m_SteamID))
            {
                if (si.lockType == ELockType.codelock)
                    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.GoodCodeEffectID, 5, si.pos);
                if (si.lockType == ELockType.keylock)
                    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.GoodKeyEffectID, 5, si.pos);
                return true;
            }
            if (si.lockType == ELockType.codelock)
                EffectManager.sendEffect(Plugin.Instance.lockerModule.config.WrongCodeEffectID, 5, si.pos);
            if (si.lockType == ELockType.keylock)
                EffectManager.sendEffect(Plugin.Instance.lockerModule.config.WrongKeyEffectID, 5, si.pos);
            return false;
        }
    }
}
