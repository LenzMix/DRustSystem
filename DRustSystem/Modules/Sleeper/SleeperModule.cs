using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Respawn;
using Rocket.Unturned.Enumerations;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.NetTransport;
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
using static SDG.Provider.SteamGetInventoryResponse;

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
            sleepers = new List<SleeperPack>();
            LoadSleepers();
            Rocket.Unturned.U.Events.OnPlayerDisconnected += DisconnectPlayer;
            //Rocket.Unturned.U.Events.OnPlayerConnected += ConnectPlayer;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved += OnStorageRemove;
            UnturnedPlayerEvents.OnPlayerInventoryAdded += OnStorageAdd;
            BarricadeManager.onDamageBarricadeRequested += OnDamage;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGesture;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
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
            if (animator.lean > -0.5) return; // теперь и -1, и +1

            Transform t = RaycastHelper.GetBarricadeTransform(animator.player, out BarricadeData data, out BarricadeDrop drop);
            if (t == null) return;

            // Страховка: резолвим drop от корня
            if (drop == null || drop.model != t.root)
                drop = BarricadeManager.FindBarricadeByRootTransform(t.root);
            if (drop == null) return;

            var pack = sleepers.Find(x => x.drop == drop);
            if (pack == null) return;

            OpenSleeper(animator.player, pack);
        }

        private void OnGesture(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.Point &&
                gesture != UnturnedPlayerEvents.PlayerGesture.PunchLeft &&
                gesture != UnturnedPlayerEvents.PlayerGesture.PunchRight)
                return;

            Transform t = RaycastHelper.GetBarricadeTransform(player.Player, out BarricadeData data, out BarricadeDrop drop);
            if (t == null) return;

            if (drop == null || drop.model != t.root)
                drop = BarricadeManager.FindBarricadeByRootTransform(t.root);
            if (drop == null) return;

            var pack = sleepers.Find(x => x.instanceID == drop.instanceID);
            if (pack == null) return;

            OpenSleeper(player.Player, pack);
        }


        private void OpenSleeper(Player player, SleeperPack pack) => player.inventory.openStorage(pack.storage);

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform,
                      ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            var drop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            var sp = sleepers.Find(x => x.instanceID == drop.instanceID);
            if (sp == null) return;

            // сломают ли этим хитом
            if (drop.GetServersideData().barricade.health <= pendingTotalDamage)
            {
                foreach (var s in Provider.clients.Where(x => x.player.inventory.storage == sp.storage))
                    s.player.inventory.closeStorage();

                sleepers.RemoveAll(x => x.instanceID == drop.instanceID);
                Plugin.Instance.DatabaseStorage.SaveSleeperAsync(sp.playerid, null);
            }
        }


        public IEnumerator AutoDestroyer()
        {
            while (true)
            {
                yield return new WaitForSeconds(3600f);
                for (int i = sleepers.Count() - 1; i >= 0; i--)
                {
                    SleeperPack pack = sleepers[i];
                    if (pack.exitPoint.AddDays(7) > DateTime.Now) continue;
                    BarricadeDrop drop = pack.drop;
                    foreach (SteamPlayer s in Provider.clients.FindAll(x => x.player.inventory.storage == pack.storage))
                        s.player.inventory.closeStorage();
                    if (drop != null)
                    {
                        byte x;
                        byte y;
                        ushort plant;
                        BarricadeManager.tryGetRegion(drop.model, out x, out y, out plant, out BarricadeRegion _);
                        ((InteractableMannequin)drop.interactable).clearClothes();
                        BarricadeManager.destroyBarricade(drop, x, y, plant);
                    }
                    if (sleepers[i].instanceID == pack.instanceID) sleepers.RemoveAt(i);
                    Plugin.Instance.DatabaseStorage.SaveSleeperAsync(pack.playerid, null);
                }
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
            Console.WriteLine("Sleeper - Connect - Start");
            SleeperPack sp = sleepers.Find(x => x.playerid == player.CSteamID.m_SteamID);
            if (sp == null) return;
            Console.WriteLine("Sleeper - Connect - SP find");
            InventoryHelper.ClearItems(player);
            Console.WriteLine("Sleeper - Connect - Clear player");
            foreach (SteamPlayer s in Provider.clients.FindAll(x => x.player.inventory.storage == sp.storage))
                s.player.inventory.closeStorage();
            Console.WriteLine("Sleeper - Connect - Player clear");
            BarricadeDrop drop = sp.drop;
            Console.WriteLine("Sleeper - Connect - Get DROP");
            UnityEngine.Vector3 pos = sp.position;
            if (drop != null)
            {
                Console.WriteLine("Sleeper - Connect - Drop exists: " + drop.instanceID);
                byte x;
                byte y;
                ushort plant;
                Transform t = drop.model;
                BarricadeManager.tryGetRegion(t, out x, out y, out plant, out BarricadeRegion _);
                Console.WriteLine("Sleeper - Connect - Get plant " + plant + " X " + x + " Y " + y);

                if (drop.interactable is InteractableMannequin mnq)
                {
                    Console.WriteLine("Sleeper - Connect - It's mannequin");
                    sp.inventory.backpack = mnq.backpack;
                    sp.inventory.backpackQuality = mnq.backpackQuality;
                    sp.inventory.backpackState = mnq.backpackState;
                    sp.inventory.shirt = mnq.shirt;
                    sp.inventory.shirtQuality = mnq.shirtQuality;
                    sp.inventory.shirtState = mnq.shirtState;
                    sp.inventory.pants = mnq.pants;
                    sp.inventory.pantsQuality = mnq.pantsQuality;
                    sp.inventory.pantsState = mnq.pantsState;
                    sp.inventory.vest = mnq.vest;
                    sp.inventory.vestQuality = mnq.vestQuality;
                    sp.inventory.vestState = mnq.vestState;
                    sp.inventory.glasses = mnq.glasses;
                    sp.inventory.glassesQuality = mnq.glassesQuality;
                    sp.inventory.glassesState = mnq.glassesState;
                    sp.inventory.mask = mnq.mask;
                    sp.inventory.maskQuality = mnq.maskQuality;
                    sp.inventory.maskState = mnq.maskState;
                    sp.inventory.hat = mnq.hat;
                    sp.inventory.hatQuality = mnq.hatQuality;
                    sp.inventory.hatState = mnq.hatState;
                    mnq.clearClothes();
                }

                Console.WriteLine("Sleeper - Connect - Mannequin cleared");
                pos = drop.GetServersideData().point;
                pos.y += 0.2f;
                BarricadeManager.destroyBarricade(drop, x, y, plant);
                //BarricadeManager.damage(drop.model, float.MaxValue, float.MaxValue, false);
            }
            List<InventoryItem> items = new List<InventoryItem>();
            List<ItemJar> jars = new List<ItemJar>();
            foreach (ItemJar jar in sp.storage.items.items)
            {
                if (sp.inventory.items.Exists(l => l.x_deadpack == jar.x && l.y_deadpack == jar.y && l.id == jar.item.id && l.amount == jar.item.amount && l.quality == jar.item.quality && l.state == jar.item.state))
                {
                    items.Add(sp.inventory.items.Find(l => l.x_deadpack == jar.x && l.y_deadpack == jar.y && l.id == jar.item.id && l.amount == jar.item.amount && l.quality == jar.item.quality && l.state == jar.item.state));
                }
                else
                {
                    jars.Add(jar);
                }
            }
            foreach (ItemJar jar in jars)
            {
                items.Add(new InventoryItem
                {
                    state = jar.item.state,
                    amount = jar.item.amount,
                    id = jar.item.id,
                    quality = jar.item.quality,
                    page = 2,
                    rot = 0,
                    x = byte.MaxValue,
                    y = byte.MaxValue,
                    x_deadpack = byte.MaxValue,
                    y_deadpack = byte.MaxValue
                });
            }
            sp.inventory.items = items;
            player.Player.teleportToLocation(pos, 0);
            Console.WriteLine("Sleeper - Connect - Get Items");
            InventoryHelper.GiveItems(player, sp.inventory);
            Console.WriteLine("Sleeper - Connect - Add items");
            sleepers.RemoveAll(x => x.playerid == player.CSteamID.m_SteamID);
            Console.WriteLine("Sleeper - Connect - Sleeper break");
            sp.storage.items.clear();
            Console.WriteLine("Sleeper - Connect - Clear storage");
            Plugin.Instance.DatabaseStorage.SaveSleeperAsync(player.CSteamID.m_SteamID, null);
            Console.WriteLine("Sleeper - Connect - Clear info");
        }

        private void DisconnectPlayer(UnturnedPlayer player)
        {
            if (player.Player.life.isDead) return;
            ListInventory inventory = InventoryHelper.GetItems(player);
            inventory.items.RemoveAll(x => x.page <= 1);
            Transform sleeper = BarricadeManager.dropNonPlantedBarricade(
                new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, sleeperID)),
                player.Position,
                UnityEngine.Quaternion.identity, // <-- правильно
                player.CSteamID.m_SteamID, 0);

            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(sleeper);
            InteractableStorage storage = new InteractableStorage();
            Items items = new Items(PlayerInventory.STORAGE);
            items.resize((byte)12, (byte)250);
            typeof(InteractableStorage).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue((object)storage, items);
            InteractableMannequin interactable = (InteractableMannequin)drop.interactable;
            interactable.setPose(2);
            foreach (InventoryItem item in inventory.items)
            {
                byte x;
                byte y;
                byte rot;
                if (!storage.items.tryFindSpace(((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_x, ((ItemAsset)Assets.find(EAssetType.ITEM, item.id)).size_y, out x, out y, out rot)) continue;
                item.x_deadpack = x; item.y_deadpack = y;
                storage.items.addItem(x, y, rot, new SDG.Unturned.Item(item.id, item.amount, item.quality, item.state));
                Console.WriteLine($"Sleeper - Disconnect - Item {item.id} X{x} Y{y} AMOUNT{item.amount} QUALITY{item.quality}");
            }
            Plugin.Instance.StartCoroutine(ApplyMannequinClothesNextFrame(drop, inventory));
            SleeperPack pack = new SleeperPack
            {
                storage = storage,
                playerName = player.DisplayName,
                inventory = inventory,
                exitPoint = DateTime.Now,
                instanceID = drop.instanceID,
                mannequin = interactable,
                playerid = player.CSteamID.m_SteamID,
                position = player.Position,
                drop = drop,
            };
            Console.WriteLine($"Sleeper - Disconnect - Inventory count in Storage {pack.inventory.items.Count()}, storage {storage.items.items.Count()}, InstanceID: {storage.GetInstanceID()}, InstanceDrop: {drop.instanceID}");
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
            Plugin.Instance.DatabaseStorage.SaveSleeperAsync(player.CSteamID.m_SteamID, packDB);
        }

        public void KillPlayer(UnturnedPlayer player)
        {
            player.Player.inventory.closeStorage();
            Console.WriteLine("Sleeper - Kill - Close storage");
            InventoryHelper.ClearItems(player);
            Console.WriteLine("Sleeper - Kill - Clear items");
            player.Damage(255, player.Position, EDeathCause.ARENA, ELimb.SKULL, player.CSteamID);
            
            
            //player.Player.life.askDamage(255, player.Position, EDeathCause.ARENA, ELimb.SKULL, new Steamworks.CSteamID(), out EPlayerKill _);
        }

        private void LoadSleepers()
        {
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetSleepersAsync());
        }

        internal void LoadSleepersFinish(List<SleeperPackDB> p)
        {
            foreach (SleeperPackDB pack in p)
            {
                BarricadeDrop drop = RaycastHelper.GetBarricadeByInstanceID(pack.instanceID);
                if (drop == null || !(drop.interactable is InteractableMannequin))
                {
                    Plugin.Instance.DatabaseStorage.SaveSleeperAsync(pack.playerid, null);
                    continue;
                }
                InteractableStorage storage = new InteractableStorage();
                Items items = new Items(PlayerInventory.STORAGE);
                items.resize((byte)10, (byte)250);
                typeof(InteractableStorage).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(storage, items);
                ListInventory inventory = pack.inventory;
                InteractableMannequin interactable = (InteractableMannequin)drop.interactable;
                storage.items.loadSize(10, 250);
                storage.items.resize(10, 250);
                foreach (InventoryItem item in inventory.items)
                {
                    byte x;
                    byte y;
                    byte rot;
                    ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, item.id);
                    if (asset == null)
                    {
                        Console.WriteLine($"Load sleeper - Asset not found");
                        continue;
                    }
                    if (!storage.items.tryFindSpace(asset.size_x, asset.size_y, out x, out y, out rot))
                    {
                        Console.WriteLine($"Load sleeper - Space not fount {asset.size_x}x{asset.size_y}");
                        continue;
                    }
                    item.x_deadpack = x; item.y_deadpack = y;
                    storage.items.addItem(x, y, rot, new SDG.Unturned.Item(item.id, item.amount, item.quality, item.state));
                    Console.WriteLine($"Load sleeper - Item {item.id} X{x} Y{y} AMOUNT{item.amount} QUALITY{item.quality}");
                }
                Plugin.Instance.StartCoroutine(ApplyMannequinClothesNextFrame(drop, inventory));
                SleeperPack newPack = new SleeperPack
                {
                    storage = storage,
                    playerName = pack.playerName,
                    inventory = inventory,
                    exitPoint = pack.exitPoint,
                    instanceID = drop.instanceID,
                    playerid = pack.playerid,
                    position = pack.position,
                    drop = drop,
                    mannequin = interactable
                };
                Console.WriteLine($"Load sleeper - Inventory count in Storage {pack.inventory.items.Count()}, storage {storage.items.items.Count()}, InstanceID: {storage.GetInstanceID()}, InstanceDrop: {drop.instanceID}");
                sleepers.Add(newPack);
                Console.WriteLine("Load sleeper - Add slepeer");
            }
            Console.WriteLine("Load sleeper - Find sleepers: " + sleepers.Count());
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
            Plugin.Instance.DatabaseStorage.SaveSleepersAsync(sleepersDB);
        }

        private IEnumerator ApplyMannequinClothesNextFrame(BarricadeDrop drop, ListInventory inv)
        {
            // Подождём 2 кадра, чтобы регион и интеракт инициализировались полностью.
            yield return null;
            yield return null;
            yield return null;
            yield return null;
            yield return null;


            if (drop == null) yield break;
            var mnq = drop?.interactable as InteractableMannequin;
            if (mnq == null) yield break;

            // Локальные помощники
            byte[] E(byte[] s) => s ?? Array.Empty<byte>();
            void FixEmpty(ref ushort id, ref byte q, ref byte[] st)
            {
                if (id == 0)
                {
                    q = 0;
                    st = Array.Empty<byte>();
                }
                else
                {
                    st = E(st);
                }
            }

            // Распакуем и санируем все слоты
            ushort shirt = inv.shirt; byte shirtQ = inv.shirtQuality; byte[] shirtS = inv.shirtState;
            ushort pants = inv.pants; byte pantsQ = inv.pantsQuality; byte[] pantsS = inv.pantsState;
            ushort hat = inv.hat; byte hatQ = inv.hatQuality; byte[] hatS = inv.hatState;
            ushort backpack = inv.backpack; byte backpackQ = inv.backpackQuality; byte[] backpackS = inv.backpackState;
            ushort vest = inv.vest; byte vestQ = inv.vestQuality; byte[] vestS = inv.vestState;
            ushort mask = inv.mask; byte maskQ = inv.maskQuality; byte[] maskS = inv.maskState;
            ushort glasses = inv.glasses; byte glassesQ = inv.glassesQuality; byte[] glassesS = inv.glassesState;

            FixEmpty(ref shirt, ref shirtQ, ref shirtS);
            FixEmpty(ref pants, ref pantsQ, ref pantsS);
            FixEmpty(ref hat, ref hatQ, ref hatS);
            FixEmpty(ref backpack, ref backpackQ, ref backpackS);
            FixEmpty(ref vest, ref vestQ, ref vestS);
            FixEmpty(ref mask, ref maskQ, ref maskS);
            FixEmpty(ref glasses, ref glassesQ, ref glassesS);

            // Применяем одежду (важно: порядок аргументов такой же, как у тебя)
            try
            {
                mnq.updateClothes(
                    shirt, shirtQ, shirtS,
                    pants, pantsQ, pantsS,
                    hat, hatQ, hatS,
                    backpack, backpackQ, backpackS,
                    vest, vestQ, vestS,
                    mask, maskQ, maskS,
                    glasses, glassesQ, glassesS
                );
                mnq.rebuildState();
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogError($"Sleeper: updateClothes failed: {e}");
                yield break;
            }

            // Теперь можно безопасно сменить позу
            try
            {
                BarricadeManager.ServerSetMannequinPose(mnq, 2);
            }
            catch (System.Exception e)
            {
                UnityEngine.Debug.LogWarning($"Sleeper: ServerSetMannequinPose failed, fallback to setPose: {e}");
                // На всякий случай локально:
                mnq.setPose(2);
            }

            if (BarricadeManager.tryGetRegion(drop.model, out byte x, out byte y, out ushort plant, out BarricadeRegion region))
            {
                byte[] state = drop.GetServersideData().barricade.state;

                var fld = typeof(InteractableMannequin).GetField(
                    "SendUpdate",
                    BindingFlags.NonPublic | BindingFlags.Static);

                var sendUpdate = fld?.GetValue(null); // ClientInstanceMethod<byte[]>
                if (sendUpdate != null)
                {
                    var mi = sendUpdate.GetType().GetMethod(
                        "InvokeAndLoopback",
                        BindingFlags.Instance | BindingFlags.Public,
                        binder: null,
                        types: new[]
                        {
                typeof(NetId),
                typeof(ENetReliability),
                typeof(List<ITransportConnection>), // <--- именно List<>
                typeof(byte[])
                        },
                        modifiers: null);

                    if (mi != null)
                    {
                        List<ITransportConnection> conns = BarricadeManager.GatherRemoteClientConnections(x, y, plant);
                        mi.Invoke(sendUpdate, new object[] { mnq.GetNetId(), ENetReliability.Reliable, conns, state });
                    }
                }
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
        public BarricadeDrop drop;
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
