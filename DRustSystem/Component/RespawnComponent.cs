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
        public BedPosition currentBedPosition;
        public List<BedPosition> availableBeds;

        public bool isDeadUI;
        public string killerName;
        public string killerWeapon;
        public ulong killerSteamID;
        public float lifeTime;
        public DateTime lastRestart;

        public string killerReportText;

        public bool isBedUI;

        protected override void Load()
        {
            this.deadPosition = null;
            this.currentBedPosition = null;
            this.availableBeds = new List<BedPosition>();
            this.lastRestart = DateTime.Now;

            this.isDeadUI = false;
            this.killerName = string.Empty;
            this.killerWeapon = string.Empty;
            this.killerSteamID = 0;

            this.killerReportText = "";
            this.lifeTime = 0;

            this.isBedUI = false;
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
