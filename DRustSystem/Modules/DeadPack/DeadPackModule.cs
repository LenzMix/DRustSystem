using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using DRustSystem.Helpers;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using System.Runtime.Remoting.Messaging;
using Rocket.Unturned.Events;
using System.Reflection;
using System.Collections;
using DRustSystem.Component;
using Steamworks;
using System.Numerics;

namespace DRustSystem.Modules.DeadPackModule
{
    public class DeadPackModule
    {
        public List<DeadPack> Packs = new List<DeadPack>();
        public Coroutine DeadPackKiller = null;
        public Coroutine DeadPackLook = null;

        public ushort HUDID = 0;
        public short HUDKey = 0;

        public DeadPackModule() 
        {
            DestroyAllDeadPack();
            Packs = new List<DeadPack>();
            HUDKey = Plugin.Instance.Configuration.Instance.HUDKey;
            HUDID = Plugin.Instance.Configuration.Instance.HUDID;
            UnturnedPlayerEvents.OnPlayerDeath += UnturnedPlayerEvents_OnPlayerDeath;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += UnturnedPlayerEvents_OnPlayerUpdateGesture;
            BarricadeManager.onDamageBarricadeRequested += onDamage;
            DeadPackKiller = Plugin.Instance.StartCoroutine(DPKiller());
            //DeadPackLook = Plugin.Instance.StartCoroutine(DPLook());
            BarricadeManager.onOpenStorageRequested += OnStorageRequest;
            Rocket.Core.Logging.Logger.Log("DeadPack Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            BarricadeManager.onDamageBarricadeRequested -= onDamage;
            DestroyAllDeadPack();
            Packs = new List<DeadPack>();
            Plugin.Instance.StopCoroutine(DeadPackKiller);
            //Plugin.Instance.StopCoroutine(DeadPackLook);
            UnturnedPlayerEvents.OnPlayerDeath -= UnturnedPlayerEvents_OnPlayerDeath;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= UnturnedPlayerEvents_OnPlayerUpdateGesture;
            BarricadeManager.onOpenStorageRequested -= OnStorageRequest;
            DeadPackKiller = null;
            DeadPackLook = null;
            Rocket.Core.Logging.Logger.Log("DeadPack Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnStorageRequest(CSteamID instigator, InteractableStorage storage, ref bool shouldAllow)
        {
            var p = PlayerTool.getPlayer(instigator);
            if (!p) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(p, out data, out drop);
            if (t == null) return;
            if (drop.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID) return;
            DeadPack dp = Packs.Find(x => x.position == data.point);
            if (dp == null) return;
            shouldAllow = false;
            p.inventory.openStorage(dp.storage);
        }

        private void onDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            byte x;
            byte y;
            ushort plant;
            BarricadeManager.tryGetRegion(barricadeTransform, out x, out y, out plant, out BarricadeRegion _);
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (bd.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID) return;
            DeadPack dp = Packs.Find(l => l.position == bd.GetServersideData().point);
            if (dp == null) return;
            if (!PlayerTool.getPlayer(instigatorSteamID)) return;
            shouldAllow = false;
            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.inventory.storage == dp.storage)
                    sp.player.inventory.closeStorage();
            BarricadeManager.destroyBarricade(bd,x,y,plant);
            foreach (ItemJar item in dp.storage.items.items)
                ItemManager.dropItem(new Item(item.item.id, item.item.amount, item.item.quality, item.item.state), dp.position, false, true, true);
            
        }

        public IEnumerator DPKiller()
        {
            float second = Plugin.Instance.Configuration.Instance.DeadPackLifeTime;
            while (true)
            {
                for (int i = Packs.Count - 1; i >= 0; i--)
                {
                    DeadPack dp = Packs[i];
                    if (dp.deadTime.AddSeconds(second) > DateTime.Now && dp.storage.items.items.Count > 0) continue;
                    
                    Transform barricadeTransform = RaycastHelper.GetBarricadeTransform(dp.position);
                    if (barricadeTransform == null)
                    {
                        Packs.RemoveAt(i);
                        continue;
                    }
                    BarricadeDrop bdrop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
                    if (bdrop.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID)
                    {
                        Packs.RemoveAt(i);
                        continue;
                    }
                    byte x;
                    byte y;
                    ushort plant;
                    BarricadeManager.tryGetRegion(barricadeTransform, out x, out y, out plant, out BarricadeRegion _);
                    BarricadeData bdata = bdrop.GetServersideData();
                    if (bdrop.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID) continue;
                    BarricadeManager.destroyBarricade(bdrop, x, y, plant);

                    foreach (SteamPlayer sp in Provider.clients.FindAll(x1 => x1.player.inventory.isStoring && x1.player.inventory.storage.GetInstanceID() == dp.storage.GetInstanceID()))
                        sp.player.inventory.closeStorage();

                    Packs.RemoveAt(i);
                }
                yield return new WaitForSeconds(1f);
            }
        }

        private void UnturnedPlayerEvents_OnPlayerUpdateGesture(Rocket.Unturned.Player.UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.PunchLeft && gesture != UnturnedPlayerEvents.PlayerGesture.PunchRight && gesture != UnturnedPlayerEvents.PlayerGesture.Point) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(player.Player, out data, out drop);
            if (t == null) return;
            if (drop.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID) return;
            DeadPack dp = Packs.Find(x => x.position == data.point);
            if (dp == null) return;
            if (dp.storage.items.items.Count <= 0) return;
            player.Inventory.openStorage(dp.storage);
        }

