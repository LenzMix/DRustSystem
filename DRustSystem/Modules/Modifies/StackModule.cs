using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Kits;
using Rocket.Core.Assets;
using Rocket.Unturned.Enumerations;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using UnityEngine;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Modifies
{
    public class StackModule
    {
        public KitConfig config = null;
        public Coroutine coroutine = null;

        public StackModule()
        {
            Rocket.Unturned.U.Events.OnPlayerConnected += OnConnect;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGestureOpen;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGestureClose;


            //UnturnedPlayerEvents.OnPlayerInventoryAdded += OnAddStack;

            //Rocket.Unturned.U.Events.OnPlayerDisconnected += OnDisconnect;
            Rocket.Core.Logging.Logger.Log("Stacks Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            Rocket.Unturned.U.Events.OnPlayerConnected -= OnConnect;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGestureOpen;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGestureClose;
            //Rocket.Unturned.U.Events.OnPlayerDisconnected -= OnDisconnect;
            Rocket.Core.Logging.Logger.Log("Stacks Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnGestureOpen(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.InventoryOpen) return;
            LoadStackUI(player);
        }

        private void OnGestureClose(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture != UnturnedPlayerEvents.PlayerGesture.InventoryClose) return;
            CloseStackUI(player);
        }

        private void CloseStackUI(UnturnedPlayer player)
        {
            EffectManager.askEffectClearByID(Plugin.Instance.Configuration.Instance.StackID, Provider.findTransportConnection(player.CSteamID));
            if (Plugin.Instance.recycleModule != null) Plugin.Instance.recycleModule.CloseStoreUI(player.Player);
            PlayerComponent component = player.GetComponent<PlayerComponent>();
            component.isInventoryUI = false;
            component.stack = EStackSet.all;
            component.countItem = 1;
        }

        private void LoadStackUI(UnturnedPlayer player)
        {
            PlayerComponent component = player.GetComponent<PlayerComponent>();
            component.isInventoryUI = true;
            component.stack = EStackSet.all;
            component.countItem = 1;
            EffectManager.sendUIEffect(Plugin.Instance.Configuration.Instance.StackID, Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true);
            EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_all_tgr_on", true);
            if (Plugin.Instance.recycleModule != null) Plugin.Instance.recycleModule.OpenStoreUI(player.Player);
        }

        private void ChangeStack(UnturnedPlayer player, EStackSet stack)
        {
            PlayerComponent component = player.GetComponent<PlayerComponent>();
            if (stack == component.stack) return;
            if (component.stack == EStackSet.all)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_all_tgr_off", true);
            if (component.stack == EStackSet.half)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_half_tgr_off", true);
            if (component.stack == EStackSet.count)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_count_tgr_off", true);
            if (stack == EStackSet.all)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_all_tgr_on", true);
            if (stack == EStackSet.half)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_half_tgr_on", true);
            if (stack == EStackSet.count)
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, Provider.findTransportConnection(player.CSteamID), true, "stacks_button_count_tgr_on", true);
            component.stack = stack;
        }

        private void OnConnect(UnturnedPlayer player)
        {
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowCenterDot, false);

            player.Inventory.onInventoryAdded += OnInventoryAdd;
            player.Inventory.onInventoryRemoved += OnInventoryRemove;
            player.Inventory.onInventoryStateUpdated += OnInventoryState;
            HotkeysLoad();

            void HotkeysLoad()
            {
                for (int i = 0; i < 6;  i++)
                {
                    byte page = i <= 1 ? Convert.ToByte(i) : Convert.ToByte(2);
                    if (page < 2)
                    {
                        if (player.Inventory.items[i].items.Count() <= 0) continue;
                        ItemJar jar = player.Inventory.items[2].items[0];
                        if (jar == null) continue;
                        HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == i);
                        //Console.WriteLine("OnItemAdd - Select HotKey " + hotKey.hk_id);
                        hotKey.page = page;
                        hotKey.id = jar.item.id;
                        hotKey.x = jar.x;
                        hotKey.y = jar.y;
                        hotKey.isWaitForEdit = true;
                    }
                    if (page == 2)
                    {
                        ItemJar jar = player.Inventory.items[2].items.Find(x => (x.x == (i - 2) * 2 || x.x == (i - 2) * 2 + 1) && x.y <= 1);
                        if (jar == null) continue;
                        HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == i);
                        if (hotKey == null) return;
                        ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, jar.item.id);
                        //Console.WriteLine("OnItemAdd - Select HotKey " + hotKey.hk_id);
                        hotKey.page = page;
                        hotKey.id = jar.item.id;
                        hotKey.x = jar.x;
                        hotKey.y = jar.y;
                        hotKey.isWaitForEdit = true;
                        player.Player.equipment.ServerBindItemHotkey(Convert.ToByte(hotKey.hk_id - 2), asset, 2, jar.x, jar.y);
                    }
                }
                Plugin.Instance.hudModule.OnHotkeyUpdate(player.Player, true);
            }

            void OnInventoryRemove(byte page, byte index, ItemJar jar)
            {
                //Console.WriteLine("OnItemRemove x" + jar.x + " y" + jar.y + " page" + page + " index" + index);
                if (page > 2) return;
                if (player.Inventory.isStoring) return;
                //Console.WriteLine("OnItemRemove - No stiring");
                HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.page ==page && x.x == jar.x && x.y == jar.y);
                if (hotKey == null) return;
                //Console.WriteLine("OnItemRemove - Hotkey " + hotKey.hk_id);
                bool shouldAllow = true;
                if (player.GetComponent<HUDComponent>().lastEquippedID == hotKey.hk_id + 1) Plugin.Instance.hudModule.OnDequip(player.Player.equipment, ref shouldAllow);
                hotKey.page = byte.MaxValue;
                hotKey.x = byte.MaxValue;
                hotKey.y = byte.MaxValue;
                hotKey.id = 0;
                hotKey.isWaitForEdit = true;
                Plugin.Instance.hudModule.OnHotkeyUpdate(player.Player, false);
            }

            void OnInventoryAdd(byte page, byte index, ItemJar jar)
            {
                //Console.WriteLine("OnItemAdd x" + jar.x + " y" + jar.y + " page" + page + " index" + index);
                if (player.Player.inventory.isStoring) return;
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, jar.item.id);
                EItemType type = asset.type;
                if (page < 2)
                {
                    HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == page);
                    //Console.WriteLine("OnItemAdd - Select HotKey " + hotKey.hk_id);
                    hotKey.page = page;
                    hotKey.id = jar.item.id;
                    hotKey.x = jar.x;
                    hotKey.y = jar.y;
                    hotKey.isWaitForEdit = true;
                }
                if (page == 2)
                {
                    if (jar.y > 1) return;
                    HotKeySimple hotKey = null;
                    if (jar.x <= 1) hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == 2);
                    if (jar.x > 1 && jar.x <= 3) hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == 3);
                    if (jar.x > 3 && jar.x <= 5) hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == 4);
                    if (jar.x > 5 && jar.x <= 7) hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == 5);
                    if (hotKey == null) return;
                    //Console.WriteLine("OnItemAdd - Select HotKey " + hotKey.hk_id);
                    hotKey.page = page;
                    hotKey.id = jar.item.id;
                    hotKey.x = jar.x;
                    hotKey.y = jar.y;
                    hotKey.isWaitForEdit = true;
                    player.Player.equipment.ServerBindItemHotkey(Convert.ToByte(hotKey.hk_id - 2), asset, 2, jar.x, jar.y);
                }
                Plugin.Instance.hudModule.OnHotkeyUpdate(player.Player, false);
            }
            
            void OnInventoryState()
            {
                //Console.WriteLine("OnStateUpdate - start");
                for (int i = 0; i < 6; i++)
                {
                    HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == i);
                    if (hotKey == null)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                        continue;
                    };
                    if (hotKey.id == 0 || hotKey.id == ushort.MaxValue)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                        continue;
                    };
                    ItemJar jar = player.Inventory.getItem(hotKey.page, player.Inventory.getIndex(hotKey.page, hotKey.x, hotKey.y));
                    if (jar == null)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                        continue;
                    };
                    ItemAsset asset = jar.GetAsset();
                    if (asset == null)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                        continue;
                    };
                    if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "x" + (asset.type != EItemType.GUN ? Convert.ToInt32(jar.item.amount).ToString() : Convert.ToInt32(jar.item.state[10]).ToString()));
                    else
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                }
            }
        }

    }
}
