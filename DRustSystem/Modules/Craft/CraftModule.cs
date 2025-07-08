using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Helpers;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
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
            BarricadeManager.onOpenStorageRequested += OnStorageRequest;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
            EffectManager.onEffectButtonClicked += CraftUIController.OnUI;
            EffectManager.onEffectTextCommitted += CraftUIController.OnText;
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
            BarricadeManager.onOpenStorageRequested -= OnStorageRequest;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            EffectManager.onEffectButtonClicked -= CraftUIController.OnUI;
            EffectManager.onEffectTextCommitted -= CraftUIController.OnText;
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
                    if (sp.player.GetComponent<CraftComponent>().craftingNow.Count() <= 0) continue;
                    sp.player.GetComponent<CraftComponent>().craftingNow[0].seconds -= (level < sp.player.GetComponent<CraftComponent>().craftingNow[0].level ? 0.1f : 1f);
                    if (sp.player.GetComponent<CraftComponent>().craftingNow[0].seconds <= 0)
                    {
                        SendItems(sp.player, sp.player.GetComponent<CraftComponent>().craftingNow[0]);
                        sp.player.GetComponent<CraftComponent>().craftingNow.RemoveAt(0);
                        EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "menu_craft_list_item_" + sp.player.GetComponent<CraftComponent>().craftingNow.Count(), false);
                    }
                    if (!sp.player.GetComponent<UIComponent>().isUI || sp.player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) continue;
                    UpdateCraftingInfo(sp.player);
                }
                yield return new WaitForSeconds(1f);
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
            if (craft.isAmountable)
            {
                byte MaxAmountAsByte = ((ItemAsset)Assets.find(EAssetType.ITEM, craft.id)).MaxAmountAsByte;
                int count = crafting.count * Convert.ToInt32(craft.amount);
                while (count > 0)
                    if (MaxAmountAsByte < count)
                    {
                        count -= Convert.ToInt32(MaxAmountAsByte);
                        if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(craft.id, MaxAmountAsByte, craft.quality), false, false, false, true))
                            ItemManager.dropItem(new SDG.Unturned.Item(craft.id, MaxAmountAsByte, craft.quality), player.transform.position, true, false, true);
                    }
                    else
                    {
                        count = 0;
                        if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(craft.id, Convert.ToByte(count), craft.quality), false, false, false, true))
                            ItemManager.dropItem(new SDG.Unturned.Item(craft.id, Convert.ToByte(count), craft.quality), player.transform.position, true, false, true);
                    }
            }
        }

        private void OnStorageRequest(CSteamID instigator, InteractableStorage storage, ref bool shouldAllow)
        {
            var p = PlayerTool.getPlayer(instigator);
            if (p == null) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform transform = RaycastHelper.GetBarricadeTransform(p, out data, out drop);
            if (transform == null) return;
            if (config.tables.Exists(x => x.id == drop.asset.id))
            {
                OpenCraftMenu(p);
                shouldAllow = false;
                return;
            }
            if (config.learnTables.Exists(x => x.id == drop.asset.id))
            {
                OpenLearnMenu(p);
                shouldAllow = true;
                return;
            }
        }

        private void OpenLearnMenu(Player p)
        {
            throw new NotImplementedException();
        }

        private void OnLean(PlayerAnimator animator)
        {
            Console.WriteLine("Try open UI Craft");
            if (animator.lean != 1) return;
            Console.WriteLine("Need Open Craft");
            OpenCraftMenu(animator.player);
        }

        private void OpenCraftMenu(Player p)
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
            }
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
            List<Craft> crafts = config.crafts.FindAll(x => x.type == type || type == craftType.all || (type == craftType.favourite && p.GetComponent<CraftComponent>().favorite.Contains(x.id))).FindAll(x => p.GetComponent<CraftComponent>().lastSearch == "" || ((ItemAsset)Assets.find(EAssetType.ITEM, x.id)).name.ToLower().Contains(p.GetComponent<CraftComponent>().lastSearch.ToLower()) && p.GetComponent<CraftComponent>().lastSearch != "");
            List<Craft> oldCrafts = p.GetComponent<CraftComponent>().crafts;
            SendTypeCraftUpdateButton(p, type);
            for (int i = crafts.Count(); i < oldCrafts.Count; i++)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString(), false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + p.GetComponent<CraftComponent>().selectedItem + "_tgr_unselect", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_information_window", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_needs_window", false);
            p.GetComponent<CraftComponent>().selectedItem = -1;
            p.GetComponent<CraftComponent>().selectedCount = 0;
            p.GetComponent<CraftComponent>().crafts = crafts;
            for (int i = 0; i < crafts.Count(); i++)
            {
                Craft craft = crafts[i];
                EffectManager.sendUIEffectImageURL(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i + "_image", IconHelper.GetIcon(craft.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                if (craft.isNeedToLearn && !p.GetComponent<CraftComponent>().learned.Contains(craft.needToLearn))
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "_tgr_disallow", true);
                else
                    EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString() + "_tgr_allow", true);
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + i.ToString(), true);
            }
        }

        private void SendTypeCraftUpdateButton(Player p, craftType type)
        {
            Console.WriteLine("Old Carft Type: " + p.GetComponent<CraftComponent>().type.ToString());
            Console.WriteLine("New Carft Type: " + type.ToString());
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_type_" + p.GetComponent<CraftComponent>().type.ToString() + "_off", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "menu_craft_type_" + type.ToString() + "_on", true);
            p.GetComponent<CraftComponent>().type = type;
        }

        public int GetLevelByTables(UnturnedPlayer UP)
        {
            List<Transform> result = new List<Transform>();
            BarricadeManager.getBarricadesInRadius(UP.Position, config.radiusTableWork, result);
            int level = 0;
            foreach (Transform t in result)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                CraftTable table = config.tables.Find(x => x.id == drop.asset.id);
                if (table == null) continue;
                if (table.level > level) level = table.level;
                if (level == 3) break;
            }
            return level;
        }

        public int GetLevelByTables(Player UP)
        {
            List<Transform> result = new List<Transform>();
            BarricadeManager.getBarricadesInRadius(UP.transform.position, config.radiusTableWork, result);
            int level = 0;
            foreach (Transform t in result)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                CraftTable table = config.tables.Find(x => x.id == drop.asset.id);
                if (table == null) continue;
                if (table.level > level) level = table.level;
                if (level == 3) break;
            }
            return level;
        }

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
            ///player.Player.movement.jum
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
            if (!CheckSelectCraftAllow(player, selectItem)) return;
            Console.WriteLine("Load Items - Craft allowed");
            SendUnactiveItem(player, craftComponent.selectedItem);
            Console.WriteLine("Load Items - Old item is unactive (Must played animation");
            SendActiveItem(player, selectItem);
            Console.WriteLine("Load Items - New item set active");
            Craft oldCraft = craftComponent.selectedItem == -1 ? null : craftComponent.crafts[craftComponent.selectedItem];
            Console.WriteLine("Load Items - Old craft get");
            Craft craft = craftComponent.crafts[selectItem];
            Console.WriteLine("Load Items - New craft get");
            ItemAsset item = ((ItemAsset)Assets.find(EAssetType.ITEM, craft.id));
            if (craftComponent.selectedItem >= 0)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + player.GetComponent<CraftComponent>().selectedItem + "_tgr_unselect", true);
            Console.WriteLine("Load Items - Old craft was off");
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + selectItem + "_tgr_select", true);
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
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_name", item.itemName);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_descr", item.itemDescription);
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_time_text", craft.seconds.ToString("0.0"));
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_add_text", craft.secondsAdditionalPerCount.ToString("0.0"));
            EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_icon", IconHelper.GetIcon(craft.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
            Console.WriteLine("Load Items - Get all information about item");
            bool isFavoriteOld = false;
            if (oldCraft != null) isFavoriteOld = craftComponent.favorite.Contains(oldCraft.id);
            if (craftComponent.favorite.Contains(craft.id) && !isFavoriteOld)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_fav", true);
            if (!craftComponent.favorite.Contains(craft.id) && isFavoriteOld)
                EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_button_unfav", true);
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
                Console.WriteLine("Load Items - Load visibility of needs");
            }
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_window", true);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_window", true);
            Console.WriteLine("Load Items - Opened all windows");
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
                                player.inventory.items[index].updateAmount(player.inventory.getIndex(index, itemJar.x, itemJar.y), itemJar.item.amount);
                            }
                            else
                            {
                                itemJar.item.amount -= Convert.ToByte(count);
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

        private void UpdateNeed(Player player, bool isNew)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            for (int i =0; i < craft.needs.Count(); i++)
            {
                Need need = craft.needs[i];
                if (isNew)
                {
                    ItemAsset item = ((ItemAsset)Assets.find(EAssetType.ITEM, need.id));
                    EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_" + i + "_amount_text", need.count.ToString());
                    if (item == null) continue;
                    EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_" + i + "_name_text", item.itemName);
                }
                EffectManager.sendUIEffectText(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_item_"+i+"_total_text", (need.count * craftComponent.selectedCount).ToString());
            }
        }

        private bool CheckSelectCraftAllow(Player player, int selectItem)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[selectItem];
            if (craft.isNeedToLearn && !craftComponent.learned.Contains(craft.needToLearn)) return false;
            return true;
        }

        private void SendUnactiveItem(Player player, int selectedItem) => EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_"+selectedItem+"_tgr_unselect", true);

        private void SendActiveItem(Player player, int selectItem) => EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + selectItem + "_tgr_select", true);

        internal void DropCraft(Player player, int selectItem)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
        }

        internal void TryStartCraft(Player player)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (player.GetComponent<CraftComponent>().selectedItem < 0) return;
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            Craft craft = craftComponent.crafts[craftComponent.selectedItem];
            if (craft.levelTableNeed > GetLevelByTables(player)) return;
            if (craft.isNeedToLearn && !craftComponent.learned.Contains(craft.needToLearn)) return;
            foreach (Need need in craft.needs)
                if (!isNeed(player, need, need.count * craftComponent.selectedCount)) return;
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
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_items_item_" + player.GetComponent<CraftComponent>().selectedItem + "_tgr_unselect", true);
            player.GetComponent<CraftComponent>().selectedItem = -1;
            player.GetComponent<CraftComponent>().selectedCount = 0;
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_needs_window", false);
            EffectManager.sendUIEffectVisibility(config.UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_craft_information_window", false);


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
    }
}
