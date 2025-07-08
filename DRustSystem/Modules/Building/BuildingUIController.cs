using DRustSystem.Component;
using SDG.Unturned;
using System;

namespace DRustSystem.Modules.Building
{
    public class BuildingUIController
    {
        internal void OnButton(Player player, string buttonName)
        {
            if (!player.GetComponent<BuildComponent>().isUI) return;
            if (buttonName == "build_exit_button" || buttonName == "upgrade_exit_button")
            {
                Plugin.Instance.buildingModule.CloseUI(player);
                return;
            }
            if (buttonName.Contains("build_") && buttonName.Contains("_button"))
            {
                string text = buttonName.Replace("build_", "").Replace("_button", "");
                Plugin.Instance.buildingModule.SelectBuildItem(player, text);
                Plugin.Instance.buildingModule.CloseUI(player);
            }
            if (buttonName.Contains("upgrade_") && buttonName.Contains("_button") && !buttonName.Contains("destroy"))
            {
                string text = buttonName.Replace("upgrade_", "").Replace("_button", "");
                Plugin.Instance.buildingModule.TryUpgrade(player, player.GetComponent<BuildComponent>().transform, Plugin.Instance.buildingModule.GetELevel(Plugin.Instance.buildingModule.GetUpgradeButtonInt(text)));
                Plugin.Instance.buildingModule.CloseUI(player);
            }
            if (buttonName.Contains("upgrade_") && buttonName.Contains("_button") && buttonName.Contains("destroy"))
            {
                string text = buttonName.Replace("upgrade_", "").Replace("_button", "");
                Plugin.Instance.buildingModule.TryDestroy(player, player.GetComponent<BuildComponent>().transform);
                Plugin.Instance.buildingModule.CloseUI(player);
            }
        }
    }
}