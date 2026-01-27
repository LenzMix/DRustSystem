using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Modules.Door;
using DRustSystem.Modules.Locker;
using HarmonyLib;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;

namespace DRustSystem
{
    [HarmonyPatch(typeof(InteractableDoor), "ReceiveToggleRequest")]
    public static class OpenDoorPatchMain
    {
        [HarmonyPrefix]
        public static bool Prefix(InteractableDoor __instance, in ServerInvocationContext context, bool desiredOpen)
        {
            Player player = context.GetPlayer();
            Transform t = __instance.transform;
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
            if (drop == null)
            {
                //Console.WriteLine("OnStorageRequest - Barricade Not Found");
                return true;
            }
            Console.WriteLine("OnStorageRequest - InstanceID:" + drop.instanceID);
            if (Plugin.Instance.doorModule.config.doors.Exists(x => x.doorID == drop.asset.id))
            {
                DoorInfo si = Plugin.Instance.doorModule.config.doors.Find(x => x.doorID == drop.asset.id);
                if (!Plugin.Instance.doorModule.openedDoors.ContainsKey(drop.instanceID))
                {
                    EffectManager.sendEffect(Plugin.Instance.doorModule.config.DoorBadEffect, 200, drop.model.transform.position);
                    return false;
                }
                return true;
            }
            if (Plugin.Instance.lockerModule.storages.Exists(x => x.drop == drop))
            {
                StorageItem si = Plugin.Instance.lockerModule.storages.Find(x => x.drop == drop);
                Console.WriteLine("OnStorageRequest - Players: " + si.players.ToString());
                if (si.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                {
                    //Console.WriteLine("OnStorageRequest - Player in storage");
                    //if (si.lockType == ELockType.codelock)
                    //    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.GoodCodeEffectID, 5, t.position);
                    //if (si.lockType == ELockType.keylock)
                    //    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.GoodKeyEffectID, 5, t.position);

                    return true;
                }
                if (si.lockType == ELockType.codelock)
                    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.WrongCodeEffectID, 5, t.position);
                if (si.lockType == ELockType.keylock)
                    EffectManager.sendEffect(Plugin.Instance.lockerModule.config.WrongKeyEffectID, 5, t.position);
                return false;
            }
            return true;
        }
    }
}
