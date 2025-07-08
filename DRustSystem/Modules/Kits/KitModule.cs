using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using Rocket.API;
using Rocket.Core;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using UnityEngine;
using static DRustSystem.Component.KitComponent;
using static DRustSystem.Component.UIComponent;

namespace DRustSystem.Modules.Kits
{
    public class KitModule
    {
        public KitConfig config = null;
        public Coroutine coroutine = null;

        public KitModule()
        {
            config = XMLBaseStorage.LoadKits();
            Rocket.Unturned.U.Events.OnPlayerConnected += OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected += OnDisconnect;
            EffectManager.onEffectButtonClicked += KitUI.OnButton;
            coroutine = Plugin.Instance.StartCoroutine(UIUpdater());
            Rocket.Core.Logging.Logger.Log("Kits Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            XMLBaseStorage.SaveKits(config);
            config = null;
            Rocket.Unturned.U.Events.OnPlayerConnected -= OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= OnDisconnect;
            EffectManager.onEffectButtonClicked -= KitUI.OnButton;
            Plugin.Instance.StopCoroutine(coroutine);
            coroutine = null;
            Rocket.Core.Logging.Logger.Log("Kits Subsystem unloaded", ConsoleColor.Blue);
        }

        public IEnumerator UIUpdater()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    UnturnedPlayer UP = UnturnedPlayer.FromSteamPlayer(sp);
                    if (!sp.player.GetComponent<UIComponent>().isUI || sp.player.GetComponent<UIComponent>().mainMenuClass != EUIMenuClass.Kits) continue;
                    List<KitPack> packs = config.Packs;
                    int l = -1;
                    foreach (KitPack pack in packs)
                    {
                        l++;
                        bool isKitAvailable = false;
                        bool isKitCooldown = false;
                        float kitCooldown = 0f;
                        PlayerKit kit = UP.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID);
                        if (UP.HasPermission(pack.permissionName))
                            isKitAvailable = true;
                        if (kit != null)
                        {
                            if (kit.kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) > DateTime.Now)
                            {
                                kitCooldown = Convert.ToSingle((UP.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID).kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) - DateTime.Now).TotalSeconds);
                                isKitCooldown = true;
                            }
                        }
                        EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_" + l, true);
                        if (isKitCooldown)
                        {
                            EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_info_" + l, GetTime(kitCooldown));
                            continue;
                        }
                        EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_block_" + l, false);
                        EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_info_" + l, "Получить");
                    }
                }
                yield return new WaitForSeconds(1f);
            }
        }

        private void OnConnect(UnturnedPlayer player)
        {
            Task.Run(() => Plugin.Instance.DatabaseStorage.GetKitsAsync(player.CSteamID.m_SteamID));
        }

        internal void OnConnectFinish(ulong playerid, List<PlayerKit> kits) => UnturnedPlayer.FromCSteamID(new Steamworks.CSteamID(playerid)).GetComponent<KitComponent>().kits = kits;

        private void OnDisconnect(UnturnedPlayer player)
        {
            Task.Run(() => Plugin.Instance.DatabaseStorage.SaveKits(player.CSteamID.m_SteamID, player.GetComponent<KitComponent>().kits));
        }

        public void LoadKitUI(Player player)
        {
            player.GetComponent<UIComponent>().LoadUI(EUIMenuClass.Kits);
            LoadKitsList(player);
        }

        private void LoadKitsList(Player player)
        {
            List<KitPack> packs = config.Packs;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            for (int i = player.GetComponent<KitComponent>().oldCountItems; i <= packs.Count; i++)
                EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_" + i, false);
            int l = -1;
            foreach (KitPack pack in packs)
            {
                l++;
                bool isKitAvailable = false;
                bool isKitCooldown = false;
                float kitCooldown = 0f;
                PlayerKit kit = player.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID);
                if (UP.HasPermission(pack.permissionName)) 
                    isKitAvailable = true;
                if (kit != null)
                {
                    if (kit.kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) > DateTime.Now)
                    {
                        kitCooldown = Convert.ToSingle((player.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID).kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) - DateTime.Now).TotalSeconds);
                        isKitCooldown = true;
                    }
                }
                EffectManager.sendUIEffectImageURL(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_image_" + l, pack.kitImage);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_name_" + l, pack.kitName);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_descr_" + l, pack.kitDescription);
                EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_" + l, true);
                if (!isKitAvailable)
                {
                    EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_info_" + l, "Недоступно");
                    EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_block_" + l, true);
                    continue;
                }
                if (isKitCooldown)
                {
                    EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_info_" + l, GetTime(kitCooldown));
                    EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_block_" + l, true);
                    continue;
                }
                EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_block_" + l, false);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(UP.CSteamID), true, "kitItem_info_" + l, "Получить");
            }
        }

        private string GetTime(float craftSeconds)
        {
            return ((int)craftSeconds / 3600).ToString("00") + ":" + (((int)craftSeconds % 3600) / 60).ToString("00") + ":" + ((int)craftSeconds % 60).ToString("00");
        }

        internal void GetKit(Player player, int i)
        {
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            if (config.Packs.Count <= i) return;
            KitPack pack = config.Packs[i];
            bool isKitAvailable = false;
            bool isKitCooldown = false;
            float kitCooldown = 0f;
            PlayerKit kit = player.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID);
            if (UP.HasPermission(pack.permissionName))
                isKitAvailable = true;
            if (kit != null)
            {
                if (kit.kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) > DateTime.Now)
                {
                    kitCooldown = Convert.ToSingle((player.GetComponent<KitComponent>().kits.Find(x => x.kitID == pack.kitID).kitLastUse.AddSeconds(Convert.ToSingle(pack.cooldownTimer)) - DateTime.Now).TotalSeconds);
                    isKitCooldown = true;
                }
            }
            if (!isKitAvailable)
            {
                player.GetComponent<UIComponent>().CloseUI();
                ChatManager.serverSendMessage("Данный набор вам недоступен!", Color.yellow, null, UP.SteamPlayer(), EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
                return;
            }
            if (isKitCooldown)
            {
                player.GetComponent<UIComponent>().CloseUI();
                ChatManager.serverSendMessage("Данный набор будет доступен через " + GetTime(kitCooldown), Color.yellow, null, UP.SteamPlayer(), EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
                return;
            }
            KitComponent kc = player.GetComponent<KitComponent>();
            player.GetComponent<UIComponent>().CloseUI();

            List<KitItem> items = pack.items;
            foreach (KitItem item in items)
                if(!player.inventory.tryAddItemAuto(new Item(item.itemID, item.amount == null ? (byte)100 : (byte)item.amount, item.quality == null ? (byte)100 : (byte)item.quality, item.state), true, true, true, false))
                    ItemManager.dropItem(new Item(item.itemID, item.amount == null ? (byte)100 : (byte)item.amount, item.quality == null ? (byte)100 : (byte)item.quality, item.state), UP.Position, true, true, true);

            ChatManager.serverSendMessage("Вы получили набор. Новый будет доступен через: " + GetTime(pack.cooldownTimer), Color.yellow, null, UP.SteamPlayer(), EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
            if (kc.kits.Exists(x => x.kitID == pack.kitID))
                kc.kits.Find(x => x.kitID == pack.kitID).kitLastUse = DateTime.Now;
            else
            {
                kc.kits.Add(new PlayerKit { 
                    kitID = pack.kitID,
                    kitLastUse = DateTime.Now
                });
            }
            Task.Run(() => Plugin.Instance.DatabaseStorage.SaveKits(UP.CSteamID.m_SteamID, player.GetComponent<KitComponent>().kits));
        }
    }

    public class KitPack
    {
        public string kitID;
        public string kitName;
        public string kitImage;
        public string kitDescription;
        public string kitLink;
        public float cooldownTimer;
        public string permissionName;
        public List<KitItem> items;
    }

    public class KitItem
    {
        public ushort itemID;
        public byte? amount;
        public byte? quality;
        public byte[] state;
        public int count;
    }

    public class KitConfig
    {
        public ushort ID;
        public short IDKey;
        public List<KitPack> Packs;
    }
}
