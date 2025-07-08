using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using SDG.Unturned;

namespace DRustSystem.Modules.Kits
{
    internal class KitUI
    {
        internal static void OnButton(Player player, string buttonName)
        {
            if (!player.GetComponent<UIComponent>().isUI) return;
            if (player.GetComponent<UIComponent>().mainMenuClass != UIComponent.EUIMenuClass.Kits) return;
            if (buttonName.Contains("kitItem_") && buttonName.Length <= 12)
            {
                int vault_id = Convert.ToInt32(buttonName.Replace("kitItem_", ""));
                Plugin.Instance.kitModule.GetKit(player, vault_id);
                return;
            }
        }
    }
}
