using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Respawn;
using Rocket.Unturned.Enumerations;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static DRustSystem.Helpers.InventoryHelper;

namespace DRustSystem.Modules.Sleeper
{
    public class SleeperModule
    {
        public ushort sleeperID = 0;
        public List<SleeperPack> sleepers = new List<SleeperPack>();
        public Coroutine destroyer = null;

        public SleeperModule()
        {
            //config = XMLBaseStorage.LoadRespawns();
            sleeperID = Plugin.Instance.Configuration.Instance.sleeperID;
            LoadSleepers();
            Rocket.Unturned.U.Events.OnPlayerDisconnected += DisconnectPlayer;
            //Rocket.Unturned.U.Events.OnPlayerConnected += ConnectPlayer;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved += OnStorageRemove;
            UnturnedPlayerEvents.OnPlayerInventoryAdded += OnStorageAdd;
            BarricadeManager.onDamageBarricadeRequested += OnDamage;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGesture;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
            sleepers = new List<SleeperPack>();
            destroyer = Plugin.Instance.StartCoroutine(AutoDestroyer());
            Rocket.Core.Logging.Logger.Log("Sleeper Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            //XMLBaseStorage.SaveSleeper(config);
            SaveSleepers();
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= DisconnectPlayer;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved -= OnStorageRemove;
            UnturnedPlayerEvents.OnPlayerInventoryAdded -= OnStorageAdd;
            BarricadeManager.onDamageBarricadeRequested -= OnDamage;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGesture;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            //Rocket.Unturned.U.Events.OnPlayerConnected -= ConnectPlayer;
            Plugin.Instance.StopCoroutine(destroyer);
            Rocket.Core.Logging.Logger.Log("Sleeper Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnLean(PlayerAnimator animator)
        {
            if (animator == null) return;
            if (!animator.leanRight) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform transform = RaycastHelper.GetBarricadeTransform(animator.player, out data, out drop);
            SleeperPack pack = sleepers.Find(x => x.position == data.point);
            if (pack == null) return;
            OpenSleeper(animator.player, pack);
        }

        private void OnGesture(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.Point && gesture != UnturnedPlayerEvents.PlayerGesture.PunchLeft && gesture != UnturnedPlayerEvents.PlayerGesture.PunchRight) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform transform = RaycastHelper.GetBarricadeTransform(player.Player, out data, out drop);
            SleeperPack pack = sleepers.Find(x => x.position == data.point);
            if (pack == null) return;
            OpenSleeper(player.Player, pack);
        }

        private void OpenSleeper(Player player, SleeperPack pack) => player.inventory.openStorage(pack.storage);

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            SleeperPack sp = sleepers.Find(x => x.position == drop.GetServersideData().point);
            if (sp == null) return;
            if (drop.GetServersideData().barricade.health < pendingTotalDamage)
            {
                foreach (SteamPlayer s in Provider.clients.FindAll(x => x.player.inventory.storage == sp.storage))
                    s.player.inventory.closeStorage();
                sleepers.RemoveAll(x => x.position == drop.GetServersideData().point);
            }
            Plugin.Instance.DatabaseStorage.SaveSleeper(sp.playerid, null);
        }

        public IEnumerator AutoDestroyer()
        {
            while (true)
            {
                for (int i = sleepers.Count() - 1; i >= 0; i--)
                {
                    SleeperPack pack = sleepers[i];
                    if (pack.exitPoint.AddDays(7) > DateTime.Now) continue;
                    Transform t = RaycastHelper.GetBarricadeTransform(pack.position);
                    BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                    foreach (SteamPlayer s in Provider.clients.FindAll(x => x.player.inventory.storage == pack.storage))
                        s.player.inventory.closeStorage();
                    if (drop != null)
                    {
                        byte x;
                        byte y;
                        ushort plant;
                        BarricadeManager.tryGetPlant(t, out x, out y, out plant, out BarricadeRegion _);
                        ((InteractableMannequin)drop.interactable).clearClothes();
                        BarricadeManager.destroyBarricade(drop, x, y, plant);
                    }
                    if (sleepers[i].instanceID == pack.instanceID) sleepers.RemoveAt(i);
                    Plugin.Instance.DatabaseStorage.SaveSleeper(pack.playerid, null);
                }
                yield return new WaitForSeconds(3600f);
            }
        }

        private void OnStorageAdd(UnturnedPlayer player, InventoryGroup inventoryGroup, byte inventoryIndex, ItemJar P)
        {
            if (!player.Player.inventory.isStoring) return;
            if (inventoryIndex != 7) return;
            SleeperPack sp = sleepers.Find(x => x.storage == player.Player.inventory.storage);
            if (sp == null) return;
            sp.inventory.items.Add(new InventoryItem
            {
                page = byte.MaxValue,
                x = byte.MaxValue,
                y = byte.MaxValue,
                x_deadpack = P.x,
                y_deadpack = P.y,
                rot = P.rot,
                id = P.item.id,
                amount = P.item.amount,
                quality = P.item.quality,  
                state = P.item.state
            });
        }

        private void OnStorageRemove(UnturnedPlayer player, InventoryGroup inventoryGroup, byte inventoryIndex, ItemJar P)
        {
            if (!player.Player.inventory.isStoring) return;
            if (inventoryIndex != 7) return;
            SleeperPack sp = sleepers.Find(x => x.storage == player.Player.inventory.storage);
            if (sp == null) return;
            sp.inventory.items.RemoveAll(x => x.x_deadpack == P.x && x.y_deadpack == P.y);
        }

        public void ConnectPlayer(UnturnedPlayer player)
        {
            SleeperPack sp = sleepers.Find(x => x.playerid == player.CSteamID.m_SteamID);
            if (sp == null) return;
            InventoryHelper.ClearItems(player);
            sp.storage.items.clear();
            foreach (SteamPlayer s in Provider.clients.FindAll(x => x.player.inventory.storage == sp.storage))
                s.player.inventory.closeStorage();
            Transform t = RaycastHelper.GetBarricadeTransform(sp.position);
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
            if (drop != null)
            {
                byte x;
                byte y;
                ushort plant;
                BarricadeManager.tryGetPlant(t, out x, out y, out plant, out BarricadeRegion _);
                ((InteractableMannequin)drop.interactable).clearClothes();
                BarricadeManager.destroyBarricade(drop, x, y, plant); 
            }
            player.Teleport(sp.position, 0);
            InventoryHelper.GiveItems(player,sp.inventory);
            sleepers.RemoveAll(x => x.playerid == player.CSteamID.m_SteamID);
            Plugin.Instance.DatabaseStorage.SaveSleeper(player.CSteamID.m_SteamID, null);
        }

        private void DisconnectPlayer(UnturnedPlayer player)
        {
            if (player.Player.life.isDead) return;
            ListInventory inventory = InventoryHelper.GetItems(player);
            Transform sleeper = BarricadeManager.dropNonPlantedBarricade(new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, sleeperID)), player.Position, new UnityEngine.Quaternion(), player.CSteamID.m_SteamID, 0);
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(sleeper);
            InteractableStorage storage = new InteractableStorage();
            Items items = new Items(PlayerInventory.STORAGE);
            items.resize((byte)10, (byte)250);
            typeof(InteractableStorage).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue((object)storage, items);
            InteractableMannequin interactable = (InteractableMannequin)drop.interactable;
            foreach (InventoryItem item in inventory.items)
            {
                byte x;
                byte y;
                byte rot;
                if (!storage.items.tryFindSpace(((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_x, ((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_y, out x, out y, out rot)) continue;
                item.x_deadpack = x; item.y_deadpack = y;
                storage.items.addItem(x, y, rot, new Item(item.id, item.amount, item.quality, item.state));
            }
            interactable.updateClothes(
                inventory.shirt, inventory.shirtQuality, inventory.shirtState, 
                inventory.pants, inventory.pantsQuality, inventory.pantsState, 
                inventory.hat, inventory.hatQuality, inventory.hatState, 
                inventory.backpack, inventory.backpackQuality, inventory.backpackState, 
                inventory.vest, inventory.vestQuality, inventory.vestState, 
                inventory.mask, inventory.maskQuality, inventory.maskState, 
                inventory.glasses, inventory.glassesQuality, inventory.glassesState);
            SleeperPack pack = new SleeperPack
            {
                storage = storage,
                playerName = player.DisplayName,
                inventory = inventory,
                exitPoint = DateTime.Now,
                instanceID = drop.instanceID,
                mannequin = interactable,
                playerid = player.CSteamID.m_SteamID,
                position = player.Position
            };
            SleeperPackDB packDB = new SleeperPackDB
            {
                playerid = pack.playerid,
                playerName = pack.playerName,
                instanceID = pack.instanceID,
                exitPoint = pack.exitPoint,
                inventory = pack.inventory,
                position = pack.position
            };
            sleepers.Add(pack);
            Plugin.Instance.DatabaseStorage.SaveSleeper(player.CSteamID.m_SteamID, packDB);
        }

        public void KillPlayer(UnturnedPlayer player)
        {
            player.Player.inventory.closeStorage();
            InventoryHelper.ClearItems(player);
            player.Player.life.askDamage(255, player.Position, EDeathCause.ARENA, ELimb.SKULL, new Steamworks.CSteamID(), out EPlayerKill _);
        }

        private void LoadSleepers()
        {
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetSleepersAsync());
        }

        internal void LoadSleepersFinish(List<SleeperPackDB> p)
        {
            List<SleeperPack> Nsleepers = new List<SleeperPack>();
            foreach (SleeperPackDB pack in p)
            {
                Transform barricade = RaycastHelper.GetBarricadeTransform(pack.position);
                if (barricade == null) continue;
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(barricade);
                if (drop == null) continue;
                if (!(drop.interactable is InteractableMannequin)) continue;
                InteractableStorage storage = new InteractableStorage();
                Items items = new Items(PlayerInventory.STORAGE);
                items.resize((byte)10, (byte)250);
                typeof(InteractableStorage).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue((object)storage, items);
                ListInventory inventory = pack.inventory;
                InteractableMannequin interactable = (InteractableMannequin)drop.interactable;
                foreach (InventoryItem item in inventory.items)
                {
                    byte x;
                    byte y;
                    byte rot;
                    if (!storage.items.tryFindSpace(((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_x, ((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_y, out x, out y, out rot)) continue;
                    item.x_deadpack = x; item.y_deadpack = y;
                    storage.items.addItem(x, y, rot, new Item(item.id, item.amount, item.quality, item.state));
                }
                interactable.updateClothes(
                    inventory.shirt, inventory.shirtQuality, inventory.shirtState,
                    inventory.pants, inventory.pantsQuality, inventory.pantsState,
                    inventory.hat, inventory.hatQuality, inventory.hatState,
                    inventory.backpack, inventory.backpackQuality, inventory.backpackState,
                    inventory.vest, inventory.vestQuality, inventory.vestState,
                    inventory.mask, inventory.maskQuality, inventory.maskState,
                    inventory.glasses, inventory.glassesQuality, inventory.glassesState);
                SleeperPack newPack = new SleeperPack
                {
                    storage = storage,
                    playerName = pack.playerName,
                    inventory = inventory,
                    exitPoint = DateTime.Now,
                    instanceID = drop.instanceID,
                    playerid = pack.playerid,
                    position = pack.position
                };
                Nsleepers.Add(newPack);
            }
            sleepers = Nsleepers;
        }

        private void SaveSleepers()
        {
            List<SleeperPackDB> sleepersDB = new List<SleeperPackDB>();
            foreach (SleeperPack pack in sleepers)
            {
                SleeperPackDB packDB = new SleeperPackDB
                {
                    playerName = pack.playerName,
                    playerid = pack.playerid,
                    position = pack.position,
                    exitPoint = pack.exitPoint,
                    instanceID = pack.instanceID,
                    inventory = pack.inventory,
                };
                sleepersDB.Add(packDB);
            }
        }
    }

    public class SleeperPack
    {
        public ulong playerid;
        public string playerName;
        public UnityEngine.Vector3 position;
        public uint instanceID;
        public InteractableMannequin mannequin;
        public InteractableStorage storage;
        public ListInventory inventory;
        public DateTime exitPoint;
    }

    public class SleeperPackDB
    {
        public ulong playerid;
        public string playerName;
        public UnityEngine.Vector3 position;
        public uint instanceID;
        public ListInventory inventory;
        public DateTime exitPoint;
    }
}
