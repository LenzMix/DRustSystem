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
            if (player.GetComponent<RespawnComponent>().isDeadUI)
            {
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

                    BedPosition bp = UP.GetComponent<RespawnComponent>().availableBeds[spawnid];
                    if (bp == null) return;

                    Plugin.Instance.respawnModule.RespawnHomePlayer(UP, bp);
                    return;
                }
                if (buttonName.Contains("spawn_button_"))
                {
                    int i = Convert.ToInt32(buttonName.Replace("spawn_button_", ""));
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
            if (player.GetComponent<RespawnComponent>().isBedUI)
            {
                Console.WriteLine("Bed UI - Button Clicked");
                if (player.GetComponent<RespawnComponent>().currentBed == uint.MaxValue) return;
                UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
                Console.WriteLine("Bed UI - Start seeker");
                if (buttonName == "cirlce_exit_button")
                {
                    Console.WriteLine("Bed UI - Закрыть кровать");
                    Plugin.Instance.respawnModule.CloseBedMenu(UP);
                    return;
                }
                if (buttonName == "cirlce_rename_button")
                {
                    Console.WriteLine("Bed UI - Rename");
                    Plugin.Instance.respawnModule.OpenRename(UP);
                    return;
                }
                if (buttonName == "bed_renaming_ok")
                {
                    Console.WriteLine("Bed UI - All okey");
                    Plugin.Instance.respawnModule.StartRename(UP);
                    return;
                }
                if (buttonName == "bed_renaming_close")
                {
                    Console.WriteLine("Bed UI - Close");
                    Plugin.Instance.respawnModule.CloseRename(UP);
                    return;
                }
            }
        }

        internal void OnUIText(Player player, string buttonName, string text)
        {
            if (player.GetComponent<RespawnComponent>().isDeadUI)
            {
                if (buttonName != "dead_head_report_window_input") return;
                player.GetComponent<RespawnComponent>().killerReportText = text;
            }
            if (player.GetComponent<RespawnComponent>().isBedUI)
            {
                if (buttonName != "bed_renaming_input") return;
                player.GetComponent<RespawnComponent>().bedName = text;
            }
        }
    }
}
