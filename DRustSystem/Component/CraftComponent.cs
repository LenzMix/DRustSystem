using DRustSystem.Modules.Craft;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Component
{
    internal class CraftComponent : UnturnedPlayerComponent
    {
        public string lastSearch;
        public string currentSearch;
        public List<Crafting> craftingNow;
        public List<Craft> crafts;
        public List<ushort> learned;
        public List<ushort> favorite;
        public int selectedCount;
        public int selectedItem;
        public int craftLevel;
        public ushort lastItemLearnUI;
        public craftType type;
        public bool isLearnUI;
        

        protected override void Load()
        {
            lastSearch = "";
            currentSearch = "";

            craftingNow = new List<Crafting>();
            learned = new List<ushort>();
            favorite = new List<ushort>();

            crafts = new List<Craft>();
            selectedCount = -1;
            selectedItem = -1;
            type = craftType.build;

            isLearnUI = false;
            lastItemLearnUI = 0;
        }

        public class Crafting
        {
            public ushort id;
            public int count;
            public int level;
            public float seconds;
        }
    }
}
