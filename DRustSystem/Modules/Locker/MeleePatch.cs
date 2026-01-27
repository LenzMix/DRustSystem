using DRustSystem.Helpers;
using DRustSystem.Modules.Locker;
using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem
{

    [HarmonyPatch(typeof(UseableMelee), "fire")]
    public static class MeleePatch
    {
        [HarmonyPrefix]
        public static bool melee_Prefix(UseableMelee __instance)
        {
            Console.WriteLine("MeleePatch - Start damage barricade");
            Transform t = RaycastHelper.GetBarricadeTransform(__instance.player, out BarricadeData data, out BarricadeDrop bd);
            if (t == null) return true;
            var p = __instance.player;
            if (!p) return true;
            ushort itemID = p.equipment.itemID;
            Console.WriteLine("MeleePatch - Equipped item: " + itemID);
            if (itemID <= 0 || itemID == ushort.MaxValue) return true;
            ELockType locktype = ELockType.none;
            if (Plugin.Instance.lockerModule.config.codeLockID == itemID) locktype = ELockType.codelock;
            if (Plugin.Instance.lockerModule.config.keyLockID == itemID) locktype = ELockType.keylock;
            Console.WriteLine("MeleePatch - Player Get");
            if (locktype == ELockType.none) return true;
            if (Plugin.Instance.lockerModule.storages.Exists(x => x.drop == bd))
            {
                Plugin.Instance.hudModule.SendMessage(p, "Данный предмет уже имеет замок");
                return true;
            }
            Console.WriteLine("MeleePatch - Interactable is " + bd.interactable.GetType().Name);
            if (bd.interactable is InteractableStorage i)
            {
                Console.WriteLine("MeleePatch  - It's storage");
                LockItem li = Plugin.Instance.lockerModule.config.storageLockers.Find(xp => xp.items.Exists(yp => yp.itemID == bd.asset.id && yp.lockType == ELockType.none)).items.Find(xp => xp.lockType == locktype);
                if (li == null)
                {
                    Plugin.Instance.hudModule.SendMessage(p, "Данный предмет невозможно закрыть");
                    return true;
                }
                Console.WriteLine("MeleePatch - Storage in config");
                ushort health = bd.GetServersideData().barricade.health;
                byte[] state = bd.GetServersideData().barricade.state;
                UnityEngine.Vector3 point = bd.GetServersideData().point;
                UnityEngine.Quaternion rotation = bd.GetServersideData().rotation;
                ulong owner = bd.GetServersideData().owner;
                ulong group = bd.GetServersideData().group;
                byte x1;
                byte y1;
                ushort plant1;
                BarricadeManager.tryGetRegion(t, out x1, out y1, out plant1, out BarricadeRegion _);
                Console.WriteLine("MeleePatch - Get old barricade");
                foreach (SteamPlayer sp in Provider.clients.FindAll(xp => xp.player.inventory.isStoring && xp.player.inventory.storage == i))
                    sp.player.inventory.closeStorage();
                Console.WriteLine("MeleePatch - All storing player close storage");
                Items items = new Items(PlayerInventory.STORAGE);
                foreach (ItemJar ij in (bd.interactable as InteractableStorage).items.items)
                    items.addItem(ij.x, ij.y, ij.rot, ij.item);
                Console.WriteLine("MeleePatch - All items add");
                (bd.interactable as InteractableStorage).items.clear();
                BarricadeManager.destroyBarricade(bd, x1, y1, plant1);
                Console.WriteLine("MeleePatch - Destroy old barricade");
                Transform bt = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, li.itemID), health, state), point, rotation, owner, group);
                BarricadeDrop bd2 = BarricadeManager.FindBarricadeByRootTransform(bt);
                Console.WriteLine("MeleePatch - Created new barricade");
                // Проверить, делаем ли сюда мы предметы
                StorageItem si = new StorageItem
                {
                    drop = bd2,
                    code = "NN",
                    itemID = bd2.asset.id,
                    lockItemType = ELockItemType.storage,
                    lockType = locktype,
                    players = new List<ulong>
                    {
                        p.channel.owner.playerID.steamID.m_SteamID
                    },
                    pos = bd2.GetServersideData().point
                };
                Plugin.Instance.lockerModule.storages.Add(si);
                Console.WriteLine("Locker OnDamage - Storage added to info");
                byte x = p.equipment.equipped_x;
                byte y = p.equipment.equipped_y;
                byte page = p.equipment.equippedPage;
                p.inventory.removeItem(page, p.inventory.getIndex(page, x, y));
                p.inventory.ReceiveItemRemove(page, x, y);
                Console.WriteLine("Locker OnDamage - Removed locker item");
                if (locktype == ELockType.codelock)
                    Plugin.Instance.lockerModule.OpenCreateCodeUI(p.channel.owner.playerID.steamID, bd2.instanceID, ELockItemType.storage);
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(LockerModule.GetStorageTemp(si)));
                Console.WriteLine("Locker OnDamage - Save new locker");
                return true;
            }
            if (bd.interactable is InteractableDoor f)
            {
                Console.WriteLine("Locker OnDamage - It's door");
                LockItem li = Plugin.Instance.lockerModule.config.doorLockers.Find(xp => xp.items.Exists(yp => yp.itemID == bd.asset.id && yp.lockType == ELockType.none)).items.Find(xp => xp.lockType == locktype);
                if (li == null)
                {
                    Plugin.Instance.hudModule.SendMessage(p, "Данный предмет невозможно закрыть");
                    return true;
                }
                Console.WriteLine("Locker OnDamage - Door in config");
                ushort health = bd.GetServersideData().barricade.health;
                byte[] state = bd.GetServersideData().barricade.state;
                UnityEngine.Vector3 point = bd.GetServersideData().point;
                UnityEngine.Quaternion rotation = bd.GetServersideData().rotation;
                ulong owner = bd.GetServersideData().owner;
                ulong group = bd.GetServersideData().group;
                byte x1;
                byte y1;
                ushort plant1;
                BarricadeManager.tryGetRegion(t, out x1, out y1, out plant1, out BarricadeRegion _);
                Console.WriteLine("Locker OnDamage - Get old barricade");
                foreach (SteamPlayer sp in Provider.clients.FindAll(xp => xp.player.inventory.isStoring && xp.player.inventory.storage == f))
                    sp.player.inventory.closeStorage();
                Console.WriteLine("Locker OnDamage - All storing player close storage");
                BarricadeManager.destroyBarricade(bd, x1, y1, plant1);
                Console.WriteLine("Locker OnDamage - Destroy old barricade");
                Transform bt = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, li.itemID), health, state), point, rotation, owner, group);
                BarricadeDrop bd2 = BarricadeManager.FindBarricadeByRootTransform(bt);
                Console.WriteLine("Locker OnDamage - Created new barricade");
                StorageItem si = new StorageItem
                {
                    drop = bd2,
                    code = "NN",
                    itemID = bd2.asset.id,
                    lockItemType = ELockItemType.door,
                    lockType = locktype,
                    players = new List<ulong>
                    {
                        p.channel.owner.playerID.steamID.m_SteamID
                    },
                    pos = bd2.GetServersideData().point
                };
                Plugin.Instance.lockerModule.storages.Add(si);
                Console.WriteLine("Locker OnDamage - Door added to info");
                byte x = p.equipment.equipped_x;
                byte y = p.equipment.equipped_y;
                byte page = p.equipment.equippedPage;
                p.inventory.removeItem(page, p.inventory.getIndex(page, x, y));
                p.inventory.ReceiveItemRemove(page, x, y);
                Console.WriteLine("Locker OnDamage - Removed locker item");
                if (locktype == ELockType.codelock)
                    Plugin.Instance.lockerModule.OpenCreateCodeUI(p.channel.owner.playerID.steamID, bd2.instanceID, ELockItemType.door);
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(LockerModule.GetStorageTemp(si)));
                Console.WriteLine("Locker OnDamage - Save new locker");
                return true;
            }
            Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockers(LockerModule.GetStorageTemp(Plugin.Instance.lockerModule.storages)));
            return false;
        }
    }
}
