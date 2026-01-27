
using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    internal class AmmoComponent : UnturnedPlayerComponent

    {
        public bool isUI;
        public List<AmmoCapsule> capsules;

        protected override void Load()
        {
            isUI = false;
            capsules = new List<AmmoCapsule>();
        }
    }

    public class AmmoCapsule
    {
        public int pos = 0;
        public ushort id;
        public int count;
    }
}
