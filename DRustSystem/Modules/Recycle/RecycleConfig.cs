using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Recycle
{
    public class RecycleConfig
    {
        public float recycleTime = 2f;
        public List<RecycleItem> recycleItems = new List<RecycleItem>();
        public List<OvenItem> ovenItems = new List<OvenItem>();
        public List<OvenGas> ovenGases = new List<OvenGas>();
        public List<OvenItem> nfzItems = new List<OvenItem>();
        public List<OvenGas> nfzGases = new List<OvenGas>();
        public List<RepairItem> repairItems = new List<RepairItem>();

        public ushort recycleEffect = 0;
        public ushort recycleEffectStop = 0;
        public ushort ovenEffect = 0;
        public ushort repairEffect = 0;
        public ushort nfzEffect = 0;

        public List<ushort> RecycleID = new List<ushort>();
        public List<ushort> RepairID = new List<ushort>();
        public List<ushort> OvenID = new List<ushort>();
        public List<ushort> NFZID = new List<ushort>();

        public ushort UIID;
        public short UIKey;

    }

    public class RecycleItem
    {
        public ushort id;
        public bool isAmountCheck;
        public bool isQualityCheck;
        public List<ItemInfo> getItems;
    }
    public class OvenItem
    {
        public ushort id;
        public bool isAmountCheck;
        public bool isQualityCheck;
        public float timePerReady;
        public List<ItemInfo> getItems;
    }
    public class OvenGas
    {
        public ushort id;
        public float timePerItem;
        public bool isAmountable;
        public List<ItemInfo> getItems;
    }

    public class ItemInfo
    {
        public ushort id;
        public bool isAmountable;
        public int amountInt;
        public byte quality;
        public byte[] state;
        public int chance;
    }

    public class RepairItem
    {
        public ushort id;
        public bool isQualityUse;
        public List<ItemInfo> getItems;
    }
}
