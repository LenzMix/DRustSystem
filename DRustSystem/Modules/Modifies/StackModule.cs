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
            //LoadStackUI(player);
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
            //if (Plugin.Instance.recycleModule != null) Plugin.Instance.recycleModule.OpenStoreUI(player.Player);
        }

        private void ChangeStack(UnturnedPlayer player, EStackSet stack)
        {
            var conn = Provider.findTransportConnection(player.CSteamID);
            // Сначала скрываем все on/off
            string[] names = { "all", "half", "count" };
            foreach (var n in names)
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, $"stacks_button_{n}_tgr_on", false);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, $"stacks_button_{n}_tgr_off", false);
            }
            // Включаем только выбранный on, и off для остальных
            if (stack == EStackSet.all)
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_all_tgr_on", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_half_tgr_off", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_count_tgr_off", true);
            }
            else if (stack == EStackSet.half)
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_half_tgr_on", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_all_tgr_off", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_count_tgr_off", true);
            }
            else // count
            {
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_count_tgr_on", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_all_tgr_off", true);
                EffectManager.sendUIEffectVisibility(Plugin.Instance.Configuration.Instance.StackKey, conn, true, "stacks_button_half_tgr_off", true);
            }

            player.GetComponent<PlayerComponent>().stack = stack;
        }

        private void OnConnect(UnturnedPlayer player)
        {
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowCenterDot, false);

            player.Inventory.onInventoryStateUpdated += OnInventoryState;
            HotkeysLoad();

            void HotkeysLoad()
            {
                for (int i = 0; i < 6; i++)
                {
                    byte page = 2;

                    // Проверяем, есть ли страница
                    if (page >= player.Inventory.items.Count())
                        continue;

                    var pageItems = player.Inventory.items[page];
                    if (pageItems == null)
                        continue;

                    ItemJar jar = pageItems.items.Find(x => (x.x == i * 2 || x.x == i * 2 + 1) && x.y <= 1);
                    if (jar == null) continue;
                    HotKeySimple hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == i);
                    if (hotKey == null) continue;
                    ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, jar.item.id);
                    hotKey.id = jar.item.id;
                    hotKey.isWaitForEdit = true;
                    if (i > 1) player.Player.equipment.ServerBindItemHotkey(Convert.ToByte(i), asset, 2, jar.x, jar.y);
                }
                Plugin.Instance.hudModule.OnHotkeyUpdate(player.Player, true);
            }

            void OnInventoryState()
            {
                for (int i = 0; i < 6; i++)
                {
                    var hotKey = player.GetComponent<HUDComponent>().hotkeys.Find(x => x.hk_id == i);
                    string uiKey = "hud_hotkey_" + (i + 1) + "_text";

                    byte index = player.Inventory.getIndex(2, Convert.ToByte(i * 2), 0);
                    if (index == byte.MaxValue)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, uiKey, "");
                        continue;
                    }

                    var jar = player.Inventory.items[2].items.Find(x => x.x == i * 2 && x.y == 0);

                    if (hotKey == null || hotKey.id == 0 || hotKey.id == ushort.MaxValue || jar == null)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, uiKey, "");
                        continue;
                    }

                    var asset = jar.GetAsset();
                    if (asset == null)
                    {
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, uiKey, "");
                        continue;
                    }

                    if (i < 2 && player.Inventory.items[i].items.Count() > 0) 
                    {
                        ItemJar jarHand = player.Inventory.items[i].items[0];
                        if (jarHand != null)
                        {
                            if (jarHand.item.id == jar.item.id)
                            {
                                if (jarHand.item.state != jar.item.state || jarHand.item.quality != jar.item.quality || jarHand.item.amount != jar.item.amount)
                                {
                                    player.Inventory.items[2].items.Find(x => x.x == i * 2 && x.y == 0).item.state = jarHand.item.state;
                                    player.Inventory.items[2].items.Find(x => x.x == i * 2 && x.y == 0).item.amount = jarHand.item.amount;
                                    player.Inventory.items[2].items.Find(x => x.x == i * 2 && x.y == 0).item.quality = jarHand.item.quality;
                                    //player.Inventory.items[2].updateAmount(index, jarHand.item.amount);
                                    //player.Inventory.items[2].updateQuality(index, jarHand.item.quality);
                                    //player.Inventory.items[2].updateState(index, jarHand.item.state);
                                    player.Inventory.ReceiveUpdateInvState(2, index, jarHand.item.state);
                                    player.Inventory.ReceiveUpdateAmount(2, index, jarHand.item.amount);
                                    player.Inventory.ReceiveUpdateQuality(2, index, jarHand.item.quality);
                                    return;
                                }
                            }
                        }
                    }

                    if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, uiKey,
                            "" + (asset.type != EItemType.GUN ? ((int)jar.item.amount).ToString() : ((int)jar.item.state[10]).ToString()));
                    else
                        EffectManager.sendUIEffectText(Plugin.Instance.hudModule.UIKey, Provider.findTransportConnection(player.CSteamID), true, uiKey, "");
                }
            }
        }

    }
}
