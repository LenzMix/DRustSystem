using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Kits;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Security;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Locker
{
    public class LockerModule
    {
        public LockerConfig config = null;
        public List<StorageItem> storages = null;
        public LockerUI lockerUI = null;

        public LockerModule()
        {
            config = XMLBaseStorage.LoadLockers();
            lockerUI = new LockerUI();
            storages = new List<StorageItem>();
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetLockersAsync());

            BarricadeManager.onOpenStorageRequested += OnStorageRequest;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGesture;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
            EffectManager.onEffectButtonClicked += lockerUI.OnUI;
            BarricadeManager.onDamageBarricadeRequested += OnDamage;
            BarricadeDrop.OnSalvageRequested_Global += OnSalvage;
            Rocket.Core.Logging.Logger.Log("Lockers Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            XMLBaseStorage.SaveLockers(config);
            BarricadeManager.onOpenStorageRequested -= OnStorageRequest;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGesture;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            EffectManager.onEffectButtonClicked -= lockerUI.OnUI;
            Plugin.Instance.DatabaseStorage.SaveLockersAsync(storages);
            BarricadeManager.onDamageBarricadeRequested -= OnDamage;
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvage;
            lockerUI = null;
            Rocket.Core.Logging.Logger.Log("Lockers Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (!storages.Exists(x => x.instanceID == bd.instanceID))
            {
                var p = PlayerTool.getPlayer(instigatorSteamID);
                if (!p) return;
                ushort itemID = p.equipment.itemID;
                if (itemID <= 0) return;
                ELockType locktype = ELockType.none;
                if (config.codeLockID == itemID) locktype = ELockType.codelock;
                if (config.keyLockID == itemID) locktype = ELockType.keylock;
                if (locktype == ELockType.none) return;
                if (bd.interactable is InteractableStorage)
                {
                    if (!config.storageLockers.Exists(x => x.items.Exists(y => y.itemID == bd.asset.id && y.lockType == ELockType.none))) return;
                    LockItem li = config.storageLockers.Find(x => x.items.Exists(y => y.itemID == bd.asset.id && y.lockType == ELockType.none)).items.Find(x => x.lockType == locktype);
                    ushort health = bd.GetServersideData().barricade.health;
                    byte[] state = bd.GetServersideData().barricade.state;
                    UnityEngine.Vector3 point = bd.GetServersideData().point;
                    UnityEngine.Quaternion rotation = bd.GetServersideData().rotation;
                    ulong owner = bd.GetServersideData().owner;
                    ulong group = bd.GetServersideData().group;
                    byte x1;
                    byte y1;
                    ushort plant1;
                    BarricadeManager.tryGetRegion(barricadeTransform, out x1, out y1, out plant1, out BarricadeRegion _);
                    foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.isStoring && x.player.inventory.storage.GetInstanceID() == bd.instanceID))
                        sp.player.inventory.closeStorage();
                    Items items = new Items(PlayerInventory.STORAGE);
                    foreach (ItemJar ij in (bd.interactable as InteractableStorage).items.items)
                        items.addItem(ij.x, ij.y, ij.rot, ij.item);
                    (bd.interactable as InteractableStorage).items.clear();
                    BarricadeManager.destroyBarricade(bd, x1, y1, plant1);
                    Transform bt = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, li.itemID), health, state), point, rotation, owner, group);
                    BarricadeDrop bd2 = BarricadeManager.FindBarricadeByRootTransform(bt);
                    // Проверить, делаем ли сюда мы предметы
                    StorageItem si = new StorageItem
                    {
                        instanceID = bd2.instanceID,
                        code = "NN",
                        itemID = bd2.asset.id,
                        lockItemType = ELockItemType.storage,
                        lockType = locktype,
                        players = new List<ulong>
                        {
                            instigatorSteamID.m_SteamID
                        },
                        pos = bd2.GetServersideData().point
                    };
                    storages.Add(si);
                    p.inventory.removeItem(p.equipment.equippedPage, p.inventory.getIndex(p.equipment.equippedPage, p.equipment.equipped_x, p.equipment.equipped_y));
                    if (locktype == ELockType.codelock)
                        OpenCreateCodeUI(instigatorSteamID, bd2.instanceID, ELockItemType.storage);
                    shouldAllow = false;
                    Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(si));
                    return;
                }
                if (bd.interactable is InteractableDoor)
                {
                    if (!config.doorLockers.Exists(x => x.items.Exists(y => y.itemID == bd.asset.id && y.lockType == ELockType.none))) return;
                    LockItem li = config.doorLockers.Find(x => x.items.Exists(y => y.itemID == bd.asset.id && y.lockType == ELockType.none)).items.Find(x => x.lockType == locktype);
                    ushort health = bd.GetServersideData().barricade.health;
                    byte[] state = bd.GetServersideData().barricade.state;
                    UnityEngine.Vector3 point = bd.GetServersideData().point;
                    UnityEngine.Quaternion rotation = bd.GetServersideData().rotation;
                    ulong owner = bd.GetServersideData().owner;
                    ulong group = bd.GetServersideData().group;
                    byte x1;
                    byte y1;
                    ushort plant1;
                    BarricadeManager.tryGetRegion(barricadeTransform, out x1, out y1, out plant1, out BarricadeRegion _);
                    foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.isStoring && x.player.inventory.storage.GetInstanceID() == bd.instanceID))
                        sp.player.inventory.closeStorage();
                    BarricadeManager.destroyBarricade(bd, x1, y1, plant1);
                    Transform bt = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, li.itemID), health, state), point, rotation, owner, group);
                    BarricadeDrop bd2 = BarricadeManager.FindBarricadeByRootTransform(bt);
                    StorageItem si = new StorageItem
                    {
                        instanceID = bd2.instanceID,
                        code = "NN",
                        itemID = bd2.asset.id,
                        lockItemType = ELockItemType.door,
                        lockType = locktype,
                        players = new List<ulong>
                        {
                            instigatorSteamID.m_SteamID
                        },
                        pos = bd2.GetServersideData().point
                    };
                    storages.Add(si);
                    p.inventory.removeItem(p.equipment.equippedPage, p.inventory.getIndex(p.equipment.equippedPage, p.equipment.equipped_x, p.equipment.equipped_y));
                    if (locktype == ELockType.codelock)
                        OpenCreateCodeUI(instigatorSteamID, bd2.instanceID, ELockItemType.door);
                    shouldAllow = false;
                    Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(si));
                    return;
                }
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockers(storages));
            }
            else
            {
                ushort damage = pendingTotalDamage;
                if (bd.GetServersideData().barricade.health < pendingTotalDamage)
                {
                    storages.RemoveAll(x => x.instanceID == bd.instanceID);
                    Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockerAsync(bd.instanceID));
                    shouldAllow = true;
                    return;
                }
            }
        }

        public void CloseUI(Player p)
        {
            EffectManager.askEffectClearByID(config.LockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID));
            StorageItem si = storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID);
            if (si != null && si.lockType == ELockType.codelock && si.code == "NN")
                DropLock(p, p.GetComponent<LockerComponent>().instanceID);
            p.GetComponent<LockerComponent>().isUI = false;
            p.GetComponent<LockerComponent>().instanceID = uint.MaxValue;
            p.GetComponent<LockerComponent>().code = "";
            p.GetComponent<LockerComponent>().isCodeLock = false;
            p.GetComponent<LockerComponent>().isChangeCode = false;
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
        }

        public void DropLock(Player p, uint instanceID)
        {
            StorageItem si = storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID);
            if (si == null) return;
            ELockType type = si.lockType;
            Transform item = RaycastHelper.GetBarricadeTransform(si.pos);
            if (item == null) return;
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(item);
            if (bd.instanceID != si.instanceID) return;
            //if (!si.players.Contains(p.channel.owner.playerID.steamID.m_SteamID)) return;
            ushort lowItem = si.lockItemType == ELockItemType.storage ? config.storageLockers.Find(x => x.items.Exists(y => y.itemID == si.itemID && y.lockType == type)).items.Find(x => x.lockType == ELockType.none).itemID : config.doorLockers.Find(x => x.items.Exists(y => y.itemID == si.itemID && y.lockType == type)).items.Find(x => x.lockType == ELockType.none).itemID;
            ushort health = bd.GetServersideData().barricade.health;
            byte[] state = bd.GetServersideData().barricade.state;
            UnityEngine.Vector3 point = bd.GetServersideData().point;
            UnityEngine.Quaternion rotation = bd.GetServersideData().rotation;
            ulong owner = bd.GetServersideData().owner;
            ulong group = bd.GetServersideData().group;
            byte x1;
            byte y1;
            ushort plant1;
            Items items = new Items(PlayerInventory.STORAGE);
            if (bd.interactable is InteractableStorage ints)
            {
                foreach (ItemJar ij in ints.items.items)
                    items.addItem(ij.x, ij.y, ij.rot, ij.item);
                ints.items.clear();
            }
            BarricadeManager.tryGetRegion(item, out x1, out y1, out plant1, out BarricadeRegion _);
            foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.isStoring && x.player.inventory.storage.GetInstanceID() == si.instanceID))
                sp.player.inventory.closeStorage();
            BarricadeManager.destroyBarricade(bd, x1, y1, plant1);
            Transform bt = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, lowItem), health, state), point, rotation, owner, group);
            BarricadeDrop bd2 = BarricadeManager.FindBarricadeByRootTransform(bt);
            SDG.Unturned.Item i = new SDG.Unturned.Item(si.lockType == ELockType.keylock ? config.keyLockID : config.codeLockID, true);
            if (p != null)
            {
                if (!p.inventory.tryAddItemAuto(i, true, true, true, true)) ItemManager.dropItem(i, p.transform.position, true, true, true);
            }
            else ItemManager.dropItem(i, si.pos, true, true, true);
            storages.RemoveAll(x => x.instanceID == si.instanceID);
            Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockerAsync(si.instanceID));
        }

        private void OpenCreateCodeUI(CSteamID instigatorSteamID, uint instanceID, ELockItemType lockType)
        {
            StorageItem storageItem = storages.Find(x => x.instanceID == instanceID && x.lockItemType == lockType && x.lockType == ELockType.codelock && x.players.Contains(instigatorSteamID.m_SteamID));
            if (storageItem == null) return;
            var p = PlayerTool.getPlayer(instigatorSteamID);
            if (p == null) return;
            p.GetComponent<LockerComponent>().isUI = true;
            p.GetComponent<LockerComponent>().instanceID = instanceID;
            p.GetComponent<LockerComponent>().code = "";
            p.GetComponent<LockerComponent>().isCodeLock = true;
            p.GetComponent<LockerComponent>().isChangeCode = true;
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffect(config.LockUIID, config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "Меню замка");
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_frame", true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "cirlce_frame", false);
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", "");
        }

        private void OnSalvage(BarricadeDrop barricade, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            if (storages.Exists(x => x.instanceID == barricade.instanceID)) shouldAllow = false;
            shouldAllow = true;
            return;
        }

        private void OnGesture(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.Point) return;
            GetStorageMenu(player.Player);
        }

        private void OnLean(PlayerAnimator animator)
        {
            if (animator.leanRight == false) return;
            if (animator.player.equipment.itemID > 0 && ((ItemAsset)Assets.find(EAssetType.ITEM, animator.player.equipment.itemID)).type == EItemType.GUN) return;
            GetStorageMenu(animator.player);
        }

        private void GetStorageMenu(Player player)
        {
            BarricadeData data;
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(player, out data, out drop);
            if (t == null) return;
            StorageItem item = storages.Find(x => x.instanceID == data.instanceID);
            if (item == null) return;
            if (item.lockType == ELockType.keylock && !item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)) return;
            if (item.lockType == ELockType.codelock && item.code == "NN") return;
            EffectManager.sendUIEffect(config.LockUIID, config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Меню замка");
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            player.GetComponent<LockerComponent>().isUI = true;
            player.GetComponent<LockerComponent>().instanceID = item.instanceID;
            player.GetComponent<LockerComponent>().code = "";
            player.GetComponent<LockerComponent>().isChangeCode = false;
            player.GetComponent<LockerComponent>().isCodeLock = false;
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "codelock_frame", false);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_frame", true);
            if (item.lockItemType == ELockItemType.door)
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_horn_button", true);
            else
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_horn_button", false);
            if (item.lockType == ELockType.codelock)
                if (item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                {
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button", false);
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button", true);
                }
                else
                {
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button", true);
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button", false);
                }
            else
            {
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button", false);
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button", false);
            }
            if (item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_lockdrop_button", true);
            else
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_lockdrop_button", false);

        }


        private void OnStorageRequest(CSteamID instigator, InteractableStorage storage, ref bool shouldAllow)
        {
            if (!storages.Exists(x => x.instanceID == storage.GetInstanceID()))
            {
                shouldAllow = true;
                return;
            }
            StorageItem si = storages.Find(x => x.instanceID == storage.GetInstanceID());
            if (si.players.Contains(instigator.m_SteamID))
            {
                if (si.lockType == ELockType.codelock)
                    EffectManager.sendEffect(config.GoodCodeEffectID, 5, storage.transform.position);
                if (si.lockType == ELockType.keylock)
                    EffectManager.sendEffect(config.GoodKeyEffectID, 5, storage.transform.position);
                shouldAllow = true;
                return;
            }
            config.storageLockers.Find(x => x.items.Exists(y => y.itemID == si.itemID)).items.Find(x => x.itemID == si.itemID);
            shouldAllow = false;
            if (si.lockType == ELockType.codelock)
            {
                EffectManager.sendEffect(config.WrongCodeEffectID, 5, storage.transform.position);
                /*var p = PlayerTool.getPlayer(instigator);
                if (p == null) return;
                EPlayerKill kill;
                p.life.askDamage(Convert.ToByte(config.damagePerWrongCode), storage.transform.position, EDeathCause.BURNING, ELimb.RIGHT_HAND, new CSteamID(), out kill);*/
            }
            if (si.lockType == ELockType.keylock)
                EffectManager.sendEffect(config.WrongKeyEffectID, 5, storage.transform.position);
            return;
        }

        internal void CheckStorages(List<StorageItem> s)
        {
            foreach (StorageItem si in s)
            {
                Transform t = RaycastHelper.GetBarricadeTransform(si.pos);
                BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(t);
                if (bd.instanceID == si.instanceID && bd.asset.id == si.itemID) 
                { 
                    storages.Add(si);
                    continue;
                }
                if (t == null) continue;
                storages.Add(new StorageItem
                {
                    instanceID = bd.instanceID,
                    pos = si.pos,
                    code = si.code,
                    itemID = si.itemID,
                    lockItemType = si.lockItemType,
                    lockType = si.lockType,
                    players = si.players,
                });
            }
        }

        internal void AddNumber(Player p, int i)
        {
            if (p.GetComponent<LockerComponent>().code.Length < 4) storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID).code = p.GetComponent<LockerComponent>().code + i.ToString();
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", p.GetComponent<LockerComponent>().code);
            if (p.GetComponent<LockerComponent>().code.Length < 4) return;
            if (p.GetComponent<LockerComponent>().isChangeCode)
            {
                StorageItem storageItem = storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID);
                if (storageItem == null) return;
                if (storageItem.players.Contains(p.channel.owner.playerID.steamID.m_SteamID))
                {
                    storageItem.code = p.GetComponent<LockerComponent>().code;
                    EffectManager.sendEffect(config.GoodCodeEffectID, 5, storageItem.pos);
                }
                else
                {
                    EffectManager.sendEffect(config.WrongCodeEffectID, 5, storageItem.pos);
                }
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID)));
            }
            else
            {
                StorageItem storageItem = storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID);
                if (storageItem == null) return;
                if (storageItem.code == p.GetComponent<LockerComponent>().code && !storageItem.players.Contains(p.channel.owner.playerID.steamID.m_SteamID))
                {
                    storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID).players.Add(p.channel.owner.playerID.steamID.m_SteamID);
                    EffectManager.sendEffect(config.GoodCodeEffectID, 5, storageItem.pos);
                }
                else
                {
                    EffectManager.sendEffect(config.WrongCodeEffectID, 5, storageItem.pos);
                    p.life.askDamage(Convert.ToByte(config.damagePerWrongCode), p.transform.position, EDeathCause.ACID, ELimb.RIGHT_ARM, new CSteamID(), out EPlayerKill _);
                }
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID)));
            }
            CloseUI(p);
        }

        internal void ClearNumber(Player player)
        {
            player.GetComponent<LockerComponent>().code = "";
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "codelock_input", player.GetComponent<LockerComponent>().code);
        }

        internal void TryCode(Player p)
        {
            StorageItem storageItem = storages.Find(x => x.instanceID == p.GetComponent<LockerComponent>().instanceID);
            if (storageItem == null) return;
            p.GetComponent<LockerComponent>().isUI = true;
            p.GetComponent<LockerComponent>().code = "";
            p.GetComponent<LockerComponent>().isCodeLock = true;
            p.GetComponent<LockerComponent>().isChangeCode = false;
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_frame", true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "cirlce_frame", false);
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", "");
        }
    }

    public class StorageItem
    {
        public ushort itemID;
        public uint instanceID;
        public UnityEngine.Vector3 pos;
        public ELockType lockType;
        public ELockItemType lockItemType;
        public string code;
        public List<ulong> players;
    }

    public enum ELockItemType
    {
        none,
        door,
        storage
    }
}
