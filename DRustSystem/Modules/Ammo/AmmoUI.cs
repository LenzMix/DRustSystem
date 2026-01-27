using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    internal static class AmmoUI
    {
        internal static void OnButton(Player player, string buttonName)
        {
            if (!player.GetComponent<AmmoComponent>().isUI) return;
            if (buttonName.Contains("cirlce_ammo_"))
            {
                if (!int.TryParse(buttonName.Replace("cirlce_ammo_", "").Replace("_button", ""), out int selectItem)) return;
                Plugin.Instance.ammoModule.ReloadWeapon(player, selectItem);
                return;
            }
            if (buttonName == "cirlce_exit_button")
            {
                Plugin.Instance.ammoModule.CloseReload(player);
                return;
            }
        }
    }
}
