using DRustSystem.Component;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Craft
{
    public class CraftUIController
    {
        internal static void OnText(Player player, string buttonName, string text)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            UIComponent uiComponent = player.GetComponent<UIComponent>();
            if (!uiComponent.isUI) return;
            if (buttonName == "menu_craft_search_input")
            {
                craftComponent.currentSearch = text;
            }
            if (buttonName == "menu_craft_needs_count_if" && buttonName == "menu_craft_needs_count_if Input Caret" && buttonName == "menu_craft_needs_count_if_text")
            {
                int i = Convert.ToInt32(text);
                if (craftComponent.selectedItem >= craftComponent.crafts.Count) return;
                Craft craft = craftComponent.crafts[craftComponent.selectedItem];
                if (craft == null) return;
                if (i > craft.MaxAmountItems) i = craft.MaxAmountItems;
                if (i < 1) i = 1;
                craftComponent.selectedCount = Convert.ToInt32(text);
                Plugin.Instance.craftModule.UpdateNeed(player, true);
            }
        }

        internal static void OnUI(Player player, string buttonName)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            UIComponent uiComponent = player.GetComponent<UIComponent>();
            if (buttonName == "menu_main_background" || buttonName == "menu_head_inventory")
            {
                Plugin.Instance.craftModule.CloseUI(player);
            }
            if (buttonName == "menu_head_kits")
            {
                if (Plugin.Instance.Configuration.Instance.isVanilla) Plugin.Instance.craftModule.CloseUI(player);
                else Plugin.Instance.kitModule.LoadKitUI(player);
            }
            if (buttonName == "menu_kits_current")
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.kitModule.config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_news_primary", true);
            }
            if (buttonName == "menu_kits_tarkov")
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.kitModule.config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_news_primary", false);
            }
            if (buttonName == "menu_head_kits")
            {
                if (Plugin.Instance.Configuration.Instance.isVanilla) Plugin.Instance.craftModule.CloseUI(player);
                else
                {
                    Plugin.Instance.kitModule.LoadKitUI(player);
                    EffectManager.sendUIEffectVisibility(Plugin.Instance.kitModule.config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_head_kits_trg", true);
                }
            }
            if (buttonName == "menu_head_craft")
            {
                if (Plugin.Instance.Configuration.Instance.isVanilla) Plugin.Instance.craftModule.CloseUI(player);
                else
                {
                    Plugin.Instance.craftModule.OpenCraftMenu(player);
                    EffectManager.sendUIEffectVisibility(Plugin.Instance.kitModule.config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "menu_head_kits_trg", true);
                }
            }
            if (craftComponent.LearnStorage != null)
            {
                if (buttonName == "storage_activate")
                {
                    Plugin.Instance.craftModule.TryLearnTable(player);
                    return;
                }
            }
            if (craftComponent.isLearnTableUI)
            {
                if (buttonName.Contains("learn_btn_"))
                {
                    if (!ushort.TryParse(buttonName.Replace("learn_btn_", ""), out ushort id)) return;
                    Plugin.Instance.craftModule.WorkBenchSelect(player, id);
                    return;
                }
                if (buttonName == "learn_window_exit")
                {
                    Plugin.Instance.craftModule.WorkBenchClose(player);
                    return;
                }
                if (buttonName == "learn_window_start")
                {
                    Plugin.Instance.craftModule.WorkBenchLearn(player);
                    return;
                }
            }
            if (!uiComponent.isUI) return;
            if ((Plugin.Instance.Configuration.Instance.isVanilla && buttonName == "menu_head_inventory") || buttonName == "menu_head_craft")
                Plugin.Instance.craftModule.CloseUI(player);
            if (uiComponent.mainMenuClass == UIComponent.EUIMenuClass.Craft)
            {
                if (buttonName.Contains("menu_craft_information_button"))
                {
                    Plugin.Instance.craftModule.UpdateFavorite(player);
                    return;
                }
                if (buttonName.Contains("menu_craft_type"))
                {
                    craftType type = (craftType)Enum.Parse(typeof(craftType), buttonName.Replace("menu_craft_type_", ""));
                    Plugin.Instance.craftModule.LoadType(player, type);
                    return;
                }
                if (buttonName.Contains("menu_craft_items_item_"))
                {
                    if (!int.TryParse(buttonName.Replace("menu_craft_items_item_", ""), out int selectItem)) return;
                    Plugin.Instance.craftModule.LoadItem(player, selectItem);
                    return;
                }
                if (buttonName.Contains("menu_craft_list_item_"))
                {
                    if (!int.TryParse(buttonName.Replace("menu_craft_list_item_", "").Replace("_stop", ""), out int selectItem)) return;
                    Plugin.Instance.craftModule.DropCraft(player, selectItem);
                    return;
                }
                if (buttonName == "menu_craft_needs_start")
                {
                    Plugin.Instance.craftModule.TryStartCraft(player);
                    return;
                }
                if (buttonName == "menu_craft_needs_max")
                {
                    Plugin.Instance.craftModule.TryMaxCraft(player);
                    return;
                }
                if (buttonName == "menu_craft_needs_plus")
                {
                    Plugin.Instance.craftModule.TryPlusCraft(player);
                    return;
                }
                if (buttonName == "menu_craft_needs_minus")
                {
                    Plugin.Instance.craftModule.TryMinusCraft(player);
                    return;
                }
            }
        }
    }
}
