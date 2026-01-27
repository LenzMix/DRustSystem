using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Craft
{
    public class CraftConfig
    {
        public ushort UIID = 0;
        public short UIKey = 0;

        public List<CraftTable> tables = new List<CraftTable>();
        public List<CraftTable> learnTables = new List<CraftTable>();
        public float radiusTableWork;
        public List<Craft> crafts = new List<Craft>();
        public List<Learn> learns = new List<Learn>();
        public float multipleWithoutTable = 0.1f;
    }

    public class Learn
    {
        public ushort id;
        public ushort learnedId;
        public bool isWorkbench;
        public bool isDestroyOnLearn;
        public List<Need> needs;
    }

    public class CraftTable
    {
        public ushort level = 0;
        public ushort id = 0;
    }

    public class Craft
    {
        public craftType type;
        public ushort id;
        public byte amount;
        public byte quality;
        public int MaxAmountItems;
        public bool isAmountable;
        public List<Need> needs;
        public int levelTableNeed;
        public float seconds;
        public float secondsAdditionalPerCount;
        public bool isNeedToLearn;
        public ushort needToLearn;
    }

    public class Need
    {
        public ushort id;
        public int count;
        public bool isAmountable;
    }

    public enum craftType
    {
        all,
        favourite,
        build,
        items,
        resources,
        clothes,
        tools,
        medic,
        weapon,
        ammo,
        traps,
        electrical,
        fun,
        other
    }
}
