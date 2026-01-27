using Rocket.API;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Building
{
        public class CommandDecay : IRocketCommand
        {
            public AllowedCaller AllowedCaller => AllowedCaller.Both;

            public string Name => "builddecay";

            public string Help => "Принудительно запускает гниение всех построек игрока";

            public string Syntax => "/builddecay";

            public List<string> Aliases => new List<string>();

            public List<string> Permissions => new List<string>() { "drust.decay" };

            public void Execute(IRocketPlayer caller, string[] command)
            {
                Plugin.Instance.buildingModule.TickUpkeepAndDecay();

                UnturnedChat.Say(caller, $"Гниение запущено для всех построек.");
            }
        }
}
