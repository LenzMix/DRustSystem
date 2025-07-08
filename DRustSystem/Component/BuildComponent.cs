using DRustSystem.Modules.Craft;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Component
{
    internal class BuildComponent : UnturnedPlayerComponent
    {
        public bool isUI = false;
        public Transform transform = null;
        

        protected override void Load()
        {
            this.isUI = false;
            this.transform = null;
        }
    }
}