        private void UnturnedPlayerEvents_OnPlayerDeath(Rocket.Unturned.Player.UnturnedPlayer player, EDeathCause cause, ELimb limb, Steamworks.CSteamID murderer)
        {
            InventoryHelper.ListInventory ListItems = InventoryHelper.GetItems(player);
            InventoryHelper.ClearItems(player);

            ItemBarricadeAsset asset = (ItemBarricadeAsset)Assets.find(EAssetType.ITEM, Plugin.Instance.Configuration.Instance.DeadPackID);
            Barricade barricade = new Barricade(asset, asset.health, asset.getState());
            Transform transform = BarricadeManager.dropNonPlantedBarricade(barricade, player.Position, BarricadeManager.getRotation(barricade.asset, 0, 0, 0), 0, 0);
            BarricadeDrop barricadeByRootTransform2 = BarricadeManager.FindBarricadeByRootTransform(transform);
            byte num1;
            byte num2;
            ushort plant;
            BarricadeManager.tryGetRegion(transform, out num2, out num1, out plant, out BarricadeRegion _);
            BarricadeData serversideData2 = barricadeByRootTransform2.GetServersideData();

            InteractableStorage storage = (InteractableStorage)barricadeByRootTransform2.interactable;
            Items items = new Items(PlayerInventory.STORAGE);
            items.resize((byte)10, (byte)250);
            typeof(InteractableStorage).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue((object)storage, items);

            if (ListItems.shirt > 0) storage.items.tryAddItem(new Item(ListItems.shirt, 1, ListItems.shirtQuality, ListItems.shirtState));
            if (ListItems.pants > 0) storage.items.tryAddItem(new Item(ListItems.pants, 1, ListItems.pantsQuality, ListItems.pantsState));
            if (ListItems.vest > 0) storage.items.tryAddItem(new Item(ListItems.vest, 1, ListItems.vestQuality, ListItems.vestState));
            if (ListItems.backpack > 0) storage.items.tryAddItem(new Item(ListItems.backpack, 1, ListItems.backpackQuality, ListItems.backpackState));
            if (ListItems.mask > 0) storage.items.tryAddItem(new Item(ListItems.mask, 1, ListItems.maskQuality, ListItems.maskState));
            if (ListItems.hat > 0) storage.items.tryAddItem(new Item(ListItems.hat, 1, ListItems.hatQuality, ListItems.hatState));
            if (ListItems.glasses > 0) storage.items.tryAddItem(new Item(ListItems.glasses, 1, ListItems.glassesQuality, ListItems.glassesState));
            foreach (InventoryHelper.InventoryItem item in ListItems.items)
                storage.items.tryAddItem(new Item(item.id, item.amount, item.quality, item.state));

            if (storage.items.items.Count <= 0) return;

            DeadPack dp = new DeadPack { 
                position = serversideData2.point,
                storage = storage,
                deadTime = DateTime.Now,
                playerName = player.DisplayName,
                steamid = player.CSteamID.m_SteamID
            };

            Packs.Add(dp);
        }

        public void DestroyAllDeadPack()
        {
            List<Transform> result = new List<Transform>();
            BarricadeManager.getBarricadesInRadius(new UnityEngine.Vector3(0, 0, 0), float.MaxValue, result);
            foreach (Transform bt in result)
            {
                Transform barricadeTransform = RaycastHelper.GetBarricadeTransform(bt.position);
                if (barricadeTransform == null) continue;
                BarricadeDrop bdrop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
                byte x;
                byte y;
                ushort plant;
                BarricadeManager.tryGetRegion(barricadeTransform, out x, out y, out plant, out BarricadeRegion _);
                BarricadeData bdata = bdrop.GetServersideData();
                if (bdrop.asset.id != Plugin.Instance.Configuration.Instance.DeadPackID) continue;
                BarricadeManager.destroyBarricade(bdrop, x, y, plant);
            }
        }
    }

    public class DeadPack 
    {
        public string playerName;
        public ulong steamid;
        public UnityEngine.Vector3 position = UnityEngine.Vector3.zero;
        public InteractableStorage storage = null;
        public DateTime deadTime = DateTime.Now;
    }
}
