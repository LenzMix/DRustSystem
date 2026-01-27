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
        public Coroutine waitForClose;
        public InteractableStorage storage;

        public bool isShelfOpened = false;
        public uint storageInstanceID = uint.MaxValue;
        

        protected override void Load()
        {
            this.isUI = false;
            this.transform = null;
            this.waitForClose = null;
            this.storage = null;
        }
    }
}
