using DRustSystem.Modules.Locker;
using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Component
{
    public class LockerComponent : UnturnedPlayerComponent
    {
        public bool isUI;
        public bool isCodeLock;
        public bool isChangeCode;
        public uint instanceID;
        public string code;

        protected override void Load()
        {
            isUI = false;
            isChangeCode = false;
            isCodeLock = false;
            instanceID = uint.MaxValue;
            code = string.Empty;
        }
    }
}
