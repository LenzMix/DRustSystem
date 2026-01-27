using Rocket.Unturned.Player;
using Rocket.Unturned;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    public class HandsLimiter // можете положить в ваш основной плагин
    {
        // Разрешаем брать в руки только из колонок X <= 1 (0-индексация)
        private const byte MAX_ALLOWED_X = 1;

        public HandsLimiter()
        {
            //U.Events.OnPlayerConnected += OnPlayerConnected;

            // уже онлайн?
            //foreach (var sp in Provider.clients)
            //    OnPlayerConnected(UnturnedPlayer.FromSteamPlayer(sp));
        }

        public void Shutdown()
        {
            //U.Events.OnPlayerConnected -= OnPlayerConnected;
        }

        private void OnPlayerConnected(UnturnedPlayer uplayer)
        {
            var p = uplayer.Player;
            if (p == null || p.equipment == null) return;

            uplayer.Player.equipment.onEquipRequested += OnEquipRequest;
        }

        private void OnEquipRequest(PlayerEquipment equipment, ItemJar jar, ItemAsset asset, ref bool shouldAllow)
        {
            if (jar.x > 1)
            {
                shouldAllow = false;
                return;
            }
        }
    }
}
