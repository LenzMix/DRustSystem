using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.Locker;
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
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Modules.Recycle
{
    public class RecycleModule
    {
        public RecycleConfig config = null;
        public Coroutine IsPlayerStore = null;
        public RecycleUIEffect uiEffect = null;
        public List<OvenUse> ovens = new List<OvenUse>();
        public List<RecycleUse> recycles = new List<RecycleUse>();

        public RecycleModule()
        {
            uiEffect = new RecycleUIEffect();
            config = XMLBaseStorage.LoadRecycles();
            BarricadeManager.onDamageBarricadeRequested += OnDamage;
            BarricadeDrop.OnSalvageRequested_Global += OnSalvage;
            EffectManager.onEffectButtonClicked += uiEffect.OnUI;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved += OnRemoveItem;
            UnturnedPlayerEvents.OnPlayerInventoryAdded += OnStorageChanged;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved += OnStorageChanged;
            //BarricadeManager.onOpenStorageRequested += OnStorage;

            //LoadAllInteractable();
            Rocket.Core.Logging.Logger.Log("Recycle Subsystem loaded", ConsoleColor.Blue);
            
        }

        public void OnDestroy()
        {
            XMLBaseStorage.SaveRecycles(config);
            BarricadeManager.onDamageBarricadeRequested -= OnDamage;
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvage;
            EffectManager.onEffectButtonClicked -= uiEffect.OnUI;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved -= OnRemoveItem;
            UnturnedPlayerEvents.OnPlayerInventoryAdded -= OnStorageChanged;
            UnturnedPlayerEvents.OnPlayerInventoryRemoved -= OnStorageChanged;
            foreach (OvenUse use in ovens)
            {
                use.StopOven();
            }
            foreach (RecycleUse use in recycles)
            {
                use.StopRecycle();
            }
            uiEffect = null;
            config = null;
            Rocket.Core.Logging.Logger.Log("Recycle Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnStorageChanged(UnturnedPlayer player, InventoryGroup group, byte index, ItemJar jar)
        {
            var inv = player.Player.inventory;
            if (!inv.isStoring || inv.storage == null) return;

            var oven = ovens.FirstOrDefault(o => o.storage == inv.storage);
            if (oven != null)
            {
                // просто пересчитываем общий запас топлива в ящике.
                // UI обновит сама корутина раз в секунду.
                oven.secondsReminedGasFull = oven.GetGasSeconds();
                UpdateOvenUI(player.Player, oven, Provider.findTransportConnection(player.CSteamID));
            }
        }

        private void OnStorage(CSteamID instigator, InteractableStorage storage, ref bool shouldAllow)
        {
            var p = PlayerTool.getPlayer(instigator);
            if (!p) { shouldAllow = true; return; } // игрок мог уже дисконнектнуться

            // Находим drop напрямую по transform коробки (без рейкаста)
            var drop = BarricadeManager.FindBarricadeByRootTransform(storage.transform);
            if (drop == null) { shouldAllow = true; return; }

            OpenStoreUI(p, storage, drop);

            // Разрешаем дефолтное открытие, вы поверх рисуете свой UI
            shouldAllow = true;
        }

        private void OnRemoveItem(UnturnedPlayer player, InventoryGroup inventoryGroup, byte inventoryIndex, ItemJar P)
        {
            /*if (!player.Inventory.isStoring) return;
            if (inventoryGroup != InventoryGroup.Storage) return;
            if (player.Inventory.storage)
            if (ovens.Exists(x => x.storage == player.Inventory.storage))
                ovens.Find(x => x.storage == player.Inventory.storage).StopOven();
            if (recycles.Exists(x => x.storage == player.Inventory.storage))
                recycles.Find(x => x.storage == player.Inventory.storage).StopRecycle();*/
        }

        private void OnSalvage(BarricadeDrop bd, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            bool isOven = ovens.Exists(x => x.instanceID == bd.instanceID);
            bool isRecycle = recycles.Exists(x => x.instanceID == bd.instanceID);
            if (!isOven && !isRecycle) return;

            // закрываем инвентари и сразу чистим UI у всех зрителей
            foreach (var sp in Provider.clients)
            {
                var inv = sp.player.inventory;
                if (inv.isStoring && inv.storage != null && inv.storage == (InteractableStorage)bd.interactable)
                {
                    inv.closeStorage();
                    var conn = Provider.findTransportConnection(sp.playerID.steamID);
                    EffectManager.askEffectClearByID(config.UIID, conn);
                }
            }

            if (isOven)
            {
                var ou = ovens.Find(x => x.instanceID == bd.instanceID);
                ou.StopOven();                       // корректно останавливаем
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
            if (isRecycle)
            {
                var ru = recycles.Find(x => x.instanceID == bd.instanceID);
                ru.StopRecycle();
                recycles.RemoveAll(x => x.instanceID == bd.instanceID);
            }
        }

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform,
            ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (!config.RecycleID.Contains(bd.asset.id)) return;

            ushort damage = pendingTotalDamage;
            if (damage < bd.GetServersideData().barricade.health) return;

            foreach (var sp in Provider.clients)
            {
                var inv = sp.player.inventory;
                if (inv.isStoring && inv.storage != null && inv.storage == (InteractableStorage)bd.interactable)
                {
                    inv.closeStorage();
                    var conn = Provider.findTransportConnection(sp.playerID.steamID);
                    EffectManager.askEffectClearByID(config.UIID, conn);
                }
            }

            if (ovens.Exists(x => x.instanceID == bd.instanceID))
            {
                var ou = ovens.Find(x => x.instanceID == bd.instanceID);
                ou.StopOven();
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
            if (recycles.Exists(x => x.instanceID == bd.instanceID))
            {
                shouldAllow = false;
            }
        }

        public void OpenStoreUI(Player player, InteractableStorage storage, BarricadeDrop drop)
        {
            var data = drop.GetServersideData();

            // пометка компонента (и убедитесь, что RecycleComponent точно висит на Player)
            var comp = player.GetComponent<RecycleComponent>();
            if (comp != null)
            {
                comp.isStoring = true;
                comp.currentID = drop.asset.id;
            }

            // Печь
            if (config.OvenID.Contains(drop.asset.id) || config.NFZID.Contains(drop.asset.id))
            {
                bool isNFZ = config.NFZID.Contains(drop.asset.id);

                var ou = ovens.Find(x => x.instanceID == drop.instanceID);
                if (ou == null)
                {
                    ou = new OvenUse
                    {
                        drop = drop,
                        storage = storage,
                        instanceID = drop.instanceID,
                        secondsReminedGas = 0f,
                        secondsReminedGasFull = 0f,
                        secondsItemRemined = 0f,
                        position = data.point,
                        isNFZ = isNFZ
                    };
                    ou.secondsReminedGasFull = ou.GetGasSeconds();   // <-- ВАЖНО
                    ovens.Add(ou);
                }
                OnOvenUIOpen(player, drop.instanceID);
                return;
            }

            // Переработчик
            if (config.RecycleID.Contains(drop.asset.id))
            {
                var ru = recycles.FirstOrDefault(x => x.instanceID == drop.instanceID);
                if (ru == null)
                {
                    ru = new RecycleUse
                    {
                        drop = drop,
                        storage = storage,
                        instanceID = drop.instanceID,
                        isActive = false,
                        secondsItemRemined = 0f,
                        position = data.point
                    };
                    recycles.Add(ru);
                }
                OnRecycleUIOpen(player, drop.instanceID);
                return;
            }

            // Ремонт
            if (config.RepairID.Contains(drop.asset.id))
            {
                OnRepairUIOpen(player, drop.instanceID);
                return;
            }
        }
        private void ClearUIForStorage(InteractableStorage storage)
        {
            foreach (var sp in Provider.clients)
            {
                var inv = sp.player.inventory;
                if (inv.isStoring && inv.storage == storage)
                {
                    var conn = Provider.findTransportConnection(sp.playerID.steamID);
                    EffectManager.askEffectClearByID(config.UIID, conn);
                }
            }
        }

        public void OnRepairUIOpen(Player player, uint instanceID)
        {
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            EffectManager.sendUIEffect(config.UIID, config.UIKey, conn, true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_name", "Ремонтный верстак");
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_info", "");
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", false);
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_deactivate_text", "Недоступно");
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_activate_text", "Отремонтировать");
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", false);
            GetRepairCost(player);
        }

        public void GetRepairCost(Player player)
        {
            byte x = 255;
            byte y = 255;
            ushort itemid = 0;
            RepairItem repair = null;
            foreach (ItemJar item in player.inventory.storage.items.items)
            {
                if (!config.repairItems.Exists(x1 => x1.id == item.item.id)) continue;
                repair = config.repairItems.Find(x1 => x1.id == item.item.id);
                x = item.x; y = item.y;
                break;
            }
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            if (repair == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_info", "Выберите предмет для ремонта");
            }
            float multipe = 1f;
            if (repair.isQualityUse)
                multipe = (100f - Convert.ToSingle(player.inventory.storage.items.getItem(player.inventory.storage.items.getIndex(x, y)))) / 100f;
            string t = "Требуется:";
            bool isAllow = true;
            foreach (ItemInfo ic in repair.getItems)
            {
                int count = 0;
                int currentCount = 0;
                count = Convert.ToInt32(ic.amountInt * multipe);
                foreach (ItemJar item in player.inventory.storage.items.items)
                {
                    if (ic.id != item.item.id) continue;
                    if (ic.isAmountable) currentCount += item.item.amount;
                    else currentCount += 1;
                }
                if (currentCount < count)
                {
                    t += "\n<Color=#FF0000>" + ((ItemAsset)Assets.find(EAssetType.ITEM, ic.id)).itemName + " x" + count.ToString() + "</Color>";
                    isAllow = false;
                }
                else
                    t += "\n" + ((ItemAsset)Assets.find(EAssetType.ITEM, ic.id)).itemName + " x" + count.ToString();
            }
            if (isAllow)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", true);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", false);
            }

            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_info", "");
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", true);
            EffectManager.sendUIEffectImageURL(config.UIKey, conn, true, "storage_deactivate_image", IconHelper.GetIcon(repair.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            EffectManager.sendUIEffectImageURL(config.UIKey, conn, true, "storage_activate_image", IconHelper.GetIcon(repair.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
        }

        public void OnRecycleUIOpen(Player player, uint instanceID)
        {
            var ou = recycles.Find(x => x.instanceID == instanceID);
            if (ou == null) return;

            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            EffectManager.sendUIEffect(config.UIID, config.UIKey, conn, true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_name", "Переработчик");
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_info", "");

            if (ou.isActive)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", false);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", true);
            }

            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", true);
        }


        public void OnOvenUIOpen(Player player, uint instanceID)
        {
            var ou = ovens.Find(x => x.instanceID == instanceID);
            if (ou == null) return;

            // пересчитать «сколько гореть» по текущему содержимому
            ou.secondsReminedGasFull = ou.GetGasSeconds();   // <-- ДОБАВИТЬ

            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            EffectManager.sendUIEffect(config.UIID, config.UIKey, conn, true);

            UpdateOvenUI(player, ou, conn);
        }

        public void UpdateOvenUI(Player player, OvenUse ou, ITransportConnection conn)
        {
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "storage_name", ou.isNFZ ? "НФЗ" : "Печь");
            EffectManager.sendUIEffectText(
                config.UIKey, conn, true, "storage_info",
                "Печь будет гореть: " + GetTime(ou.secondsReminedGas + ou.secondsReminedGasFull)
            );
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", ou.isActive);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", !ou.isActive);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", true);
        }

        public void StartRepair(Player player)
        {
            byte x = 255;
            byte y = 255;
            byte rot = 0;
            ushort itemid = 0;
            RepairItem repair = null;
            foreach (ItemJar item in player.inventory.storage.items.items)
            {
                if (!config.repairItems.Exists(x1 => x1.id == item.item.id)) continue;
                repair = config.repairItems.Find(x1 => x1.id == item.item.id);
                x = item.x; y = item.y; rot = item.rot;
                break;
            }
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            if (repair == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_deactivate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, conn, true, "storage_activate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, conn, true, "recycle_timer", "Выберите предмет для ремонта");
            }
            byte amount1 = player.inventory.storage.items.getItem(player.inventory.storage.items.getIndex(x, y)).item.amount;
            byte[] state1 = player.inventory.storage.items.getItem(player.inventory.storage.items.getIndex(x, y)).item.state;
            float multipe = 1f;
            if (repair.isQualityUse)
                multipe = (100f - Convert.ToSingle(player.inventory.storage.items.getItem(player.inventory.storage.items.getIndex(x, y)))) / 100f;
            string t = "Требуется:";
            bool isAllow = true;
            foreach (ItemInfo ic in repair.getItems)
            {
                int count = 0;
                int currentCount = 0;
                count = Convert.ToInt32(ic.amountInt * multipe);
                foreach (ItemJar item in player.inventory.storage.items.items)
                {
                    if (ic.id != item.item.id) continue;
                    if (ic.isAmountable) currentCount += item.item.amount;
                    else currentCount += 1;
                }
                if (currentCount < count)
                    isAllow = false;
            }
            if (isAllow)
            {
                foreach (ItemInfo ic in repair.getItems)
                {
                    int count = 0;
                    count = Convert.ToInt32(ic.amountInt * multipe);
                    for (int i = player.inventory.storage.items.items.Count() - 1; i >= 0; i--)
                    {
                        ItemJar item = player.inventory.storage.items.items[i];
                        if (ic.id != item.item.id) continue;
                        if (ic.isAmountable) {
                            if (item.item.amount <= count)
                            {
                                count -= Convert.ToInt32(item.item.amount);
                                player.inventory.storage.items.removeItem(player.inventory.storage.items.getIndex(item.x, item.y));
                            }
                            else
                            {
                                player.inventory.storage.items.items[i].item.amount = Convert.ToByte(Convert.ToInt32(player.inventory.storage.items.items[i].item.amount) - count);
                                count = 0;
                            }
                        }
                        else 
                        {
                            count -= 1;
                            player.inventory.storage.items.removeItem(player.inventory.storage.items.getIndex(item.x, item.y));
                        }
                    }
                    if (count <= 0) break;
                }
                player.inventory.storage.items.removeItem(player.inventory.storage.items.getIndex(x, y));
                if (!player.inventory.storage.items.tryAddItem(new Item(repair.id, amount1, 100, state1), true))
                    ItemManager.dropItem(new Item(repair.id, amount1, 100, state1), player.transform.position, false, true, true);
                EffectManager.sendEffect(config.repairEffect, 5, player.transform.position);
            }
            GetRepairCost(player);
            
        }

        public string GetTime(float craftSeconds)
        {
            return ((int)craftSeconds / 3600).ToString("00") + ":" + (((int)craftSeconds % 3600) / 60).ToString("00") + ":" + ((int)craftSeconds % 60).ToString("00");
        }

        internal void OnOFFButton(Player player)
        {
            if (ovens.Exists(x => x.storage == player.inventory.storage))
                ovens.Find(x => x.storage == player.inventory.storage).StopOven();

            if (recycles.Exists(x => x.storage == player.inventory.storage))
                recycles.Find(x => x.storage == player.inventory.storage).StopRecycle();
        }

        internal void OnONButton(Player player)
        {
            if (ovens.Exists(x => x.storage== player.inventory.storage))
                ovens.Find(x => x.storage == player.inventory.storage).StartOven();
            if (recycles.Exists(x => x.storage == player.inventory.storage))
                recycles.Find(x => x.storage == player.inventory.storage).StartRecycle();
            if (config.RepairID.Contains(player.GetComponent<RecycleComponent>().currentID)) 
                StartRepair(player);
        }

        internal void CloseStoreUI(Player player)
        {
            var component = player.GetComponent<RecycleComponent>();
            component.currentID = 0;
            component.isStoring = false;

            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            EffectManager.askEffectClearByID(config.UIID, conn);
        }
    }


    public class OvenUse
    {
        public BarricadeDrop drop = null;
        public InteractableStorage storage = null;
        public UnityEngine.Vector3 position = new UnityEngine.Vector3();
        public uint instanceID = uint.MaxValue;
        public bool isActive = false;
        public float secondsReminedGas = 0f;
        public float secondsReminedGasFull = 0f;
        public float secondsItemRemined = 0f;
        public Coroutine GasCounter = null;
        public Coroutine ItemRemaker = null;
        public bool isNFZ = false;

        private bool cancelRequested = false; // <<< добавили

        public void StartOven()
        {
            if (isActive) return;
            cancelRequested = false;
            isActive = true;
            GasCounter = Plugin.Instance.StartCoroutine(GasRutine());
            ItemRemaker = Plugin.Instance.StartCoroutine(OvenRutine());
        }

        public void StopOven()
        {
            // мягкая остановка корутин — без StopCoroutine(null)
            if (!isActive && GasCounter == null && ItemRemaker == null) return;

            cancelRequested = true;
            isActive = false;

            foreach (var sp in Provider.clients)
                if (sp.player.inventory.storage == storage)
                    Plugin.Instance.recycleModule.UpdateOvenUI(sp.player, this, Provider.findTransportConnection(sp.playerID.steamID));
        }



        // ─────────────────────────────────────────────────────────────
        // OvenUse.OvenRutine — переплавка идёт только при горящем топливе
        // ─────────────────────────────────────────────────────────────
        private IEnumerator OvenRutine()
        {
            InteractableStorage storage = this.storage;

            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.inventory.storage == storage)
                    Plugin.Instance.recycleModule.UpdateOvenUI(sp.player, this, Provider.findTransportConnection(sp.playerID.steamID));

            while (true)
            {
                if (cancelRequested) break;

                // нет огня — ждём
                if (secondsReminedGas <= 0f)
                {
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                // вход
                byte x = 0, y = 0;
                OvenItem recipe = null; ItemJar inputJar = null;
                foreach (ItemJar it in storage.items.items)
                {
                    recipe = isNFZ
                        ? Plugin.Instance.recycleModule.config.nfzItems.Find(r => r.id == it.item.id)
                        : Plugin.Instance.recycleModule.config.ovenItems.Find(r => r.id == it.item.id);
                    if (recipe == null) continue;
                    x = it.x; y = it.y; inputJar = it; break;
                }

                if (recipe == null) { yield return new WaitForSeconds(1f); continue; }

                // время готовки: per-item или общий recycleTime
                float cookTime = recipe.timePerReady > 0 ? recipe.timePerReady : Plugin.Instance.recycleModule.config.recycleTime;
                yield return new WaitForSeconds(cookTime);
                if (cancelRequested) break;

                // есть ли куда положить результат?
                bool hasFreeCell = storage.items.tryFindSpace(1, 1, out _, out _, out _);
                bool canStackAnyOutput = recipe.getItems.Any(ii =>
                {
                    var j = storage.items.items.FirstOrDefault(q => q.item.id == ii.id);
                    if (j == null) return false;
                    byte max = j.GetAsset().MaxAmountAsByte;
                    return !ii.isAmountable || j.item.amount < max;
                });
                if (!hasFreeCell && !canStackAnyOutput) { yield return new WaitForSeconds(1f); continue; }

                // множитель (качество)
                float mult = 1f;
                if (recipe.isQualityCheck)
                {
                    var it = storage.items.getItem(storage.items.getIndex(x, y));
                    // у Item есть поле quality (0..100)
                    byte q = it.item.quality;
                    mult = Mathf.Clamp01(q / 100f);
                }

                // списываем РОВНО 1 ед. сырья
                byte idx = storage.items.getIndex(x, y);
                if (recipe.isAmountable)
                {
                    var jar = storage.items.getItem(idx);
                    if (jar.item.amount > 1)
                    {
                        jar.item.amount -= 1;
                        storage.items.updateAmount(idx, jar.item.amount); // ВАЖНО!
                    }
                    else storage.items.removeItem(idx);
                }
                else storage.items.removeItem(idx);

                // выдаём результат со стакингом (и updateAmount для стаков)
                foreach (ItemInfo i in recipe.getItems)
                {
                    if (UnityEngine.Random.Range(0, 100) > i.chance) continue;

                    if (i.isAmountable)
                    {
                        int count = Mathf.Max(0, Mathf.FloorToInt(i.amountInt * mult));
                        foreach (ItemJar j in storage.items.items)
                        {
                            if (j.item.id != i.id) continue;
                            int free = j.GetAsset().MaxAmountAsByte - j.item.amount;
                            if (free <= 0) continue;

                            int add = Math.Min(free, count);
                            j.item.amount += (byte)add;
                            storage.items.updateAmount(storage.items.getIndex(j.x, j.y), j.item.amount); // ВАЖНО!
                            count -= add;
                            if (count == 0) break;
                        }
                        if (count > 0) storage.items.tryAddItem(new Item(i.id, (byte)count, i.quality, i.state), true);
                    }
                    else
                    {
                        storage.items.tryAddItem(new Item(i.id, (byte)i.amountInt, i.quality, i.state), true);
                    }
                }
            }

            ItemRemaker = null;
        }



        // ───────────────────────────────────────────────────────────────────────────────
        // OvenUse.GasRutine
        // ───────────────────────────────────────────────────────────────────────────────
        // ─────────────────────────────────────────────────────────────
        // OvenUse.GasRutine — эффект только при горении; мягкое завершение
        // ─────────────────────────────────────────────────────────────
        private IEnumerator GasRutine()
        {
            InteractableStorage storage = this.storage;

            while (true)
            {
                if (cancelRequested) break;

                if (secondsReminedGas > 0f)
                {
                    if (isNFZ) EffectManager.sendEffect(Plugin.Instance.recycleModule.config.nfzEffect, 5, position);
                    else EffectManager.sendEffect(Plugin.Instance.recycleModule.config.ovenEffect, 5, position);

                    yield return new WaitForSeconds(1f);
                    secondsReminedGas -= 1f;

                    foreach (var sp in Provider.clients)
                        if (sp.player.inventory.isStoring && sp.player.inventory.storage == storage)
                            EffectManager.sendUIEffectText(
                                Plugin.Instance.recycleModule.config.UIKey,
                                Provider.findTransportConnection(sp.playerID.steamID),
                                true,
                                "storage_info",
                                "Печь будет гореть: " + Plugin.Instance.recycleModule.GetTime(secondsReminedGas + secondsReminedGasFull));

                    continue;
                }

                // берём новое топливо (ровно 1 ед.)
                byte x = 0, y = 0; OvenGas gas = null; ItemJar jar = null;
                foreach (ItemJar it in storage.items.items)
                {
                    gas = isNFZ
                        ? Plugin.Instance.recycleModule.config.nfzGases.Find(g => g.id == it.item.id)
                        : Plugin.Instance.recycleModule.config.ovenGases.Find(g => g.id == it.item.id);
                    if (gas == null) continue;
                    x = it.x; y = it.y; jar = it; break;
                }

                if (gas == null || jar == null) break;

                // сжигаем ровно 1
                if (!gas.isAmountable || jar.item.amount <= 1)
                    storage.items.removeItem(storage.items.getIndex(x, y));
                else
                {
                    jar.item.amount--;
                    storage.items.updateAmount(storage.items.getIndex(x, y), jar.item.amount); // ВАЖНО!
                }

                // ВЫДАЁМ дроп от топлива (gas.getItems)
                if (gas.getItems != null && gas.getItems.Count > 0)
                {
                    foreach (var gi in gas.getItems)
                    {
                        if (UnityEngine.Random.Range(0, 100) > gi.chance) continue;

                        if (gi.isAmountable)
                        {
                            int count = gi.amountInt;
                            foreach (var j in storage.items.items)
                            {
                                if (j.item.id != gi.id) continue;
                                int free = j.GetAsset().MaxAmountAsByte - j.item.amount;
                                if (free <= 0) continue;

                                int add = Math.Min(free, count);
                                j.item.amount += (byte)add;
                                storage.items.updateAmount(storage.items.getIndex(j.x, j.y), j.item.amount); // ВАЖНО!
                                count -= add;
                                if (count == 0) break;
                            }
                            if (count > 0)
                                storage.items.tryAddItem(new Item(gi.id, (byte)count, gi.quality, gi.state), true);
                        }
                        else
                        {
                            storage.items.tryAddItem(new Item(gi.id, (byte)gi.amountInt, gi.quality, gi.state), true);
                        }
                    }
                }

                secondsReminedGas = gas.timePerItem;          // длительность текущей единицы топлива
                secondsReminedGasFull = GetGasSeconds();      // запас в контейнере (без текущей)
            }

            GasCounter = null;
            isActive = false;

            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.inventory.storage == storage)
                    Plugin.Instance.recycleModule.UpdateOvenUI(sp.player, this, Provider.findTransportConnection(sp.playerID.steamID));
        }



        internal float GetGasSeconds()
        {
            float seconds = 0;
            List<OvenGas> ovenGases = null;
            if (isNFZ) ovenGases = Plugin.Instance.recycleModule.config.nfzGases;
            else ovenGases = Plugin.Instance.recycleModule.config.ovenGases;

            foreach (ItemJar jar in storage.items.items)
            {
                OvenGas gas = ovenGases.Find(x => x.id == jar.item.id);
                if (gas == null) continue;
                if (gas.isAmountable) seconds += gas.timePerItem * jar.item.amount;
                else seconds += gas.timePerItem;
            }
            return seconds;
        }
    }


    public class RecycleUse
    {
        public BarricadeDrop drop = null;
        public InteractableStorage storage;
        public uint instanceID = uint.MaxValue;
        public bool isActive = false;
        public float secondsItemRemined = 0f;
        public UnityEngine.Vector3 position;
        public Coroutine ItemRemaker = null;

        public void StartRecycle()
        {
            if (isActive) return;
            ItemRemaker = Plugin.Instance.StartCoroutine(RecycleRutine());
            isActive = true;
        }

        public void StopRecycle()
        {
            if (!isActive) return;
            Plugin.Instance.StopCoroutine(ItemRemaker);
            ItemRemaker = null;
            isActive = false;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage != storage) continue;
                Plugin.Instance.recycleModule.OnRecycleUIOpen(sp.player, instanceID);
            }
        }

        private IEnumerator RecycleRutine()
        {
            bool isFull = false;
            bool isAllow = true;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage != storage) continue;
                Plugin.Instance.recycleModule.OnRecycleUIOpen(sp.player, instanceID);
            }
            while (true)
            {
                if (!isAllow || isFull)
                {
                    StopRecycle();
                    yield break;
                }
                EffectManager.sendEffect(Plugin.Instance.recycleModule.config.recycleEffect, 5, position);
                yield return new WaitForSeconds(Plugin.Instance.recycleModule.config.recycleTime);
                byte x = 0;
                byte y = 0;
                RecycleItem recycle = null;
                ItemJar jar = null;
                foreach (ItemJar item in storage.items.items)
                {
                    if (!Plugin.Instance.recycleModule.config.recycleItems.Exists(x1 => x1.id == item.item.id)) continue;
                    recycle = Plugin.Instance.recycleModule.config.recycleItems.Find(x1 => x1.id == item.item.id);
                    x = item.x; y = item.y; jar = item;
                    break;
                }
                if (recycle == null)
                {
                    StopRecycle();
                    yield break;
                }
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, jar.item.id);
                if (!storage.items.tryFindSpace(asset.size_x, asset.size_y, out byte _, out byte _, out byte _))
                {
                    isAllow = true;
                    foreach (ItemInfo ii in recycle.getItems)
                    {
                        if (!storage.items.items.Exists(l => l.item.amount >= l.GetAsset().MaxAmountAsByte && l.item.id == ii.id))
                            isAllow = false;
                        if (!isAllow) break;
                    }
                    if (!isAllow)
                    {
                        StopRecycle();
                        yield break;
                    }
                    yield break;
                }
                float multipe = 1f;
                if (recycle.isQualityCheck)
                {
                    var it = storage.items.getItem(storage.items.getIndex(x, y));
                    byte q = it.item.quality;
                    multipe = Mathf.Clamp01(q / 100f);
                }

                if (recycle.isAmountable) // было isAmountCheck
                {
                    if (storage.items.getItem(storage.items.getIndex(x, y)).item.amount > 1)
                        storage.items.getItem(storage.items.getIndex(x, y)).item.amount -= 1;
                    else
                        storage.items.removeItem(storage.items.getIndex(x, y));
                }
                else
                {
                    storage.items.removeItem(storage.items.getIndex(x, y));
                }

                foreach (ItemInfo i in recycle.getItems)
                {
                    int rand = new System.Random().Next(0, 100);
                    if (rand > i.chance) continue;

                    if (i.isAmountable)
                    {
                        int count = Convert.ToInt32(i.amountInt * multipe);
                        foreach (ItemJar it in storage.items.items)
                        {
                            if (it.item.id != i.id) continue;
                            int free = it.GetAsset().MaxAmountAsByte - it.item.amount;

                            if (free >= count)
                            {
                                it.item.amount += (byte)count; // было += countavailable
                                count = 0;
                            }
                            else
                            {
                                it.item.amount = it.GetAsset().MaxAmountAsByte;
                                count -= free;
                            }
                            if (count == 0) break;
                        }
                        if (count > 0) storage.items.tryAddItem(new Item(i.id, (byte)count, i.quality, i.state), true);
                    }
                    else
                    {
                        storage.items.tryAddItem(new Item(i.id, (byte)i.amountInt, i.quality, i.state), true);
                    }
                }
            }
        }
    }
}
