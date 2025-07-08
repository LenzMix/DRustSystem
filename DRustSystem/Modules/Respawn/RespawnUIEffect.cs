using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using Rocket.Unturned.Player;
using SDG.Unturned;

namespace DRustSystem.Modules.Respawn
{
    public class RespawnUIEffect
    {
        internal void OnUI(Player player, string buttonName)
        {
            if (!player.GetComponent<RespawnComponent>().isDeadUI) return;
            if (!player.life.isDead) return;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            if (buttonName == "dead_foot_spawn")
            {
                Plugin.Instance.respawnModule.RespawnPlayer(UP);
                return;
            }
            if (buttonName.Contains("dead_foot_house_"))
            {
                int spawnid = Convert.ToInt32(buttonName.Replace("dead_foot_house_", ""));
                if (spawnid >= UP.GetComponent<RespawnComponent>().availableBeds.Count) return;
                Plugin.Instance.respawnModule.RespawnHomePlayer(UP, UP.GetComponent<RespawnComponent>().availableBeds[spawnid]);
                return;
            }
            if (buttonName.Contains("spawn_button_"))
            {
                int i = Convert.ToInt32(buttonName.Replace("spawn_button_", "")) - 1;
                if (i >= UP.GetComponent<RespawnComponent>().availableBeds.Count) return;

                BedPosition bp = UP.GetComponent<RespawnComponent>().availableBeds[i];
                if (bp == null) return;

                Plugin.Instance.respawnModule.RespawnHomePlayer(UP, bp);
                return;
            }
            if (buttonName == "dead_head_report_window_button")
            {
                Plugin.Instance.respawnModule.SendReportMenu(UP);
                return;
            }
        }

        internal void OnUIText(Player player, string buttonName, string text)
        {
            if (!player.GetComponent<RespawnComponent>().isDeadUI) return;
            if (buttonName != "dead_head_report_window_input") return;
            player.GetComponent<RespawnComponent>().killerReportText = text;
        }
    }
}
