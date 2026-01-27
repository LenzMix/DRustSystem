using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    public class AmmoConfig
    {
        public ushort UIID;
        public short UIKey;
        public List<WeaponSetup> Weapons;
    }

    public class WeaponSetup
    {
        public ushort weaponID;
        public byte maxAmmo;
        public List<ushort> ammoItems;
    }
}
