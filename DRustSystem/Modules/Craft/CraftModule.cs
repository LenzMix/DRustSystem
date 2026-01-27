using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Helpers;
using Rocket.Core.Assets;
using Rocket.Unturned.Enumerations;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using UnityEngine.UIElements;
using static DRustSystem.Component.CraftComponent;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Craft
{
    public class CraftModule
    {
        public CraftConfig config = null;
        public Coroutine craftCoroutine = null;
        public Coroutine searchCoroutine = null;

        public CraftModule()
        {
            config = XMLBaseStorage.LoadCrafts();
            Rocket.Unturned.U.Events.OnPlayerConnected += OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected += OnDisconnect;
            //.onOpenStorageRequested += OnStorageRequest;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
            EffectManager.onEffectButtonClicked += CraftUIController.OnUI;
            EffectManager.onEffectTextCommitted += CraftUIController.OnText;
            UnturnedPlayerEvents.OnPlayerInventoryUpdated += OnLearnUpdate;
            craftCoroutine = Plugin.Instance.StartCoroutine(CraftCoroutine());
            searchCoroutine = Plugin.Instance.StartCoroutine(SearchCoroutine());
            Rocket.Core.Logging.Logger.Log("Craft Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            Plugin.Instance.StopCoroutine(craftCoroutine);
            Plugin.Instance.StopCoroutine(searchCoroutine);
            Rocket.Unturned.U.Events.OnPlayerConnected -= OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= OnDisconnect;
            //BarricadeManager.onOpenStorageRequested -= OnStorageRequest;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            EffectManager.onEffectButtonClicked -= CraftUIController.OnUI;
            EffectManager.onEffectTextCommitted -= CraftUIController.OnText;
            UnturnedPlayerEvents.OnPlayerInventoryUpdated -= OnLearnUpdate;
            config = null;
            Rocket.Core.Logging.Logger.Log("Craft Subsystem unloaded", ConsoleColor.Blue);
        }

        public IEnumerator CraftCoroutine()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    int level = GetLevelByTables(sp.player);
                    if (sp.player.GetComponent<CraftComponent>().craftLevel != level)
                    {
                        Plugin.Instance.hudModule.OnCraftLevelUpdate(sp.player, level);
                    }

                    bool isCrafting = sp.player.GetComponent<CraftComponent>().craftingNow.Count() > 0;
                    if (!isCrafting) continue;

                    if (sp.player.GetComponent<CraftComponent>().fullSecond > 1f) sp.player.GetComponent<CraftComponent>().fullSecond = 1f;

                    if (sp.player.GetComponent<CraftComponent>().fullSecond <= 0f)
                    {
                        sp.player.GetComponent<CraftComponent>().craftingNow[0].seconds -= (level < sp.player.GetComponent<CraftComponent>().craftingNow[0].level ? 0.1f : 1f);

                        if (sp.player.GetComponent<CraftComponent>().craftingNow[0].seconds <= 0)
                        {
                            SendItems(sp.player, sp.player.GetComponent<CraftComponent>().craftingNow[0]);
                            sp.player.GetComponent<CraftComponent>().craftingNow.RemoveAt(0);
                            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "menu_craft_list_item_" + sp.player.GetComponent<CraftComponent>().craftingNow.Count(), false);
                        }

                        if (sp.player.GetComponent<UIComponent>().isUI && sp.player.GetComponent<UIComponent>().mainMenuClass == UIComponent.EUIMenuClass.Craft)
                            UpdateCraftingInfo(sp.player);

                        sp.player.GetComponent<CraftComponent>().fullSecond = 1f;
                    }
                    else
                        sp.player.GetComponent<CraftComponent>().fullSecond -= 0.1f;

                    if (sp.player.GetComponent<CraftComponent>().craftingNow.Count() > 0)
                    {
                        if (sp.player.GetComponent<CraftComponent>().lastCraftedItem != sp.player.GetComponent<CraftComponent>().craftingNow[0].id)
                        {
                            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, sp.player.GetComponent<CraftComponent>().craftingNow[0].id);
                            sp.player.GetComponent<CraftComponent>().lastCraftedItem = sp.player.GetComponent<CraftComponent>().craftingNow[0].id;
                            sp.player.GetComponent<CraftComponent>().lastCraftedItemName = asset.itemName;
                            EffectManager.sendUIEffectText(Plugin.Instance.Configuration.Instance.HUDKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_main_crafting_text", sp.player.GetComponent<CraftComponent>().lastCraftedItemName);
                        }
                        EffectManager.sendUIEffectText(Plugin.Instance.Configuration.Instance.HUDKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_main_crafting_text_percent", (sp.player.GetComponent<CraftComponent>().craftingNow[0].seconds * (level < sp.player.GetComponent<CraftComponent>().craftingNow[0].level ? 10 : 1)).ToString("0"));
                        EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.HUDKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_main_crafting", true);
                    }
                    else
                    {
                        EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.HUDKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_main_crafting", false);
                        sp.player.GetComponent<CraftComponent>().lastCraftedItem = ushort.MaxValue;
                        sp.player.GetComponent<CraftComponent>().lastCraftedItemName = string.Empty;
                    }
                }
                yield return new WaitForSeconds(0.1f);
            }
        }

        public IEnumerator SearchCoroutine()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    CraftComponent craftComponent = sp.player.GetComponent<CraftComponent>();
                    if (craftComponent.currentSearch == craftComponent.lastSearch) continue;
                    if (!sp.player.GetComponent<UIComponent>().isUI || sp.player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) continue;
                    craftComponent.lastSearch = craftComponent.currentSearch;
                    LoadType(sp.player, craftComponent.type);
                }
                yield return new WaitForSeconds(3f);
            }
        }

        private void SendItems(Player player, Crafting crafting)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = config.crafts.Find(x => x.id == crafting.id);
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, craft.id);
            if (craft.isAmountable)
            {
                byte MaxAmountAsByte = asset.MaxAmountAsByte;
                int count = crafting.count * Convert.ToInt32(craft.amount);
                while (count > 0)
                    if (MaxAmountAsByte < count)
                    {
                        count -= Convert.ToInt32(craft.amount);
                        if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(craft.id, craft.amount, craft.quality), false, false, false, true))
                            ItemManager.dropItem(new SDG.Unturned.Item(craft.id, craft.amount, craft.quality), player.transform.position, true, false, true);
                    }
                    else
                    {
                        count = 0;
                        if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(craft.id, Convert.ToByte(count), craft.quality), false, false, false, true))
                            ItemManager.dropItem(new SDG.Unturned.Item(craft.id, Convert.ToByte(count), craft.quality), player.transform.position, true, false, true);
                    }
            }
            else
            {
                int count = crafting.count;
                while (count > 0)
                {
                    if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(craft.id, asset.amount, craft.quality), false, false, false, true))
                        ItemManager.dropItem(new SDG.Unturned.Item(craft.id, asset.amount, craft.quality), player.transform.position, true, false, true);
                    count--;
                }
            }
        }

        // Верстак изучение

        public void OpenWorkbenchMenu(Player p, int level)
        {
            if (level > 3) return;
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            EffectManager.sendUIEffect(30011, config.UIKey, pc, true);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_level_{level}", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_exit", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_start", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_needs", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_item", false);

            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            p.GetComponent<CraftComponent>().isLearnTableUI = true;
            p.GetComponent<CraftComponent>().lastItemLearnTableUI = ushort.MaxValue;

            Plugin.Instance.StartCoroutine(LoadLearns(p));
        }

        public IEnumerator LoadLearns(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            List<Learn> learns = config.learns.FindAll(x => x.isWorkbench != true);
            foreach (Learn lear in learns)
            {
                bool isLearned = cComp.learned.Contains(lear.id);
                bool isLearnedPast = cComp.learned.Contains(lear.learnedId) || lear.learnedId == 0 || lear.learnedId == ushort.MaxValue;
                EffectManager.sendUIEffectImageURL(config.UIKey, pc, true, $"learn_btn_{lear.id}_image", IconHelper.GetIcon(lear.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                if (isLearned)
                {
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_lock", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_already", true);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_allow", true);
                    yield return null;
                    continue;
                }
                if (!isLearned && isLearnedPast)
                {
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_lock", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_already", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_allow", true);
                    yield return null;
                    continue;
                }
                if (!isLearned && !isLearnedPast)
                {
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_lock", true);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_already", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_allow", false);
                    yield return null;
                    continue;
                }
                yield return null;
            }
            yield break;
        }

        public void WorkBenchSelect(Player p, ushort id)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            var learn = config.learns.Find(x => x.id == id && x.isWorkbench != true);
            if (learn == null) return;
            bool isLearned = cComp.learned.Contains(learn.id);
            bool isLearnedPast = cComp.learned.Contains(learn.learnedId) || learn.learnedId == 0 || learn.learnedId == ushort.MaxValue;
            if (!isLearned && !isLearnedPast || isLearned) return;
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, learn.id);
            if (asset == null) return;
            if (cComp.lastItemLearnTableUI != 0 && cComp.lastItemLearnTableUI != ushort.MaxValue)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{cComp.lastItemLearnTableUI}_trg_select", false);
            }
            p.GetComponent<CraftComponent>().lastItemLearnTableUI = learn.id;
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{learn.id}_trg_select", true);
            List<Need> needs = learn.needs;
            string text = NeedHelper.GetNeedText(needs);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_start", NeedHelper.isNeedsExists(p, needs));
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"learn_window_needs_main_text", text);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_needs", true);
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"learn_window_item_name_text", asset.itemName);
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"learn_window_item_main_text", asset.itemDescription);
            EffectManager.sendUIEffectImageURL(config.UIKey, pc, true, $"learn_window_item_name_image", IconHelper.GetIcon(learn.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_item", true);
        }

        public void WorkBenchUnselect(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{cComp.lastItemLearnTableUI}_trg_select", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_needs", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_start", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_item", false);
            p.GetComponent<CraftComponent>().lastItemLearnTableUI = ushort.MaxValue;
        }

        public void WorkBenchLearn(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            var learn = config.learns.Find(x => x.id == cComp.lastItemLearnTableUI && x.isWorkbench != true);
            if (learn == null)
            {
                WorkBenchUnselect(p);
                return;
            }
            bool isLearned = cComp.learned.Contains(learn.id);
            bool isLearnedPast = cComp.learned.Contains(learn.learnedId) || learn.learnedId == 0 || learn.learnedId == ushort.MaxValue;
            if (!isLearned && !isLearnedPast || isLearned)
            {
                WorkBenchUnselect(p);
                return;
            }
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, learn.id);
            if (asset == null)
            {
                WorkBenchUnselect(p);
                return;
            }
            if (!NeedHelper.isNeedsExists(p, learn.needs))
            {
                WorkBenchUnselect(p);
                return;
            }
            if (!NeedHelper.RemoveNeeds(p, learn.needs))
            {
                WorkBenchUnselect(p);
                return;
            }
            p.GetComponent<CraftComponent>().learned.Add(learn.id);
            Plugin.Instance.DatabaseStorage.SaveLearns(p.channel.owner.playerID.steamID.m_SteamID, p.GetComponent<CraftComponent>().learned);
            Plugin.Instance.StartCoroutine(LearnOK(p));
        }

        public IEnumerator LearnOK(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            ushort learnedid = cComp.lastItemLearnTableUI;
            p.GetComponent<CraftComponent>().lastItemLearnTableUI = ushort.MaxValue;
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{learnedid}_trg_select", false);
            yield return null;
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_needs", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_start", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_window_item", false);
            yield return null;
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{learnedid}_trg_already", true);
            List<Learn> learns = config.learns.FindAll(x => x.learnedId == learnedid && x.isWorkbench != true);
            foreach (Learn lear in learns)
            {
                bool isLearned = cComp.learned.Contains(lear.id);
                bool isLearnedPast = cComp.learned.Contains(lear.learnedId) || lear.learnedId == 0 || lear.learnedId == ushort.MaxValue;
                if (isLearned)
                {
                    continue;
                }
                if (!isLearned && isLearnedPast)
                {
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_lock", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_already", false);
                    EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"learn_btn_{lear.id}_trg_allow", true);
                    yield return null;
                    continue;
                }
                if (!isLearned && !isLearnedPast)
                {
                    continue;
                }
                yield return null;
            }
            yield break;
        }

        public void WorkBenchClose(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            EffectManager.askEffectClearByID(30011, pc);
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);

            p.GetComponent<CraftComponent>().isLearnTableUI = false;
            p.GetComponent<CraftComponent>().lastItemLearnTableUI = ushort.MaxValue;
        }

        public void OpenLearnMenu(Player p, BarricadeDrop drop)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            InteractableStorage storage = (InteractableStorage)drop.interactable;
            if (storage == null) return;
            if (p.GetComponent<CraftComponent>().waitForClose != null) Plugin.Instance.StopCoroutine(p.GetComponent<CraftComponent>().waitForClose);
            p.GetComponent<CraftComponent>().LearnStorage = storage;
            p.GetComponent<CraftComponent>().waitForClose = Plugin.Instance.StartCoroutine(WaitForClose(p));
            EffectManager.sendUIEffect(30002, config.UIKey, pc, true);
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_name", "Стол изучения");
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"recycle", true);
            LoadLearnTable(p);
        }

        private void LoadLearnTable(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            InteractableStorage storage = cComp.LearnStorage;

            // 1) Если ссылка потерялась — аккуратно выходим
            if (storage == null)
            {
                if (p.inventory.isStoring)
                    p.inventory.closeStorage();
                return;
            }

            // 2) Если игрок не в хранилище или открыл НЕ то хранилище — выйти
            if (!p.inventory.isStoring || p.inventory.storage != storage)
            {
                return;
            }

            // 3) Проверяем наличие items и количества
            var items = storage.items;
            if (items == null || items.getItemCount() <= 0)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Положите предмет для изучения");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            // 4) Берём первый предмет
            ItemJar item = items.items[0];

            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate_image", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate_image", true);
            EffectManager.sendUIEffectImageURL(config.UIKey, pc, true, $"storage_deactivate_image", IconHelper.GetIcon(item.item.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            EffectManager.sendUIEffectImageURL(config.UIKey, pc, true, $"storage_activate_image", IconHelper.GetIcon(item.item.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));

            var learn = config.learns.Find(x => x.id == item.item.id && x.isWorkbench == true);
            if (learn == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Предмет невозможно изучить");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            if (!cComp.learned.Contains(learn.learnedId) && learn.learnedId != 0 && learn.learnedId != ushort.MaxValue)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Недостаточно знаний для изучения данного предмета");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            if (cComp.learned.Contains(learn.id))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Данный предмет уже изучен");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            string need = "Для изучения требуется:\n" + NeedHelper.GetNeedText(learn.needs);
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", need);

            if (!NeedHelper.isNeedsExists(p, learn.needs))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Недостаточно материалов для обучения");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", false);
            EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_activate_text", "Изучить предмет");
            EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", true);
        }

        private void OnLearnUpdate(UnturnedPlayer player, InventoryGroup inventoryGroup, byte inventoryIndex, ItemJar P)
        {
            if (player.GetComponent<CraftComponent>().LearnStorage == null) return;
            LoadLearnTable(player.Player);
        }

        public void TryLearnTable(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var cComp = p.GetComponent<CraftComponent>();
            InteractableStorage storage = cComp.LearnStorage;

            if (storage == null)
            {
                if (p.inventory.isStoring)
                    p.inventory.closeStorage();
                return;
            }

            if (!p.inventory.isStoring || p.inventory.storage != storage)
                return;

            var items = storage.items;
            if (items == null || items.getItemCount() <= 0)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate_image", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Положите предмет для изучения");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }

            ItemJar item = items.items[0];
            var learn = config.learns.Find(x => x.id == item.item.id && x.isWorkbench == true);
            if (learn == null)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Предмет невозможно изучить");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }
            if (!cComp.learned.Contains(learn.learnedId) && learn.learnedId != 0 && learn.learnedId != ushort.MaxValue)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Недостаточно знаний для изучения данного предмета");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }
            if (cComp.learned.Contains(learn.id))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Данный предмет уже изучен");
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_info", "");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }
            if (!NeedHelper.isNeedsExists(p, learn.needs))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Недостаточно материалов для обучения");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }
            if (!NeedHelper.RemoveNeeds(p, learn.needs))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_activate", false);
                EffectManager.sendUIEffectText(config.UIKey, pc, true, $"storage_deactivate_text", "Недостаточно материалов для обучения");
                EffectManager.sendUIEffectVisibility(config.UIKey, pc, true, $"storage_deactivate", true);
                return;
            }
            p.inventory.closeStorage();
            storage.items.removeItem(0);
            Plugin.Instance.hudModule.SendMessage(p, "Вы изучили новый предмет");
            return;
        }

        public IEnumerator WaitForClose(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            ushort id = ushort.MaxValue;
            if (p.inventory.isStoring)
            {
                if (p.inventory.storage.items.items.Count() > 0)
                    id = p.inventory.storage.items.items[0].item.id;
            }
            while (p.inventory.isStoring && p.inventory.storage == p.GetComponent<CraftComponent>().LearnStorage)
            {
                if (p.inventory.storage.items.items.Count() > 0 && id != p.inventory.storage.items.items[0].item.id)
                {
                    id = p.inventory.storage.items.items[0].item.id;
                    LoadLearnTable(p);
                }
                yield return new WaitForFixedUpdate();
            }
            p.GetComponent<CraftComponent>().LearnStorage = null;
            p.GetComponent<CraftComponent>().waitForClose = null;
            EffectManager.askEffectClearByID(30002, pc);
            yield break;
        }

        private void OnLean(PlayerAnimator animator)
        {
            Console.WriteLine("Try open UI Craft");
            if (animator.lean != 1) return;
            Console.WriteLine("Need Open Craft");
            OpenCraftMenu(animator.player);
        }

        public void OpenCraftMenu(Player p)
        {
            int level = GetLevelByTables(p);
            p.GetComponent<UIComponent>().isUI = true;
            p.GetComponent<UIComponent>().mainMenuClass = UIComponent.EUIMenuClass.Craft;
            EffectManager.sendUIEffect(config.UIID, config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true);
            p.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft", true);
            if (Plugin.Instance.Configuration.Instance.isVanilla)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_craft", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_statistic", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_kits", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_players", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_inventory_trg", true);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_head_craft_trg", true);
            }
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft", true);
            LoadType(p, craftType.build);
            UpdateCraftingInfo(p);
        }

        private void UpdateCraftingInfo(Player p)
        {
            for (int i = 0; i < p.GetComponent<CraftComponent>().craftingNow.Count(); i++)
            {
                Crafting crafting = p.GetComponent<CraftComponent>().craftingNow[i];
                Craft craft = config.crafts.Find(x => x.id == crafting.id);
                
                int count = (craft == null || craft.amount <= 0 ? 1 : craft.amount) * crafting.count;
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_list_item_" + i, true);
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_list_item_" + i + "_count", (count > 1 ? "x" + count : ""));
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_list_item_" + i, IconHelper.GetIcon(crafting.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                int time = Convert.ToInt32(crafting.seconds * (GetLevelByTables(p) < craft.levelTableNeed ? 10 : 1));
                string timeString = time > 600 ? ">99" : time.ToString();
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_list_item_" + i + "_timer_text", timeString);
            }
        }

        public void LoadType(Player p, craftType type)
        {
            List<Craft> crafts = config.crafts.FindAll(x => x.type == type || type == craftType.all || (type == craftType.favourite && p.GetComponent<CraftComponent>().favorite.Contains(x.id))).FindAll(x => p.GetComponent<CraftComponent>().lastSearch == "" || ((ItemAsset)Assets.find(EAssetType.ITEM, x.id)).name.ToLower().Contains(p.GetComponent<CraftComponent>().lastSearch.ToLower()) && p.GetComponent<CraftComponent>().lastSearch != "").FindAll(x => ((ItemAsset)Assets.find(EAssetType.ITEM, x.id)) != null);
            List<Craft> oldCrafts = p.GetComponent<CraftComponent>().crafts;
            SendTypeCraftUpdateButton(p, type);
            for (int i = crafts.Count(); i < oldCrafts.Count; i++)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString(), false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + p.GetComponent<CraftComponent>().selectedItem + "_trg_select", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_information_window", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_needs_window", false);
            p.GetComponent<CraftComponent>().selectedItem = -1;
            p.GetComponent<CraftComponent>().selectedCount = 0;
            p.GetComponent<CraftComponent>().crafts = crafts;
            Console.WriteLine("Load Type - Crafts" + p.GetComponent<CraftComponent>().crafts.Count());
            for (int i = 0; i < crafts.Count(); i++)
            {
                Craft craft = crafts[i];
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i + "_image", IconHelper.GetIcon(craft.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString(), true);
                if (craft.isNeedToLearn && !p.GetComponent<CraftComponent>().learned.Contains(craft.needToLearn))
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "", false);
                else
                {
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "", true);
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "_trg_allow", true);
                    if (p.GetComponent<CraftComponent>().favorite.Contains(craft.id))
                        EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "_favorite", true);
                    else
                        EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "_favorite", false);
                }
            }
        }

        private void SendTypeCraftUpdateButton(Player p, craftType type)
        {
            //Console.WriteLine("Old Carft Type: " + p.GetComponent<CraftComponent>().type.ToString());
            //Console.WriteLine("New Carft Type: " + type.ToString());
            if (p.GetComponent<CraftComponent>().type == type) return;
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_type_" + p.GetComponent<CraftComponent>().type.ToString() + "_activation", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_type_" + type.ToString() + "_activation", true);
            p.GetComponent<CraftComponent>().type = type;
        }

        public int GetLevelByTables(Player up)
        {
            int level = 0;
            float r = config.radiusTableWork;

            // --- Barricades ---
            var barr = new List<Transform>();
            var reg = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(up.transform.position, r + 0.1f, reg);
            BarricadeManager.getBarricadesInRadius(up.transform.position, r, reg, barr);
            //Console.WriteLine($"GetLevelTable - Here {barr.Count()} barricades");
            foreach (var t in barr)
            {
                var drop = BarricadeManager.FindBarricadeByRootTransform(t)
                       ?? BarricadeManager.FindBarricadeByRootTransform(t.root);
                if (drop == null) continue;

                //Console.WriteLine($"GetLevelTable - ID: {drop.asset.id}");

                var table = config.tables.Find(x => x.id == drop.asset.id);
                if (table != null)
                {
                    //Console.WriteLine($"GetLevelTable - Level: {table.level}");
                    level = Math.Max(level, table.level);
                    if (level >= 3) return 3;
                }
            }

            return level;
        }

        public int GetLevelByTables(UnturnedPlayer up) => GetLevelByTables(up.Player);


        private void OnDisconnect(UnturnedPlayer player)
        {
            CraftComponent cc = player.GetComponent<CraftComponent>();
            foreach (Crafting crafting in cc.craftingNow)
            {
                Craft craft = config.crafts.Find(x => x.id == crafting.id);
                foreach (Need need in craft.needs)
                {
                    if (!need.isAmountable)
                        for (int i = 0; i < crafting.count * need.count; i++)
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(need.id, true), player.Position, false, true, true);
                        }
                    else
                    {
                        byte MaxAmountAsByte = ((ItemAsset)Assets.find(EAssetType.ITEM, need.id)).MaxAmountAsByte;
                        int count = need.count * crafting.count;
                        while (count > 0)
                            if (count > MaxAmountAsByte)
                            {
                                count -= Convert.ToInt32((int)MaxAmountAsByte);
                                ItemManager.dropItem(new SDG.Unturned.Item(need.id, MaxAmountAsByte, 0), player.Position, false, true, true);
                            }
                            else
                            {
                                count = 0;
                                ItemManager.dropItem(new SDG.Unturned.Item(need.id, Convert.ToByte(count), 0), player.Position, false, true, true);
                            }
                    }
                }
            }
            cc.craftingNow = new List<Crafting>();
        }

        private void OnConnect(UnturnedPlayer player)
        {
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetLearns(player.CSteamID.m_SteamID));
        }

        internal void CloseUI(Player player)
        {
            EffectManager.askEffectClearByID(config.UIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID));
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            player.GetComponent<CraftComponent>().selectedCount = -1;
            player.GetComponent<CraftComponent>().selectedItem = -1;
            player.GetComponent<CraftComponent>().crafts = new List<Craft>();
            player.GetComponent<CraftComponent>().type = craftType.build;
            player.GetComponent<UIComponent>().isUI = false;
        }

        internal void LoadItem(Player player, int selectItem)
        {
            Console.WriteLine("Load Items - Start");
            if (!player.GetComponent<UIComponent>().isUI) return;
            Console.WriteLine("Load Items - Player have UI");
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            Console.WriteLine("Load Items - Menu = Craft");
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            if (craftComponent.selectedItem == selectItem) return;
            if (!CheckSelectCraftAllow(player, selectItem)) return;
            SendUnactiveItem(player, craftComponent.selectedItem);
            //Console.WriteLine("Load Items - Old item is unactive (Must played animation");
            SendActiveItem(player, selectItem);
            Console.WriteLine("Load Items - New item set active");
            Craft oldCraft = craftComponent.selectedItem == -1 ? null : craftComponent.crafts[craftComponent.selectedItem];
            //Console.WriteLine("Load Items - Old craft get");
            //Console.WriteLine("Load Items - Crafts " + craftComponent.crafts.Count());
            //Console.WriteLine("Load Items - ItemCount " + selectItem);
            Craft craft = craftComponent.crafts[selectItem];
            if (craft == null) return;
            if (oldCraft != null && craft == oldCraft) return;
            Console.WriteLine("Load Items - New craft get");
            ItemAsset item = ((ItemAsset)Assets.find(EAssetType.ITEM, craft.id));
            if (craftComponent.selectedItem >= 0)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + player.GetComponent<CraftComponent>().selectedItem + "_trg_select", false);
            Console.WriteLine("Load Items - Old craft was off");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + selectItem + "_trg_select", true);
            Console.WriteLine("Load Items - New craft was on");
            if (oldCraft != null && craft.levelTableNeed != oldCraft.levelTableNeed)
            {
                Console.WriteLine("Load Items - Workbech edit");
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_wb" + oldCraft.levelTableNeed, false);
            }
            if (craft.levelTableNeed > 0) 
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_wb" + craft.levelTableNeed, true);
            Console.WriteLine("Load Items - Workbench showed");
            craftComponent.selectedItem = selectItem;
            //EffectManager.ReceiveEffectPositionRotation
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_name", item.itemName);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_descr", item.itemDescription);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_time_text", craft.seconds.ToString("0.0"));
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_add_text", craft.secondsAdditionalPerCount.ToString("0.0"));
            EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_icon", IconHelper.GetIcon(craft.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            Console.WriteLine("Load Items - Get all information about item");
            if (craftComponent.favorite.Contains(craft.id))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_a", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_a", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_d", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_d", false);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_a", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_a", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_d", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_d", true);
            }
            Console.WriteLine("Load Items - Checked favourite");
            if (oldCraft != null) 
                for (int i = craft.needs.Count(); i < oldCraft.needs.Count(); i++)
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_" + i, false);
            Console.WriteLine("Load Items - Loaded need");
            craftComponent.selectedCount = 1;
            UpdateNeed(player, true);
            Console.WriteLine("Load Items - All needs showed");
            for (int i = 0; i < craft.needs.Count(); i++)
            {
                Need need = craft.needs[i];
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_" + i + "_have_text", CountNeed(player, need).ToString());
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_" + i , true);
                //Console.WriteLine("Load Items - Load visibility of needs");
            }
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_window", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_window", true);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_count_if", "1");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_count_if Input Caret", "1");
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_count_if_text", "1");
            craftComponent.selectedCount = 1;
            //Console.WriteLine("Load Items - Opened all windows");
        }

        private int CountNeed(Player player, Need need)
        {
            int count = 0;
            for (byte index = 0; index < (byte)7; ++index)
            {
                if (player.inventory.items[(int)index].getItemCount() > (byte)0)
                {
                    foreach (ItemJar itemJar in player.inventory.items[(int)index].items.FindAll(x => x.item.id == need.id))
                    {
                        if (need.isAmountable)
                            count += itemJar.item.amount;
                        else
                            count++;
                    }
                }
            }
            return count;
        }

        private bool isNeed(Player player, Need need, int needCount)
        {
            int count = 0;
            for (byte index = 0; index < (byte)7; ++index)
            {
                if (player.inventory.items[(int)index].getItemCount() > (byte)0)
                {
                    foreach (ItemJar itemJar in player.inventory.items[(int)index].items.FindAll(x => x.item.id == need.id))
                    {
                        if (need.isAmountable)
                            count += itemJar.item.amount;
                        else
                            count++;
                    }
                }
            }
            return needCount <= count;
        }

        private void GetNeed(Player player, Need need, int needCount)
        {
            int count = needCount;
            for (byte index = 0; index < (byte)7; ++index)
            {
                if (player.inventory.items[(int)index].getItemCount() > (byte)0)
                {
                    foreach (ItemJar itemJar in player.inventory.items[(int)index].items.FindAll(x => x.item.id == need.id))
                    {
                        if (need.isAmountable)
                            if (itemJar.item.amount <= count)
                            {
                                count -= itemJar.item.amount;
                                player.inventory.removeItem(index, player.inventory.getIndex(index, itemJar.x, itemJar.y));
                            }
                            else
                            {
                                itemJar.item.amount -= Convert.ToByte(count);
                                player.inventory.items[index].updateAmount(player.inventory.getIndex(index, itemJar.x, itemJar.y), itemJar.item.amount);
                                player.inventory.ReceiveUpdateAmount(index, player.inventory.getIndex(index, itemJar.x, itemJar.y), itemJar.item.amount);
                                count = 0;
                            }
                        else
                        {
                            player.inventory.removeItem(index, player.inventory.getIndex(index, itemJar.x, itemJar.y));
                            count--;
                        }
                        if (count <= 0) return;
                    }
                }
            }
        }

        public void UpdateNeed(Player player, bool isNew)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;

            var cc = player.GetComponent<CraftComponent>();
            if (cc.selectedItem < 0 || cc.selectedItem >= cc.crafts.Count) return;

            var craft = cc.crafts[cc.selectedItem];
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);

            for (int i = 0; i < craft.needs.Count; i++)
            {
                var need = craft.needs[i];

                if (isNew)
                {
                    var item = (ItemAsset)Assets.find(EAssetType.ITEM, need.id);
                    EffectManager.sendUIEffectText(config.UIKey, conn, true, $"menu_craft_needs_item_{i}_amount_text", need.count.ToString());
                    if (item != null)
                        EffectManager.sendUIEffectText(config.UIKey, conn, true, $"menu_craft_needs_item_{i}_name_text", item.itemName);
                }

                // всего нужно
                EffectManager.sendUIEffectText(config.UIKey, conn, true, $"menu_craft_needs_item_{i}_total_text", (need.count * cc.selectedCount).ToString());
                // имеется СЕЙЧАС
                EffectManager.sendUIEffectText(config.UIKey, conn, true, $"menu_craft_needs_item_{i}_have_text", CountNeed(player, need).ToString());
            }

            EffectManager.sendUIEffectText(config.UIKey, conn, true, "menu_craft_needs_count_if", cc.selectedCount.ToString());
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "menu_craft_needs_count_if Input Caret", cc.selectedCount.ToString());
            EffectManager.sendUIEffectText(config.UIKey, conn, true, "menu_craft_needs_count_if_text", cc.selectedCount.ToString());
        }


        private bool CheckSelectCraftAllow(Player player, int selectItem)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[selectItem];
            if (craft.isNeedToLearn && !craftComponent.learned.Contains(craft.needToLearn)) return false;
            return true;
        }

        private void SendUnactiveItem(Player player, int selectedItem) => EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_"+selectedItem+"_trg_select", false);

        private void SendActiveItem(Player player, int selectItem) => EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + selectItem + "_trg_select", true);

        internal void DropCraft(Player player, int selectItem)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;

            var cc = player.GetComponent<CraftComponent>();
            if (cc.craftingNow.Count <= selectItem) return;          // <-- фикс границы

            var crafting = cc.craftingNow[selectItem];
            var craft = config.crafts.Find(x => x.id == crafting.id);
            if (craft == null) return;

            // посчитать, сколько надо вернуть (учитывая множитель count)
            var toReturn = new List<Need>();
            foreach (var need in craft.needs)
            {
                toReturn.Add(new Need
                {
                    id = need.id,
                    isAmountable = need.isAmountable,                 // не теряем тип
                    count = need.count * crafting.count               // множитель из очереди
                });
            }

            // вернуть ресурсы
            NeedHelper.GiveNeeds(player, toReturn, 1);                // <-- передаём toReturn

            // убрать задачу из очереди и обновить интерфейс
            cc.craftingNow.RemoveAt(selectItem);
            UpdateCraftingInfo(player);                               // перерисовать список
            EffectManager.sendUIEffectVisibility(
                config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID),
                true, $"menu_craft_list_item_{cc.craftingNow.Count}", false
            );
            UpdateNeed(player, false);
        }


        internal void TryStartCraft(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) 
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return; 
            }
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return;
            }
            if (player.GetComponent<CraftComponent>().selectedItem < 0)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return;
            }
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            if (craft.levelTableNeed > GetLevelByTables(player))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return;
            }
            if (craft.isNeedToLearn && !craftComponent.learned.Contains(craft.needToLearn))
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return;
            }
            foreach (Need need in craft.needs)
                if (!isNeed(player, need, need.count * craftComponent.selectedCount)) 
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_start_err", true);
                return; 
            }
            foreach (Need need in craft.needs)
                GetNeed(player, need, need.count * craftComponent.selectedCount);
            craftComponent.craftingNow.Add(new Crafting
            {
                id = craft.id,
                count = craftComponent.selectedCount,
                seconds = craft.seconds + (craftComponent.selectedCount - 1) * craft.secondsAdditionalPerCount,
                level = craft.levelTableNeed
            });
            UpdateCraftingInfo(player);
            UpdateNeed(player, false);
        }

        internal void TryMaxCraft(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (player.GetComponent<CraftComponent>().selectedItem < 0) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            craftComponent.selectedCount = craft.MaxAmountItems;
            UpdateNeed(player, false);
        }

        internal void TryMinusCraft(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (player.GetComponent<CraftComponent>().selectedItem < 0) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            if (craftComponent.selectedCount <= 1) return;
            craftComponent.selectedCount = craftComponent.selectedCount - 1;
            UpdateNeed(player, false);
        }

        internal void TryPlusCraft(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (player.GetComponent<CraftComponent>().selectedItem < 0) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            if (craftComponent.selectedCount >= craft.MaxAmountItems) return;
            craftComponent.selectedCount = craftComponent.selectedCount + 1;
            UpdateNeed(player, false);
        }

        internal void UpdateFavorite(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (player.GetComponent<CraftComponent>().selectedItem < 0) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            if (!craftComponent.favorite.Contains(craft.id)) craftComponent.favorite.Add(craft.id);
            else craftComponent.favorite.Remove(craft.id);
            bool isFavoriteOld = craftComponent.favorite.Contains(craft.id);
            if (isFavoriteOld)
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + craftComponent.selectedItem + "_favorite", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_a", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_a", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_d", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_d", false);
            }
            else
            {
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + craftComponent.selectedItem + "_favorite", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_a", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_a", false);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_text_d", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_image_d", true);
            }
        }

        internal void SetLearn(ulong steamID, List<ushort> p)
        {
            var player = PlayerTool.getPlayer(new CSteamID(steamID));
            if (player == null) return;
            player.GetComponent<CraftComponent>().learned = p;
        }
    }
}
