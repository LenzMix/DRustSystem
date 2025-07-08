using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Component
{
    public class RecycleComponent : UnturnedPlayerComponent
    {
        public bool isStoring;
        public ushort currentID;
        protected override void Load()
        {
            isStoring = false;
            currentID = 0;
        }
    }
}
