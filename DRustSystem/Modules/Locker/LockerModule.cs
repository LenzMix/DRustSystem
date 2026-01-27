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
        private readonly HashSet<uint> _dropInProgress = new HashSet<uint>();

        public LockerModule()
        {
            config = XMLBaseStorage.LoadLockers();
            lockerUI = new LockerUI();
            storages = new List<StorageItem>();
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetLockersAsync());
            _dropInProgress = new HashSet<uint>();

            //BarricadeManager.onOpenStorageRequested += OnStorageRequest;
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
            //BarricadeManager.onOpenStorageRequested -= OnStorageRequest;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGesture;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            EffectManager.onEffectButtonClicked -= lockerUI.OnUI;
            Plugin.Instance.DatabaseStorage.SaveLockersAsync(GetStorageTemp(storages));
            //BarricadeManager.onDamageBarricadeRequested -= OnLocker;
            BarricadeManager.onDamageBarricadeRequested -= OnDamage;
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvage;
            //StructureManager.onDamageStructureRequested -= OnDamageDoor;
            lockerUI = null;
            Rocket.Core.Logging.Logger.Log("Lockers Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            Console.WriteLine("Locker OnDamageReal - Barricade find");
            var p = PlayerTool.getPlayer(instigatorSteamID);
            if (!p) return;
            Console.WriteLine("Locker OnDamageReal - Player Find");
            if (p.equipment.itemID == config.codeLockID || p.equipment.itemID == config.keyLockID)
            {
                shouldAllow = false;
                return;
            }
            ushort damage = pendingTotalDamage;
            if (bd.GetServersideData().barricade.health < pendingTotalDamage)
            {
                storages.RemoveAll(x => x.drop == bd);
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockerAsync(bd.instanceID));
                shouldAllow = true;
                return;
            }
        }

        public void CloseUI(Player p)
        {
            EffectManager.askEffectClearByID(config.LockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID));
            StorageItem si = storages.Find(x => x.drop.instanceID == p.GetComponent<LockerComponent>().instanceID);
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
            if (!_dropInProgress.Add(instanceID))
                return; // уже идёт операция

            try
            {
                var si = storages.Find(x => x.drop.instanceID == instanceID);
                if (si == null) return;

                var bd = RaycastHelper.GetBarricadeByInstanceID(instanceID);
                if (bd == null) return;

                // Закрыть всем хранилище СРАЗУ
                foreach (var sp in Provider.clients)
                {
                    var inv = sp.player.inventory;
                    if (inv.isStoring && inv.storage != null && inv.storage.GetInstanceID() == instanceID)
                        inv.closeStorage();
                }

                // Снимок параметров старой баррикады
                var data = bd.GetServersideData();
                ushort health = data.barricade.health;
                byte[] state = (byte[])data.barricade.state?.Clone();
                var point = data.point;
                var rotation = data.rotation;
                ulong owner = data.owner;
                ulong group = data.group;

                // Снимок предметов с ГЛУБОКИМ клонированием
                var snapshot = new List<ItemJar>();
                Console.WriteLine("DropLock - All storing player close storage");
                if (bd.interactable is InteractableStorage)
                {
                    Items items = new Items(PlayerInventory.STORAGE);
                    foreach (ItemJar ij in (bd.interactable as InteractableStorage).items.items)
                        items.addItem(ij.x, ij.y, ij.rot, ij.item);
                    (bd.interactable as InteractableStorage).items.clear();
                }
                // Определяем "базовый" предмет без замка
                ushort? lowItem = null;
                if (si.lockItemType == ELockItemType.storage)
                {
                    var grp = config.storageLockers
                                    .FirstOrDefault(g => g.items.Any(it => it.itemID == si.itemID && it.lockType == si.lockType));
                    lowItem = grp?.items.FirstOrDefault(it => it.lockType == ELockType.none)?.itemID;
                }
                else if (si.lockItemType == ELockItemType.door)
                {
                    var grp = config.doorLockers
                                    .FirstOrDefault(g => g.items.Any(it => it.itemID == si.itemID && it.lockType == si.lockType));
                    lowItem = grp?.items.FirstOrDefault(it => it.lockType == ELockType.none)?.itemID;
                }
                if (lowItem == null) return;

                // Удаляем запись ИЗ storages заранее (чтобы второй вызов не прошёл)
                storages.RemoveAll(x => x.drop == bd);

                // Разрушаем старую баррикаду
                BarricadeManager.tryGetRegion(bd.model.transform, out byte rx, out byte ry, out ushort plant, out BarricadeRegion _);
                BarricadeManager.destroyBarricade(bd, rx, ry, plant);

                // Спавним «чистый» вариант
                Transform newT = BarricadeManager.dropNonPlantedBarricade(
                    new Barricade((ItemBarricadeAsset)Assets.find(EAssetType.ITEM, (ushort)lowItem), health, state),
                    point, rotation, owner, group);

                var bd2 = BarricadeManager.FindBarricadeByRootTransform(newT);

                // Возвращаем предметы в новое хранилище
                if (bd.interactable is InteractableStorage)
                {
                    if (bd2 != null && bd2.interactable is InteractableStorage ints2)
                    {
                        foreach (var j in snapshot)
                            ints2.items.addItem(j.x, j.y, j.rot, j.item);
                    }
                }

                // Выдать снятый замок
                var lockItem = new SDG.Unturned.Item(si.lockType == ELockType.keylock ? config.keyLockID : config.codeLockID, true);
                if (p != null)
                {
                    if (!p.inventory.tryAddItemAuto(lockItem, true, true, true, true))
                        ItemManager.dropItem(lockItem, p.transform.position, true, true, true);
                }
                else
                {
                    ItemManager.dropItem(lockItem, si.pos, true, true, true);
                }

                // Асинхронное сохранение
                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockerAsync(instanceID));
            }
            finally
            {
                _dropInProgress.Remove(instanceID);
            }
        }

        public void OpenCreateCodeUI(CSteamID instigatorSteamID, uint instanceID, ELockItemType lockType)
        {
            StorageItem storageItem = storages.Find(x => x.drop.instanceID == instanceID && x.lockItemType == lockType && x.lockType == ELockType.codelock && x.players.Contains(instigatorSteamID.m_SteamID));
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
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "door_codelock", true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "door_circle", false);
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", "");
        }

        private void OnSalvage(BarricadeDrop barricade, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            shouldAllow = true;
            if (storages.Exists(x => x.drop == barricade)) shouldAllow = false;
            return;
        }

        private void OnGesture(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.Point) return;
            GetStorageMenu(player.Player);
        }

        private void OnLean(PlayerAnimator animator)
        {
            if (animator.lean != -1) return;
            if (animator.player.equipment.itemID > 0 && ((ItemAsset)Assets.find(EAssetType.ITEM, animator.player.equipment.itemID)).type == EItemType.GUN) return;
            //if (animator.player.equipment.itemID > 0 && (Plugin.Instance.buildingModule.config.upgradeTools.Contains(animator.player.equipment.itemID) || Plugin.Instance.buildingModule.config.repairTools.Contains(animator.player.equipment.itemID))) return;
            //if (animator.player.equipment.itemID > 0 && (Plugin.Instance.buildingModule.config.structureItems.Exists(x => x.id == animator.player.equipment.itemID))) return;
            GetStorageMenu(animator.player);
        }

        private void GetStorageMenu(Player player)
        {
            BarricadeData data;
            Console.WriteLine("GetLockerMenu - 1");
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(player, out data, out drop);
            if (t == null) return;
            Console.WriteLine("GetLockerMenu - 2. Drop ID: " + drop.instanceID);
            Console.WriteLine("GetLockerMenu - 3");
            StorageItem item = storages.Find(x => x.drop == drop);
            Console.WriteLine("GetLockerMenu - 4: ");
            if (item == null) return;
            Console.WriteLine("GetLockerMenu - 5");
            if (item.lockType == ELockType.keylock && !item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)) return;
            Console.WriteLine("GetLockerMenu - 6");
            if (item.lockType == ELockType.codelock && item.code == "NN") return;
            Console.WriteLine("GetLockerMenu - 7");
            EffectManager.sendUIEffect(config.LockUIID, config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Меню замка");
            Console.WriteLine("GetLockerMenu - 8");
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            player.GetComponent<LockerComponent>().isUI = true;
            player.GetComponent<LockerComponent>().instanceID = item.drop.instanceID;
            player.GetComponent<LockerComponent>().code = "";
            player.GetComponent<LockerComponent>().isChangeCode = false;
            player.GetComponent<LockerComponent>().isCodeLock = false;
            Console.WriteLine("GetLockerMenu - 9");
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "door_codelock", false);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "door_circle", true);
            if (item.lockItemType == ELockItemType.door)
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_horn_button_rt", true);
            else
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_horn_button_rt", false);
            if (item.lockType == ELockType.codelock)
                if (item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                {
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button_rt", false);
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button_rt", true);
                }
                else
                {
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button_rt", true);
                    EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button_rt", false);
                }
            else
            {
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelock_button_rt", false);
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_codelockunlog_button_rt", false);
            }
            if (item.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_lockdrop_button_rt", true);
            else
                EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_lockdrop_button_rt", false);

        }


        public bool OnStorageRequest(CSteamID instigator, InteractableStorage storage, BarricadeDrop drop)
        {
            if (drop == null)
            {
                //shouldAllow = true;
                return false;
            }
            if (storages.Exists(x => x.drop.interactable == storage && !x.players.Contains(instigator.m_SteamID)))
            {
                //shouldAllow = true;
                return false;
            }
            if (!storages.Exists(x => x.drop == drop))
            {
                //shouldAllow = true;
                return true;
            }
            StorageItem si = storages.Find(x => x.drop == drop);
            if (si.players.Contains(instigator.m_SteamID))
            {
                if (si.lockType == ELockType.codelock)
                    EffectManager.sendEffect(config.GoodCodeEffectID, 5, storage.transform.position);
                if (si.lockType == ELockType.keylock)
                    EffectManager.sendEffect(config.GoodKeyEffectID, 5, storage.transform.position);
                //shouldAllow = true;
                return true;
            }
            //shouldAllow = false;
            if (si.lockType == ELockType.codelock)
                EffectManager.sendEffect(config.WrongCodeEffectID, 5, storage.transform.position);
            if (si.lockType == ELockType.keylock)
                EffectManager.sendEffect(config.WrongKeyEffectID, 5, storage.transform.position);
            return false;
        }

        internal void CheckStorages(List<StorageItemTemp> s)
        {
            storages.Clear();
            foreach (var si in s)
            {
                var drop = RaycastHelper.GetBarricadeByInstanceID(si.tempID);
                if (drop == null) continue;
                if (drop.instanceID != si.tempID || drop.asset.id != si.itemID) continue;
                if (si.players == null) si.players = new List<ulong>();
                StorageItem temp = new StorageItem
                {
                    code = si.code,
                    drop = drop,
                    itemID = si.itemID,
                    lockItemType = si.lockItemType,
                    lockType = si.lockType,
                    players = si.players,
                    pos = si.pos
                };
                storages.Add(temp);
            }
            Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockersAsync(GetStorageTemp(storages)));
        }

        public static List<StorageItemTemp> GetStorageTemp(List<StorageItem> storages)
        {
            List<StorageItemTemp> list = new List<StorageItemTemp>();
            foreach (var si in storages)
                list.Add(new StorageItemTemp
                {
                    code = si.code,
                    itemID = si.itemID,
                    lockItemType = si.lockItemType,
                    lockType = si.lockType,
                    players = si.players,
                    pos = si.pos,
                    tempID = si.drop.instanceID
                });
            return list;
        }

        public static StorageItemTemp GetStorageTemp(StorageItem storages)
        {
            return new StorageItemTemp
            {
                code = storages.code,
                itemID = storages.itemID,
                lockItemType = storages.lockItemType,
                lockType = storages.lockType,
                players = storages.players,
                pos = storages.pos,
                tempID = storages.drop.instanceID
            };
        }

        internal void AddNumber(Player p, int digit)
        {
            var comp = p.GetComponent<LockerComponent>();

            // Найдём объект замка один раз и будем работать с ним
            var si = storages.Find(x => x.drop.instanceID == comp.instanceID);
            if (si == null)
            {
                CloseUI(p);
                Plugin.Instance.hudModule.SendMessage(p, "Объект был уничтожен или замок снят");
                return;
            }

            // Набор пин-кода
            if (comp.code.Length < 4)
            {
                comp.code += digit.ToString();
                EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", comp.code);
                if (comp.code.Length < 4) return; // ждём 4 цифры
            }

            // === УСТАНОВКА КОДА ===
            if (comp.isChangeCode)
            {
                if (si.players.Contains(p.channel.owner.playerID.steamID.m_SteamID))
                {
                    // Обновляем ПРЯМО этот же объект в списке
                    si.code = comp.code;

                    Console.WriteLine($"[Locker] Set code: inst={si.drop.instanceID} new='{si.code}'");

                    EffectManager.sendEffect(config.GoodCodeEffectID, 5, si.pos);
                    // сохраняем именно 'si', а не заново найденный объект
                    Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(GetStorageTemp(si)));
                    Plugin.Instance.hudModule.SendMessage(p, "Пароль был установлен");

                    // Больше не режим смены кода
                    comp.isChangeCode = false;
                }
                else
                {
                    EffectManager.sendEffect(config.WrongCodeEffectID, 5, si.pos);
                    Plugin.Instance.hudModule.SendMessage(p, "Вы не авторизованы!");
                }

                CloseUI(p);
                return;
            }

            // === АВТОРИЗАЦИЯ ПО КОДУ ===
            if (si.code == comp.code && !si.players.Contains(p.channel.owner.playerID.steamID.m_SteamID))
            {
                si.players.Add(p.channel.owner.playerID.steamID.m_SteamID);
                Console.WriteLine($"[Locker] Authorized: inst={si.drop.instanceID} player={p.channel.owner.playerID.steamID.m_SteamID}");
                EffectManager.sendEffect(config.GoodCodeEffectID, 5, si.pos);
                Plugin.Instance.hudModule.SendMessage(p, "Вы авторизовались");

                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLocker(GetStorageTemp(si)));
            }
            else
            {
                EffectManager.sendEffect(config.WrongCodeEffectID, 5, si.pos);
                p.life.askDamage(Convert.ToByte(config.damagePerWrongCode), p.transform.position, EDeathCause.ACID, ELimb.RIGHT_ARM, new CSteamID(), out EPlayerKill _);
                Plugin.Instance.hudModule.SendMessage(p, "Вы ввели неверный пароль");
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
            StorageItem storageItem = storages.Find(x => x.drop.instanceID == p.GetComponent<LockerComponent>().instanceID);
            if (storageItem == null) return;
            p.GetComponent<LockerComponent>().isUI = true;
            p.GetComponent<LockerComponent>().code = "";
            p.GetComponent<LockerComponent>().isCodeLock = true;
            p.GetComponent<LockerComponent>().isChangeCode = false;
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "door_codelock", true);
            EffectManager.sendUIEffectVisibility(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "door_circle", false);
            EffectManager.sendUIEffectText(config.KeyLockUIID, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "codelock_input", "");
        }
    }

    public class StorageItem
    {
        public ushort itemID;
        public BarricadeDrop drop;
        public UnityEngine.Vector3 pos;
        public ELockType lockType;
        public ELockItemType lockItemType;
        public string code;
        public List<ulong> players;
    }

    public class StorageItemTemp
    {
        public ushort itemID;
        public uint tempID;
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
