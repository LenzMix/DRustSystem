using Rocket.Unturned.Player;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Component
{
    public class PlayerComponent : UnturnedPlayerComponent
    {
        public DateTime lastJump;
        public long level;
        public long exp;
        public bool wasGrounded = true;            // предыдущее состояние "на земле"
        public bool jumpCooldownPending = false;   // ждём приземления, чтобы начать КД
        public DateTime jumpCooldownUntil = DateTime.MinValue; // активный КД до...
        public long money;
        public DateTime firstJoin;
        public bool isDead;
        public bool isAdminMode;

        public bool isInventoryUI;
        public EStackSet stack;
        public byte countItem;

        protected override void Load()
        {
            lastJump = DateTime.Now;
            level = 0;
            exp = 0;
            money = 0;
            firstJoin = DateTime.Now;
            isDead = false;
            isAdminMode = false;
            jumpCooldownUntil = DateTime.MinValue;

            isInventoryUI = false;
            stack = new EStackSet();
            countItem = 1;
        }
    }
    
    public enum EStackSet
    {
        all,
        half,
        count
    }
}
