using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Respawn
{
    public class RespawnConfig
    {
        public ushort RespawnUI;
        public short RespawnUIKey;

        public ushort BedUI;
        public short BedUIKey;

        public float minRadius;
        public int maxHouseCount;

        public List<RespawnRule> respawnRules;

        public string mapImageURL = "Ссылка на карту";
        public int maxSectors = 10000;
        public float minY = -10000f;
        public float maxY = 10000f;
        public float minX = -10000f;
        public float maxX = 10000f;
    }

    public class RespawnRule
    {
        public string permission = "respawn.standart";
        public float reloadSeconds = 600;
        public float teleportSeconds = 5f;
        public byte startHealth = 20;
        public byte startFood = 20;
        public byte startWater = 20;
        public byte startVirus = 20;
        public List<ushort> items = new List<ushort>();
        public int itemsPriority = 1;
        public byte inventory_x;
        public byte inventory_y;
    }
}
