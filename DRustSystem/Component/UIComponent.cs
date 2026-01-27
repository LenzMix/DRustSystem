using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Component
{
    internal class UIComponent : UnturnedPlayerComponent
    {
        public bool isUI;
        public EUIMenuClass mainMenuClass;

        protected override void Load()
        {
            this.isUI = false;
            this.mainMenuClass = EUIMenuClass.None;
        }

        internal void CloseUI()
        {
            this.isUI = false;
            this.mainMenuClass = EUIMenuClass.None;
        }

        public enum EUIMenuClass
        {
            None,
            Kits,
            Craft,
            Player,
            Statistic
        }
    }
}
