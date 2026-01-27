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
        public craftType type;
        public bool isLearnTableUI;
        public ushort lastItemLearnTableUI;
        public InteractableStorage LearnStorage;
        public Coroutine waitForClose;

        public ushort lastCraftedItem = ushort.MaxValue;
        public string lastCraftedItemName = string.Empty;
        public float fullSecond = 0;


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

            isLearnTableUI = false;
            lastItemLearnTableUI = 0;
            LearnStorage = null;
            waitForClose = null;

            lastCraftedItem = ushort.MaxValue;
            lastCraftedItemName = string.Empty;
            fullSecond = 0;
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
