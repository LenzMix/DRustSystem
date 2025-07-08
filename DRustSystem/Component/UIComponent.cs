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
            throw new NotImplementedException();
        }

        internal void LoadUI(EUIMenuClass className)
        {
            throw new NotImplementedException();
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
