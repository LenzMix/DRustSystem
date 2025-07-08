using DRustSystem.Component;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Recycle
{
    public class RecycleUIEffect
    {
        internal void OnUI(Player player, string buttonName)
        {
            if (!player.GetComponent<RecycleComponent>().isStoring) return;
            if (buttonName == "recycle_on")
            {
                Plugin.Instance.recycleModule.OnONButton(player);
            }
            if (buttonName == "recycle_off")
            {
                Plugin.Instance.recycleModule.OnOFFButton(player);
            }
        }
    }
}
