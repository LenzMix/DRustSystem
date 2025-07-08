using DRustSystem.Modules.Craft;
using System.Collections.Generic;

namespace DRustSystem.Modules.Building
{
    public class BuildingConfig
    {
        public ushort BuildUIID = 0;
        public ushort UpgradeUIID = 0;
        public short IDKey = 0;
        public List<ushort> shelfs = new List<ushort>();
        public float sheldRadius = 50f;

        public List<ushort> repairTools = new List<ushort>();
        public List<ushort> upgradeTools = new List<ushort>();

        public List<BuildClass> buildClasses = new List<BuildClass>();
        public List<BuildItem> structureItems = new List<BuildItem>();
        public List<BuildItem> barricadeItems = new List<BuildItem>();
    }

    public class BuildItem
    {
        public string Name;
        public string Description;
        public EBuildLevel buildLevel;
        public ushort id;
        public List<Need> needs;
        public List<Need> costPer10minutes;
        public float repairPerUse;
        public List<Need> costPerFix;
        public float damagePerTenMinute;
        public float destroyMultipe;
    }

    public class BuildClass
    {
        public string Name;
        public string Description;
        public string UIButton;
        public List<ushort> buildabable;
    }

    public enum EBuildLevel
    {
        basic = 0,
        wood = 1,
        stone = 2,
        metal = 3,
        mvk = 4
    }
}