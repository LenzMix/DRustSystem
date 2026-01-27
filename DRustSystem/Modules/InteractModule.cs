using DRustSystem.Helpers;
using DRustSystem.Modules.Sleeper;
using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static DRustSystem.Helpers.InventoryHelper;

namespace DRustSystem
{
    internal  class InteractModule
    {

    }

    [HarmonyPatch(typeof(PlayerInventory), "openStorage")]
    public static class OpenStoragePatch
    {
        [HarmonyPrefix]
        public static bool openStorage_Prefix(
            PlayerInventory __instance,
            InteractableStorage newStorage)
        {
            Console.WriteLine("OpenStorage - Path Start");
            Transform t = RaycastHelper.GetBarricadeTransform(__instance.player, out BarricadeData data, out BarricadeDrop drop);
            if (t == null || drop == null)
            {
                return false;
            }
            Console.WriteLine("OpenStorage - Item find");
            if (Plugin.Instance.lockerModule != null && Plugin.Instance.lockerModule.storages.Exists(x => x.drop == drop))
            {
                Console.WriteLine("It's locker! Locker checking...");
                if (!Plugin.Instance.lockerModule.OnStorageRequest(__instance.player.channel.owner.playerID.steamID, newStorage, drop)) return false;
            }
            if (Plugin.Instance.lootModule != null && Plugin.Instance.lootModule.config.lootboxes.Exists(x => x.barricadeID == drop.asset.id))
            {
                Console.WriteLine("LootBox open work");
                return Plugin.Instance.lootModule.OnOpenStorage(__instance.player.channel.owner.playerID.steamID, newStorage);
            }
            if (Plugin.Instance.buildingModule != null && Plugin.Instance.buildingModule.config.shelfs.Contains(drop.asset.id))
            {
                Console.WriteLine("Shelf open work");
                Plugin.Instance.buildingModule.OpenShelfUI(__instance.player, newStorage, drop);
                return true;
            }
            if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.OvenID.Contains(drop.asset.id))
            {
                Console.WriteLine("Oven open work");
                Plugin.Instance.recycleModule.OpenStoreUI(__instance.player, newStorage, drop);
                return true;
            }
            if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.NFZID.Contains(drop.asset.id))
            {
                Console.WriteLine("NFZ open work");
                Plugin.Instance.recycleModule.OpenStoreUI(__instance.player, newStorage, drop);
                return true;
            }
            if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.RecycleID.Contains(drop.asset.id))
            {
                Console.WriteLine("Recycle open work");
                Plugin.Instance.recycleModule.OpenStoreUI(__instance.player, newStorage, drop);
                return true;
            }
            if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.RepairID.Contains(drop.asset.id))
            {
                Console.WriteLine("Repair open work");
                Plugin.Instance.recycleModule.OpenStoreUI(__instance.player, newStorage, drop);
                return true;
            }
            if (Plugin.Instance.craftModule != null && Plugin.Instance.craftModule.config.tables.Exists(x => x.id == drop.asset.id))
            {
                Console.WriteLine("Workbench open work");
                Plugin.Instance.craftModule.OpenWorkbenchMenu(__instance.player, Plugin.Instance.craftModule.config.tables.Find(x => x.id == drop.asset.id).level);
                return false;
            }
            if (Plugin.Instance.craftModule != null && Plugin.Instance.craftModule.config.learnTables.Exists(x => x.id == drop.asset.id))
            {
                Console.WriteLine("Learn open work");
                Plugin.Instance.craftModule.OpenLearnMenu(__instance.player, drop);
                return true;
            }
            return true;
        }
    }
}
