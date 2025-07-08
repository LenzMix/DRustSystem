using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.Locker;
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

        private void OnRemoveItem(UnturnedPlayer player, InventoryGroup inventoryGroup, byte inventoryIndex, ItemJar P)
        {
            /*if (!player.Inventory.isStoring) return;
            if (inventoryGroup != InventoryGroup.Storage) return;
            if (player.Inventory.storage)
            if (ovens.Exists(x => x.storage.GetInstanceID() == player.Inventory.storage.GetInstanceID()))
                ovens.Find(x => x.storage.GetInstanceID() == player.Inventory.storage.GetInstanceID()).StopOven();
            if (recycles.Exists(x => x.storage.GetInstanceID() == player.Inventory.storage.GetInstanceID()))
                recycles.Find(x => x.storage.GetInstanceID() == player.Inventory.storage.GetInstanceID()).StopRecycle();*/
        }

        private void OnSalvage(BarricadeDrop bd, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.storage.GetInstanceID() == ((InteractableStorage)bd.interactable).GetInstanceID()))
            {
                sp.player.inventory.closeStorage();
            }
            if (ovens.Exists(x => x.instanceID == bd.instanceID))
            {
                OvenUse ou = ovens.Find(x => x.instanceID == bd.instanceID);
                Plugin.Instance.StopCoroutine(ou.GasCounter);
                Plugin.Instance.StopCoroutine(ou.ItemRemaker);
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
            if (recycles.Exists(x => x.instanceID == bd.instanceID))
            {
                RecycleUse ou = recycles.Find(x => x.instanceID == bd.instanceID);
                Plugin.Instance.StopCoroutine(ou.ItemRemaker);
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
        }

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop bd = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (config.RecycleID.Contains(bd.asset.id))
            {
                shouldAllow = false;
                return;
            }
            ushort damage = pendingTotalDamage;
            if (damage < bd.GetServersideData().barricade.health)
            {
                return;
            }
            foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.storage.GetInstanceID() == ((InteractableStorage)bd.interactable).GetInstanceID()))
            {
                sp.player.inventory.closeStorage();
            }
            if (ovens.Exists(x => x.instanceID == bd.instanceID))
            {
                OvenUse ou = ovens.Find(x => x.instanceID == bd.instanceID);
                Plugin.Instance.StopCoroutine(ou.GasCounter);
                Plugin.Instance.StopCoroutine(ou.ItemRemaker);
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
            if (recycles.Exists(x => x.instanceID == bd.instanceID))
            {
                RecycleUse ou = recycles.Find(x => x.instanceID == bd.instanceID);
                Plugin.Instance.StopCoroutine(ou.ItemRemaker);
                ovens.RemoveAll(x => x.instanceID == bd.instanceID);
            }
        }

        public void OpenStoreUI(Player player)
        {
            BarricadeData data;
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(player, out data, out drop);
            InteractableStorage intst = player.inventory.storage;
            if (t == null) return;
            if (intst.GetInstanceID() != drop.interactable.GetInstanceID()) { 
                player.GetComponent<RecycleComponent>().isStoring = true;
                return;
            }
            if (config.OvenID.Contains(drop.asset.id))
            {
                if (!ovens.Exists(x => x.instanceID == drop.instanceID))
                {
                    OvenUse ou = new OvenUse
                    {
                        drop = drop,
                        storage = intst,
                        instanceID = drop.instanceID,
                        secondsReminedGas = 0f,
                        secondsReminedGasFull = 0f,
                        secondsItemRemined = 0f,
                        GasCounter = null,
                        isActive = false,
                        ItemRemaker = null,
                        position = data.point,
                        isNFZ = false,
                    };
                    ou.GetGasSeconds();
                    ovens.Add(ou);
                }
                OnOvenUIOpen(player, drop.instanceID);
            }
            if (config.NFZID.Contains(drop.asset.id))
            {
                if (!ovens.Exists(x => x.instanceID == drop.instanceID))
                {
                    OvenUse ou = new OvenUse
                    {
                        drop = drop,
                        storage = intst,
                        instanceID = drop.instanceID,
                        secondsReminedGas = 0f,
                        secondsReminedGasFull = 0f,
                        secondsItemRemined = 0f,
                        GasCounter = null,
                        isActive = false,
                        ItemRemaker = null,
                        position = data.point,
                        isNFZ = true,
                    };
                    ou.GetGasSeconds();
                    ovens.Add(ou);
                }
                OnOvenUIOpen(player, drop.instanceID);
            }
            if (config.RecycleID.Contains(drop.asset.id))
            {
                if (!recycles.Exists(x => x.instanceID == drop.instanceID))
                {
                    RecycleUse ru = new RecycleUse
                    {
                        drop = drop,
                        storage = intst,
                        instanceID = drop.instanceID,
                        isActive = false,
                        ItemRemaker = null,
                        secondsItemRemined = 0f,
                        position = data.point
                    };
                    recycles.Add(ru);
                }
                OnRecycleUIOpen(player, drop.instanceID);
            }
            if (config.RepairID.Contains(drop.asset.id))
            {
                OnRepairUIOpen(player, drop.instanceID);
            }
            if (Plugin.Instance.craftModule != null && Plugin.Instance.craftModule.config.learnTables.Exists(x => x.id == drop.asset.id))
            {
                OnLearnUIOpen(player, drop.instanceID);
            }
            player.GetComponent<RecycleComponent>().isStoring = true;
            player.GetComponent<RecycleComponent>().currentID = drop.asset.id;
        } 

        public void OnRepairUIOpen(Player player, uint instanceID)
        {
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Ремонтный верстак");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Отремонтировать");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
            GetRepairCost(player);
        }

        public void OnLearnUIOpen(Player player, uint instanceID)
        {
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Стол изучения");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Изучить");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
            GetLearnCost(player);
        }

        private void GetLearnCost(Player player)
        {
            List<Learn> learns = new List<Learn>();
            if (!player.inventory.isStoring) return;
            InteractableStorage storage = player.inventory.storage;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            foreach (Learn learn in Plugin.Instance.craftModule.config.learns)
            {
                if (NeedHelper.isNeedsExists(storage, learn.needs)) learns.Add(learn);
            }
            Learn currentLearn = learns.FindLast(x => craftComponent.learned.Contains(x.learnedId));
            if (currentLearn == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Стол изучения");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Изучить");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
                craftComponent.lastItemLearnUI = 0;
                return;
            }
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, currentLearn.learnedId);

            string text = asset.itemName + "\n";
            text += NeedHelper.GetNeedText(currentLearn.needs);

            if (currentLearn.id != craftComponent.lastItemLearnUI)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Стол изучения");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", text);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Изучить");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", true);
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", IconHelper.GetIcon(asset.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", IconHelper.GetIcon(asset.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                craftComponent.lastItemLearnUI = currentLearn.id;
            }
            GetLearnCost(player);
        }

        private void LearnCost(Player player)
        {
            List<Learn> learns = new List<Learn>();
            if (!player.inventory.isStoring) return;
            InteractableStorage storage = player.inventory.storage;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            foreach (Learn learn in Plugin.Instance.craftModule.config.learns)
            {
                if (NeedHelper.isNeedsExists(storage, learn.needs)) learns.Add(learn);
            }
            Learn currentLearn = learns.FindLast(x => craftComponent.learned.Contains(x.learnedId));
            if (currentLearn == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Стол изучения");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Изучить");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
                craftComponent.lastItemLearnUI = 0;
                return;
            }
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, currentLearn.learnedId);

            string text = asset.itemName + "\n";
            text += NeedHelper.GetNeedText(currentLearn.needs);

            if (currentLearn.id != craftComponent.lastItemLearnUI)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Стол изучения");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", text);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_text", "Недоступно");
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_text", "Изучить");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", true);
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", IconHelper.GetIcon(asset.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", IconHelper.GetIcon(asset.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                craftComponent.lastItemLearnUI = currentLearn.id;
            }
            GetLearnCost(player);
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
            if (repair == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "Выберите предмет для ремонта");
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
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", true);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            }

            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", true);
            EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", IconHelper.GetIcon(repair.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", IconHelper.GetIcon(repair.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
        }

        public void OnRecycleUIOpen(Player player, uint instanceID)
        {
            RecycleUse ou = recycles.Find(x => x.instanceID == instanceID);
            if (ou == null) return;
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Переработчик");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "");
            if (ou.isActive)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            }
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", true);
        }

        public void OnOvenUIOpen(Player player, uint instanceID)
        {
            OvenUse ou = ovens.Find(x => x.instanceID == instanceID);
            if (ou == null) return;
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle", true);
            if (!ou.isNFZ) 
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "Печь");
            else
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_name", "НФЗ");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_info", "Печь будет гореть: " + GetTime(ou.secondsReminedGas + ou.secondsReminedGasFull));
            if (ou.isActive)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", false);
            }
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", true);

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
            if (repair == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_deactivate_image", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "storage_activate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "recycle_timer", "Выберите предмет для ремонта");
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
            if (ovens.Exists(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()))
                ovens.Find(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()).StopOven();
            if (recycles.Exists(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()))
                recycles.Find(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()).StopRecycle();
        }

        internal void OnONButton(Player player)
        {
            if (ovens.Exists(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()))
                ovens.Find(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()).StartOven();
            if (recycles.Exists(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()))
                recycles.Find(x => x.storage.GetInstanceID() == player.inventory.storage.GetInstanceID()).StartRecycle();
            if (config.RepairID.Contains(player.GetComponent<RecycleComponent>().currentID)) 
                StartRepair(player);
        }

        internal void CloseStoreUI(Player player)
        {
            RecycleComponent component = player.GetComponent<RecycleComponent>();
            component.currentID = 0;
            component.isStoring = false;

            player.GetComponent<CraftComponent>().lastItemLearnUI = 0;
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

        public void StartOven()
        {
            if (isActive) return;
            GasCounter = Plugin.Instance.StartCoroutine(GasRutine());
            ItemRemaker = Plugin.Instance.StartCoroutine(OvenRutine());
            isActive = true;
        }

        public void StopOven()
        {
            if (!isActive) return;
            Plugin.Instance.StopCoroutine(ItemRemaker);
            Plugin.Instance.StopCoroutine(GasCounter);
            ItemRemaker = null;
            GasCounter = null;
            isActive = false;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage.GetInstanceID() != storage.GetInstanceID()) continue;
                Plugin.Instance.recycleModule.OnOvenUIOpen(sp.player, instanceID);
            }
        }

        private IEnumerator OvenRutine()
        {
            InteractableStorage storage = this.storage;
            bool isFull = false;
            bool isAllow = true;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage.GetInstanceID() != instanceID) continue;
                Plugin.Instance.recycleModule.OnOvenUIOpen(sp.player, instanceID);
            }
            while (true)
            {
                if (!isAllow || isFull)
                {
                    StopOven();
                    yield break;
                }
                byte x = 0;
                byte y = 0;
                OvenItem recycle = null;
                ItemJar jar = null;
                foreach (ItemJar item in storage.items.items)
                {
                    if (isNFZ)
                        recycle = Plugin.Instance.recycleModule.config.nfzItems.Find(x1 => x1.id == item.item.id);
                    else
                        recycle = Plugin.Instance.recycleModule.config.ovenItems.Find(x1 => x1.id == item.item.id);
                    if (recycle == null) continue;
                    x = item.x; y = item.y;
                    jar = item;
                    break;
                }
                if (recycle == null)
                {
                    StopOven();
                    yield break;
                }
                yield return new WaitForSeconds(recycle.timePerReady);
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
                        StopOven();
                        yield break;
                    }
                    yield break;
                }
                float multipe = 1f;
                if (recycle.isQualityCheck)
                    multipe = (100f - Convert.ToSingle(storage.items.getItem(storage.items.getIndex(x, y)))) / 100f;
                if (recycle.isAmountCheck)
                {
                    if (storage.items.getItem(storage.items.getIndex(x, y)).item.amount > 1)
                        storage.items.getItem(storage.items.getIndex(x, y)).item.amount -= 1;
                    else
                        storage.items.removeItem(storage.items.getIndex(x, y));
                }
                else
                    storage.items.removeItem(storage.items.getIndex(x, y));
                foreach (ItemInfo i in recycle.getItems)
                {
                    int rand = new System.Random().Next(0, 100);
                    if (rand > i.chance) continue;
                    if (i.isAmountable)
                    {
                        int count = Convert.ToInt32(i.amountInt * multipe);
                        foreach (ItemJar item in storage.items.items)
                        {
                            if (item.item.id != i.id) continue;
                            int countavailable = Convert.ToInt32(item.GetAsset().MaxAmountAsByte - item.item.amount);
                            if (countavailable >= count)
                            {
                                item.item.amount += Convert.ToByte(countavailable);
                                count = 0;
                            }
                            else
                            {
                                item.item.amount = item.GetAsset().MaxAmountAsByte;
                                count -= countavailable;
                            }
                            if (count > 0) break;
                        }
                        if (count > 0)
                            if (!storage.items.tryAddItem(new Item(i.id, Convert.ToByte(count), i.quality, i.state), true)) isFull = true;
                    }
                    else
                        if (!storage.items.tryAddItem(new Item(i.id, Convert.ToByte(i.amountInt), i.quality, i.state), true)) isFull = true;
                }
            }
        }

        private IEnumerator GasRutine()
        {
            InteractableStorage storage = this.storage;
            bool isFull = false;
            isActive = true;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage.GetInstanceID() != instanceID) continue;
                Plugin.Instance.recycleModule.OnOvenUIOpen(sp.player, instanceID);
            }
            while (true)
            {
                if (secondsReminedGas > 0)
                {
                    if (isNFZ) EffectManager.sendEffect(Plugin.Instance.recycleModule.config.nfzEffect, 5, position);
                    else EffectManager.sendEffect(Plugin.Instance.recycleModule.config.ovenEffect, 5, position);
                    yield return new WaitForSeconds(1f);
                    secondsReminedGas--;
                    foreach (SteamPlayer sp in Provider.clients.FindAll(l => l.player.inventory.storage.GetInstanceID() == storage.GetInstanceID()))
                        EffectManager.sendUIEffectText(Plugin.Instance.recycleModule.config.UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "storage_info", "Печь будет гореть: " + Plugin.Instance.recycleModule.GetTime(secondsReminedGas + secondsReminedGasFull));
                }
                byte x = 0;
                byte y = 0;
                bool isAllow = true;
                OvenGas recycle = null;
                ItemJar jar = null;
                foreach (ItemJar item in storage.items.items)
                {
                    if (isNFZ)
                        recycle = Plugin.Instance.recycleModule.config.nfzGases.Find(x1 => x1.id == item.item.id);
                    else
                        recycle = Plugin.Instance.recycleModule.config.ovenGases.Find(x1 => x1.id == item.item.id);
                    if (recycle == null) continue;
                    x = item.x; y = item.y;
                    jar = item;
                    break;
                }
                if (recycle == null)
                {
                    StopOven();
                    yield break;
                }
                if (jar == null)
                {
                    StopOven();
                    yield break;
                }
                if (!recycle.isAmountable || jar.item.amount <= 1)
                {
                    storage.items.removeItem(storage.items.getIndex(x, y));
                }
                else
                {
                    jar.item.amount--;
                    storage.items.updateAmount(storage.items.getIndex(x, y), jar.item.amount);
                }
                secondsReminedGas = recycle.timePerItem;
                secondsReminedGasFull = GetGasSeconds();
                foreach (SteamPlayer sp in Provider.clients.FindAll(l => l.player.inventory.storage.GetInstanceID() == storage.GetInstanceID()))
                    EffectManager.sendUIEffectText(Plugin.Instance.recycleModule.config.UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "storage_info", "Печь будет гореть: " + Plugin.Instance.recycleModule.GetTime(secondsReminedGas + secondsReminedGasFull));
            }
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
                if (sp.player.inventory.storage.GetInstanceID() != storage.GetInstanceID()) continue;
                Plugin.Instance.recycleModule.OnRecycleUIOpen(sp.player, instanceID);
            }
        }

        private IEnumerator RecycleRutine()
        {
            bool isFull = false;
            bool isAllow = true;
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (sp.player.inventory.storage.GetInstanceID() != storage.GetInstanceID()) continue;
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
                    multipe = (100f - Convert.ToSingle(storage.items.getItem(storage.items.getIndex(x, y)))) / 100f;
                if (recycle.isAmountCheck)
                {
                    if (storage.items.getItem(storage.items.getIndex(x, y)).item.amount > 1)
                        storage.items.getItem(storage.items.getIndex(x, y)).item.amount -= 1;
                    else
                        storage.items.removeItem(storage.items.getIndex(x, y));
                }
                else
                    storage.items.removeItem(storage.items.getIndex(x, y));
                foreach (ItemInfo i in recycle.getItems)
                {
                    int rand = new System.Random().Next(0, 100);
                    if (rand > i.chance) continue;
                    if (i.isAmountable)
                    {
                        int count = Convert.ToInt32(i.amountInt * multipe);
                        foreach (ItemJar item in storage.items.items)
                        {
                            if (item.item.id != i.id) continue;
                            int countavailable = Convert.ToInt32(item.GetAsset().MaxAmountAsByte - item.item.amount);
                            if (countavailable >= count)
                            {
                                item.item.amount += Convert.ToByte(countavailable);
                                count = 0;
                            }
                            else
                            {
                                item.item.amount = item.GetAsset().MaxAmountAsByte;
                                count -= countavailable;
                            }
                            if (count > 0) break;
                        }
                        if (count > 0)
                            if (!storage.items.tryAddItem(new Item(i.id, Convert.ToByte(count), i.quality, i.state), true)) isFull = true;
                    }
                    else
                        if (!storage.items.tryAddItem(new Item(i.id, Convert.ToByte(i.amountInt), i.quality, i.state), true)) isFull = true;
                }
            }
        }
    }
}
