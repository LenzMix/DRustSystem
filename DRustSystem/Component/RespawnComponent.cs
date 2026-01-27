using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Modules.Respawn;
using Rocket.Unturned.Player;
using UnityEngine;
using static DRustSystem.Component.KitComponent;

namespace DRustSystem.Component
{
    internal class RespawnComponent : UnturnedPlayerComponent
    {
        public DeadPosition deadPosition;
        public List<BedPosition> availableBeds;

        public bool isDeadUI;
        public string killerName;
        public string killerWeapon;
        public ulong killerSteamID;
        public float lifeTime;
        public DateTime lastRestart;
        public Coroutine rutileLoader;

        public string killerReportText;
        public string bedName;

        public bool isBedUI;
        public uint currentBed;

        protected override void Load()
        {
            this.deadPosition = null;
            this.availableBeds = new List<BedPosition>();
            this.lastRestart = DateTime.Now;

            this.isDeadUI = false;
            this.killerName = string.Empty;
            this.killerWeapon = string.Empty;
            this.killerSteamID = 0;
            this.rutileLoader = null;

            this.killerReportText = "";
            this.bedName = "";
            this.lifeTime = 0;

            this.isBedUI = false;
            this.currentBed = uint.MaxValue;
        }
    }

    public class DeadPosition
    {
        public Vector3 deadPositon;
        public DateTime lastDeadTime;
        public int map_x;
        public int map_y;
    }
}
