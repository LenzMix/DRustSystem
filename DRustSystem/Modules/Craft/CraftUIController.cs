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
        }

        internal static void OnUI(Player player, string buttonName)
        {
            CraftComponent craftComponent = player.GetComponent<CraftComponent>();
            UIComponent uiComponent = player.GetComponent<UIComponent>();
            if (!uiComponent.isUI) return;
            if ((Plugin.Instance.Configuration.Instance.isVanilla && buttonName == "menu_head_inventory") || buttonName == "menu_head_craft")
                Plugin.Instance.craftModule.CloseUI(player);
            if (!Plugin.Instance.Configuration.Instance.isVanilla && buttonName == "menu_head_inventory")
            {
                Plugin.Instance.craftModule.CloseUI(player);
                player.inventory.openStorage(null);
            }
            if (uiComponent.mainMenuClass != UIComponent.EUIMenuClass.Craft) return;
            if (buttonName.Contains("menu_craft_type"))
            {
                craftType type = (craftType)Enum.Parse(typeof(craftType),buttonName.Replace("menu_craft_type_", ""));
                Plugin.Instance.craftModule.LoadType(player, type);
            }
            if (buttonName.Contains("menu_craft_items_item_"))
            {
                int selectItem = Convert.ToInt32(buttonName.Replace("menu_craft_items_item_", ""));
                Plugin.Instance.craftModule.LoadItem(player, selectItem);
            }
            if (buttonName.Contains("menu_craft_list_item_"))
            {
                int selectItem = Convert.ToInt32(buttonName.Replace("menu_craft_list_item_", ""));
                Plugin.Instance.craftModule.DropCraft(player, selectItem);
            }
            if (buttonName == "menu_craft_needs_start")
            {
                Plugin.Instance.craftModule.TryStartCraft(player);
            }
            if (buttonName == "menu_craft_needs_max")
            {
                Plugin.Instance.craftModule.TryMaxCraft(player);
            }
            if (buttonName == "menu_craft_needs_plus")
            {
                Plugin.Instance.craftModule.TryPlusCraft(player);
            }
            if (buttonName == "menu_craft_needs_max")
            {
                Plugin.Instance.craftModule.TryMinusCraft(player);
            }
        }
    }
}
