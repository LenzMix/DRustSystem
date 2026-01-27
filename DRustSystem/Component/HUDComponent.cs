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
    internal class HUDComponent : UnturnedPlayerComponent
    {
        public bool isShowHUD;

        public bool isShowInteract;
        public Transform InteractTransform;

        public ProgressBar health;
        public ProgressBar food;
        public ProgressBar water;

        public List<HotKeySimple> hotkeys;

        public ProgressBar damageItem;
        public uint? damageBarricade;
        public uint? damageStructure;

        public byte radiation;
        public byte oxy;
        public bool isSave;
        public int wet;
        public DateTime wetLowDateTime;
        public int cold;
        public int lastEquippedID = 0;
        public DateTime coldLowDateTime;
        public DateTime damageLowDateTime;
        public EPlayerTemperature temperature;

        public string LookUse = "";
        public Vector3 LookPosition;
        public bool LookIsShow = false;
        public string damageTextCount;

        protected override void Load()
        {
            this.LookIsShow = false;
            this.LookPosition = Vector3.zero;
            this.LookUse = "";

            this.isShowInteract = false;
            this.InteractTransform = null;

            this.radiation = 0;
            this.oxy = 100;
            this.isSave = false;
            this.wet = 0;
            this.wetLowDateTime = DateTime.Now;
            this.cold = 0;
            this.lastEquippedID = 0;
            this.coldLowDateTime = DateTime.Now;
            this.damageLowDateTime = DateTime.Now;

            this.isShowHUD = false;
            this.health = new ProgressBar("hud_main_health_bar", Plugin.Instance.Configuration.Instance.HUDKey, (byte)100);
            this.food = new ProgressBar("hud_main_food_bar", Plugin.Instance.Configuration.Instance.HUDKey, (byte)100);
            this.water = new ProgressBar("hud_main_water_bar", Plugin.Instance.Configuration.Instance.HUDKey, (byte)100);
            this.damageItem = new ProgressBar("hud_damage_bar", Plugin.Instance.Configuration.Instance.HUDKey, (byte)100);
            this.temperature = EPlayerTemperature.NONE;
            this.damageTextCount = "";
            

            this.damageStructure = null;
            this.damageBarricade = null;

            this.hotkeys = new List<HotKeySimple>
            {
                new HotKeySimple
                {
                    hk_id = 0,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_1_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = true
                },
                new HotKeySimple
                {
                    hk_id = 1,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_2_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = true
                },
                new HotKeySimple
                {
                    hk_id = 2,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_3_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = false
                },
                new HotKeySimple
                {
                    hk_id = 3,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_4_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = true
                },
                new HotKeySimple
                {
                    hk_id = 4,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_5_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = true
                },
                new HotKeySimple
                {
                    hk_id = 5,
                    id = 0,
                    amount = "",
                    imagelink = "",
                    quality = new ProgressBar("hud_hotkey_6_bar", Plugin.Instance.hudModule.UIKey, (byte)100),
                    isWaitForEdit = true
                }
            };
        }
    }

    public class HotKeySimple
    {
        public int hk_id = 0;
        public ushort id = 0;
        public ProgressBar quality = null;
        public string amount = "";
        public string imagelink = "";
        public bool isWaitForEdit = false;
    }

    public class ProgressBar
    {
        private readonly string _barName;
        private readonly short _key;
        private readonly byte _max;
        private byte _previous;
        public byte _current;
        private List<string> previousHUD = new List<string>();

        internal ProgressBar(string barName, short key, byte max)
        {
            this._barName = barName;
            this._key = key;
            this._max = max;
        }

        public override sealed string ToString()
        {
            return string.Format("{0}_{1}", (object)this._barName, (object)this._current);
        }

        internal void ChangeCount(Player player, byte newCount)
        {
            this._previous = this._current;
            this._current = (byte)Mathf.Clamp((int)newCount, 0, (int)this._max);
            if (_previous == _current) return;
            ITransportConnection transportConnection = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            if (this.previousHUD != null && this.previousHUD.Count > 0)
            {
                foreach (string childNameOrPath in this.previousHUD)
                    EffectManager.sendUIEffectVisibility(this._key, transportConnection, false, childNameOrPath, false);
            }
            this.previousHUD = new List<string>();
            this.previousHUD.Add(this.ToString());
            EffectManager.sendUIEffectVisibility(this._key, transportConnection, false, this.ToString(), true);
            EffectManager.sendUIEffectText(this._key, transportConnection, false, this._barName + "_count", newCount.ToString() + "%");
        }
    }
}
