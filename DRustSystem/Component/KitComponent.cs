using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Component
{
    public class KitComponent : UnturnedPlayerComponent
    {
        public int oldCountItems = 0;
        public List<PlayerKit> kits;

        protected override void Load()
        {
            this.oldCountItems = 0;
            this.kits = new List<PlayerKit>();
        }

        public class PlayerKit
        {
            public string kitID;
            public DateTime kitLastUse;
        }
    }
}
