using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.DeadPackModule;
using DRustSystem.Modules.Sleeper;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Numerics;
using UnityEngine;

namespace DRustSystem.Modules.HUD
{
    public class HUDModule
    {
        public ushort UIID;
        public short UIKey;

        public Coroutine wetCoroutine;
        public Coroutine lookCoroutine;

        public HUDModule()
        {
            UnturnedPlayerEvents.OnPlayerUpdateFood += OnFoodUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateWater += OnWaterUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateHealth += OnHealthUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateVirus += OnVirusUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateBleeding += OnBleedUpdate;
            Rocket.Unturned.U.Events.OnPlayerConnected += ConnectPlayer;
            UnturnedPlayerEvents.OnPlayerRevive += OnRevive;
            PlayerEquipment.OnUseableChanged_Global += OnUsage;
            UnturnedPlayerEvents.OnPlayerDeath += OnDeath;
            UIKey = Plugin.Instance.Configuration.Instance.HUDKey;
            UIID = Plugin.Instance.Configuration.Instance.HUDID;
            wetCoroutine = Plugin.Instance.StartCoroutine(WetRutine());
            lookCoroutine = Plugin.Instance.StartCoroutine(PlayerLook());

            Rocket.Core.Logging.Logger.Log("HUD Subsystem loaded", ConsoleColor.Blue);
        }

        private void OnUsage(PlayerEquipment equipment)
        {
            if (equipment == null) return;
            HUDComponent component = equipment.player.GetComponent<HUDComponent>();
            HotKeySimple hk = component.hotkeys.Find(x => x.page == equipment.equippedPage && x.x == equipment.equipped_x && x.y == equipment.equipped_y);
            Console.WriteLine("OnEquip - page " + equipment.equippedPage + " x" + equipment.equipped_x + " y" + equipment.equipped_y);
            if (hk != null)
            {
                Console.WriteLine("OnEquip - Hotkey " + hk.hk_id);
                Console.WriteLine("OnEquip - Last GET hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
                Console.WriteLine("OnEquip - CurrentActive hud_hotkey_" + (hk.hk_id + 1).ToString() + "_active");
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_active", true);
                component.lastEquippedID = hk.hk_id + 1;
                Console.WriteLine("OnEquip - Last SET hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
            }
            else
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
                component.lastEquippedID = 0;
            }
        }

        public void OnDestroy()
        {
            UnturnedPlayerEvents.OnPlayerUpdateFood -= OnFoodUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateWater -= OnWaterUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateHealth -= OnHealthUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateVirus -= OnVirusUpdate;
            UnturnedPlayerEvents.OnPlayerUpdateBleeding -= OnBleedUpdate;
            Rocket.Unturned.U.Events.OnPlayerConnected -= ConnectPlayer;
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= DisconnectPlayer;
            UnturnedPlayerEvents.OnPlayerRevive -= OnRevive;
            //PlayerEquipment.OnUseableChanged_Global -= OnEquip;
            UnturnedPlayerEvents.OnPlayerDeath -= OnDeath;
            Plugin.Instance.StopCoroutine(wetCoroutine);
            Plugin.Instance.StopCoroutine(lookCoroutine);

            Rocket.Core.Logging.Logger.Log("HUD Subsystem unloaded", ConsoleColor.Blue);
        }

        private void DisconnectPlayer(UnturnedPlayer player)
        {
            foreach (SteamPlayer sp in Provider.clients)
            {
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_online_count", Provider.clients.Count().ToString());
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_sleep_count", Plugin.Instance.sleepingModule.sleepers.Count().ToString());
            }
        }

        private void OnDeath(UnturnedPlayer player, EDeathCause cause, ELimb limb, CSteamID murderer)
        {
            SendGroupInfo(player.Player);
            CloseHUD(player);
        }

        private void OnRevive(UnturnedPlayer player, UnityEngine.Vector3 position, byte angle)
        {
            player.GetComponent<HUDComponent>().isShowHUD = true;
            ShowHUD(player);
        }

        private void CloseHUD(UnturnedPlayer player)
        {
            player.GetComponent<HUDComponent>().isShowHUD = false;
            EffectManager.askEffectClearByID(UIID, Provider.findTransportConnection(player.CSteamID));
        }

        private void ShowHUD(UnturnedPlayer player)
        {
            EffectManager.sendUIEffect(UIID, UIKey, Provider.findTransportConnection(player.CSteamID), true);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowLifeMeters, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowReputationChangeNotification, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowInteractWithEnemy, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowVehicleStatus, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowStatusIcons, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowCenterDot, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.Default, false);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowUseableGunStatus, false);
            OnHealthUpdate(player, player.Health);
            OnFoodUpdate(player, player.Hunger);
            OnWaterUpdate(player, player.Thirst);
            OnVirusUpdate(player, player.Infection);
            OnBleedUpdate(player, player.Bleeding);
            player.GetComponent<HUDComponent>().wet = 0;
            player.GetComponent<HUDComponent>().cold = 0;
            CheckWet(player.SteamPlayer());
            OnStanceUpdate(player);
            SendGroupInfo(player.Player);
            if (Plugin.Instance.Configuration.Instance.isVanilla)
            {
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players", true);
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_online_count", Provider.clients.Count().ToString());
            }
            else
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players", false);
        }

        public IEnumerator PlayerLook()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    CheckLook(sp);
                }

                yield return new WaitForSeconds(0.1f);
            }
        }

        private void CheckLook(SteamPlayer sp)
        {
            StructureData sdata;
            StructureDrop sdrop;
            Transform st = RaycastHelper.GetStructureTransform(sp.player, out sdata, out sdrop);
            HUDComponent hudcomp = sp.player.GetComponent<HUDComponent>();
            BarricadeData data;
            BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(sp.player, out data, out drop);
            if ((!Plugin.Instance.buildingModule.config.repairTools.Contains(sp.player.equipment.itemID) && (hudcomp.damageBarricade != null || hudcomp.damageStructure != null)) || (st == null && t == null && (hudcomp.damageBarricade != null || hudcomp.damageStructure != null)))
            {
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_damage", false);
            }
            if (Plugin.Instance.buildingModule.config.repairTools.Contains(sp.player.equipment.itemID))
            {
                Console.WriteLine("TOOL 1");
                string text = "";
                if (drop != null || sdrop != null) text = (drop != null ? (data.barricade.health.ToString() + "/" + drop.asset.health.ToString()) : (sdata.structure.health.ToString() + "/" + sdrop.asset.health.ToString()));

                Console.WriteLine("TOOL 2");
                if ((hudcomp.damageBarricade == null && hudcomp.damageStructure == null) && (hudcomp.damageBarricade != drop.instanceID || hudcomp.damageStructure != sdrop.instanceID))
                {
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_damage", true);
                }
                Console.WriteLine("TOOL 3");
                if ((hudcomp.damageBarricade != null || hudcomp.damageStructure != null) && (hudcomp.damageBarricade == null && hudcomp.damageStructure == null))
                {
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_damage", false);
                }
                Console.WriteLine("TOOL 4");
                if ((drop != null && hudcomp.damageBarricade != drop.instanceID) || (sdrop != null && hudcomp.damageStructure != sdrop.instanceID))
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_damage_name", drop != null ? drop.asset.itemName : sdrop.asset.name);
                }
                Console.WriteLine("TOOL 5");
                if (hudcomp.damageTextCount != text)
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_damage_count", text);
                    ushort health = drop != null ? data.barricade.health : sdata.structure.health;
                    ushort maxHealth = drop != null ? drop.asset.health : sdrop.asset.health;
                    byte persent = Convert.ToByte(health / (maxHealth / 100));
                    hudcomp.damageItem.ChangeCount(sp.player, persent);
                }
                Console.WriteLine("TOOL 6");
                hudcomp.damageBarricade = drop != null ? drop.instanceID : uint.MaxValue;
                hudcomp.damageStructure = sdrop != null ? sdrop.instanceID : uint.MaxValue;
                hudcomp.damageTextCount = text;
                Console.WriteLine("TOOL 7");
            }
            if (t == null && hudcomp.LookIsShow)
            {
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, hudcomp.LookUse, false);
                hudcomp.LookIsShow = false;
                hudcomp.LookPosition = UnityEngine.Vector3.zero;
                hudcomp.LookUse = "";
            }
            if (t == null) return;
            if (data.point != hudcomp.LookPosition)
            {
                if (Plugin.Instance.deadPackModule != null && Plugin.Instance.deadPackModule.Packs.Exists(x => x.position == data.point))
                {
                    DeadPack dp = Plugin.Instance.deadPackModule.Packs.Find(x => x.position == data.point);
                    if (dp != null)
                    {
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_dead_text", dp.playerName + "\nF - Открыть");
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_dead", true);
                        hudcomp.LookIsShow = true;
                        hudcomp.LookPosition = data.point;
                        hudcomp.LookUse = "hud_cursor_dead";
                        return;
                    }
                }
                if (Plugin.Instance.sleepingModule != null && Plugin.Instance.sleepingModule.sleepers.Exists(x => x.position == data.point))
                {
                    SleeperPack dp = Plugin.Instance.sleepingModule.sleepers.Find(x => x.position == data.point);
                    if (dp != null)
                    {
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_sleeper_text", dp.playerName + "\nE - Открыть инвентарь\nF - Открыть одежду");
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_sleeper", true);
                        hudcomp.LookIsShow = true;
                        hudcomp.LookPosition = data.point;
                        hudcomp.LookUse = "hud_cursor_sleeper";
                        return;
                    }
                }
                if (Plugin.Instance.lockerModule != null && Plugin.Instance.lockerModule.storages.Exists(x => x.pos == data.point))
                {
                    Locker.StorageItem storage = Plugin.Instance.lockerModule.storages.Find(x => x.pos == data.point);
                    if (storage.players.Contains(sp.playerID.steamID.m_SteamID))
                    {
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_autorizated_text", "Вы авторизованы\nE - Открыть меню\nF - Открыть " + (storage.lockItemType == Locker.ELockItemType.door ? "дверь" : "хранилище"));
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_autorizated", true);
                        hudcomp.LookIsShow = true;
                        hudcomp.LookPosition = data.point;
                        hudcomp.LookUse = "hud_cursor_autorizated";
                    }
                    else
                    {
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_deautorizated_text", "Вы не авторизованы\nE - Открыть меню");
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_deautorizated", true);
                        hudcomp.LookIsShow = true;
                        hudcomp.LookPosition = data.point;
                        hudcomp.LookUse = "hud_cursor_deautorizated";
                    }
                    return;
                }
                if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.OvenID.Contains(drop.asset.id))
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use_text", "Печь\nF - Использовать");
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use", true);
                    hudcomp.LookIsShow = true;
                    hudcomp.LookPosition = data.point;
                    hudcomp.LookUse = "hud_cursor_use";
                    return;
                }
                if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.NFZID.Contains(drop.asset.id))
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use_text", "НФЗ\nF - Использовать");
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use", true);
                    hudcomp.LookIsShow = true;
                    hudcomp.LookPosition = data.point;
                    hudcomp.LookUse = "hud_cursor_use";
                    return;
                }
                if (Plugin.Instance.recycleModule != null && Plugin.Instance.recycleModule.config.RecycleID.Contains(drop.asset.id))
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use_text", "Переработчик\nF - Использовать");
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use", true);
                    hudcomp.LookIsShow = true;
                    hudcomp.LookPosition = data.point;
                    hudcomp.LookUse = "hud_cursor_use";
                    return;
                }
                if (drop.asset.type == EItemType.STORAGE)
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_storage_text", drop.asset.itemName + "\nF - Использовать");
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_storage", true);
                    hudcomp.LookIsShow = true;
                    hudcomp.LookPosition = data.point;
                    hudcomp.LookUse = "hud_cursor_storage";
                    return;
                }
                if (drop.interactable.checkUseable())
                {
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use_text", drop.asset.itemName + "\nF - Использовать");
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_cursor_use", true);
                    hudcomp.LookIsShow = true;
                    hudcomp.LookPosition = data.point;
                    hudcomp.LookUse = "hud_cursor_use";
                    return;
                }
                if (hudcomp.LookIsShow)
                {
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, hudcomp.LookUse, false);
                    hudcomp.LookIsShow = false;
                    hudcomp.LookPosition = UnityEngine.Vector3.zero;
                    hudcomp.LookUse = "";
                }
            }
        }

        public IEnumerator WetRutine()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    CheckWet(sp);
                }
                yield return new WaitForSeconds(0.1f);
            }
            yield break;
        }

        private void CheckWet(SteamPlayer sp)
        {
            int currentWet = sp.player.GetComponent<HUDComponent>().wet;
            int currentCold = sp.player.GetComponent<HUDComponent>().cold;
            if (sp.player.movement.inRain)
            {
                if (sp.player.GetComponent<HUDComponent>().wetLowDateTime.AddSeconds(15) <= DateTime.Now)
                {
                    if (sp.player.GetComponent<HUDComponent>().wet < 100)
                        sp.player.GetComponent<HUDComponent>().wet++;
                    sp.player.GetComponent<HUDComponent>().wetLowDateTime = DateTime.Now;
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_wet_text_percent", Convert.ToInt32(sp.player.GetComponent<HUDComponent>().wet).ToString());
                }
            }
            if (sp.player.stance.stance == EPlayerStance.SWIM)
            {
                if (sp.player.GetComponent<HUDComponent>().wet < 100)
                    sp.player.GetComponent<HUDComponent>().wet++;
                sp.player.GetComponent<HUDComponent>().wetLowDateTime = DateTime.Now;
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_wet_text_percent", Convert.ToInt32(sp.player.GetComponent<HUDComponent>().wet).ToString());
            }
            if (sp.player.stance.stance != EPlayerStance.SWIM && !sp.player.movement.inRain)
            {
                if (sp.player.GetComponent<HUDComponent>().wetLowDateTime.AddSeconds(30 * (sp.player.life.temperature == EPlayerTemperature.WARM ? 0.5 : 1)) <= DateTime.Now)
                {
                    if (sp.player.GetComponent<HUDComponent>().wet > 0)
                        sp.player.GetComponent<HUDComponent>().wet--;
                    sp.player.GetComponent<HUDComponent>().wetLowDateTime = DateTime.Now;
                }
            }
            if (sp.player.GetComponent<HUDComponent>().wet > 85)
            {
                if (sp.player.GetComponent<HUDComponent>().coldLowDateTime.AddSeconds(24 / (LightingManager.isDaytime ? 1 : 2)) <= DateTime.Now)
                {
                    if (sp.player.GetComponent<HUDComponent>().cold < 100)
                        sp.player.GetComponent<HUDComponent>().cold++;
                    sp.player.GetComponent<HUDComponent>().coldLowDateTime = DateTime.Now;
                }
            }
            if (sp.player.GetComponent<HUDComponent>().wet < 65)
            {
                if (sp.player.GetComponent<HUDComponent>().coldLowDateTime.AddSeconds(12) <= DateTime.Now)
                {
                    if (sp.player.GetComponent<HUDComponent>().cold > 0)
                        sp.player.GetComponent<HUDComponent>().cold--;
                    sp.player.GetComponent<HUDComponent>().coldLowDateTime = DateTime.Now;
                }
            }
            if (sp.player.GetComponent<HUDComponent>().cold > 85)
            {
                //sp.player.life.temperature = EPlayerTemperature.FREEZING;
                if (sp.player.GetComponent<HUDComponent>().damageLowDateTime.AddSeconds(15) <= DateTime.Now)
                {
                    sp.player.life.askDamage(1, sp.player.transform.position, EDeathCause.FREEZING, ELimb.RIGHT_FRONT, new Steamworks.CSteamID(), out EPlayerKill _);
                    sp.player.GetComponent<HUDComponent>().coldLowDateTime = DateTime.Now;
                }
            }
            if (sp.player.GetComponent<HUDComponent>().wet > 0 && currentWet <= 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_wet", true);
            if (sp.player.GetComponent<HUDComponent>().wet <= 0 && currentWet > 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_wet", false);
            if (sp.player.GetComponent<HUDComponent>().temperature != EPlayerTemperature.FREEZING && sp.player.GetComponent<HUDComponent>().cold <= 85 && currentCold > 85)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_cold", false);
            if (sp.player.GetComponent<HUDComponent>().temperature == EPlayerTemperature.FREEZING && sp.player.GetComponent<HUDComponent>().cold > 85 && currentCold <= 85)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID), true, "hud_main_cold", true);
        }

        private void ConnectPlayer(UnturnedPlayer player)
        {
            player.Player.life.onOxygenUpdated += OnOxygen;
            player.Player.equipment.onHotkeysUpdated += OnHotkey;
            player.Player.quests.groupIDChanged += OnChangeGroup;
            player.Player.movement.onSafetyUpdated += OnSafe;
            player.Player.life.onTemperatureUpdated += OnTemperature;
            //player.Player.equipment.onEquipRequested += OnEquip;
            player.Player.equipment.onDequipRequested += OnDequip;
            ShowHUD(player);
            OnHealthUpdate(player, player.Health);
            OnFoodUpdate(player, player.Hunger);
            OnWaterUpdate(player, player.Thirst);
            OnStanceUpdate(player);
            SendGroupInfo(player.Player);
            foreach (SteamPlayer sp in Provider.clients)
            {
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_online_count", Provider.clients.Count().ToString());
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_sleep_count", Plugin.Instance.sleepingModule.sleepers.Count().ToString());
            }

            void OnTemperature(EPlayerTemperature newTemperature)
            {
                OnStanceUpdate(player);
            }

             void OnSafe(bool isSafe)
            {
                OnStanceUpdate(player);
            }

            void OnOxygen(byte newOxygen)
            {
                if (player.GetComponent<HUDComponent>().oxy == 100 && player.GetComponent<HUDComponent>().oxy != newOxygen)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_oxy", true);
                if (player.GetComponent<HUDComponent>().oxy != 100 && newOxygen == 100)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_oxy", false);
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_oxy_text_percent", Convert.ToInt32(newOxygen).ToString());
                player.GetComponent<HUDComponent>().oxy = newOxygen;
            }

            void OnHotkey() => OnHotkeyUpdate(player.Player, false);
        }

        public void OnDequip(PlayerEquipment equipment, ref bool shouldAllow)
        {
            HUDComponent component = equipment.player.GetComponent<HUDComponent>();
            //Console.WriteLine("OnDequip - Last hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
            if (component.lastEquippedID > 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
            component.lastEquippedID = 0;
        }

        public void OnEquip(PlayerEquipment equipment, ItemJar jar, ItemAsset asset, ref bool shouldAllow)
        {
            if (equipment == null) return;
            HUDComponent component = equipment.player.GetComponent<HUDComponent>();
            HotKeySimple hk = component.hotkeys.Find(x => x.page == equipment.equippedPage && x.x == jar.x && x.y == jar.y);
            if (hk != null)
            {
                //Console.WriteLine("OnEquip - Last GET hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
                //Console.WriteLine("OnEquip - CurrentActive hud_hotkey_" + (hk.hk_id + 1).ToString() + "_active");
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1).ToString() + "_active", true);
                component.lastEquippedID = hk.hk_id + 1;
                //Console.WriteLine("OnEquip - Last SET hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
            }
            else
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
                component.lastEquippedID = 0;
            }
        }

        public void OnHotkeyUpdate(Player player, bool isFull)
        {

            HUDComponent hudComponent = player.GetComponent<HUDComponent>();
            for (int i = 0; i < 6; i++)
            {
                HotKeySimple hk_info = hudComponent.hotkeys.Find(x => x.hk_id == i);
                if (hk_info == null)
                {
                    //Console.WriteLine(i + "-Hotkey not exitst");
                    break;
                }
                if (!hk_info.isWaitForEdit && !isFull) continue;
                //Console.WriteLine(i + "-Hotkey ready to edit");
                if (hk_info.hk_id < 2)
                {
                    //Console.WriteLine(i + "-Hotkey is Primar yor Secondary! Item get: " + hk_info.id);
                    byte index = player.inventory.getIndex(Convert.ToByte(hk_info.hk_id), hk_info.x, hk_info.y);
                    if (Convert.ToByte(i) != hk_info.page)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    if (index == byte.MaxValue)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    if (hk_info.id == 0)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    ItemJar jar = player.inventory.getItem(Convert.ToByte(hk_info.hk_id), index);
                    if (jar == null)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    //Console.WriteLine(i + "-Hotkey - jar Get");
                    //Console.WriteLine(i + "-Hotkey exists in inventory");
                    ItemAsset asset = jar.GetAsset();
                    //Console.WriteLine(i+"-HotKey:  " + i);
                    EffectManager.sendUIEffectImageURL(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", IconHelper.GetIcon(jar.item.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", true);
                    hk_info.quality.ChangeCount(player, jar.item.quality);

                    if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString()  + "_text", "x" + (asset.type != EItemType.GUN ? Convert.ToInt32(jar.item.amount).ToString() : Convert.ToInt32(jar.item.state[10]).ToString()));
                    else
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                    hk_info.isWaitForEdit = false;
                }
                else
                {
                    //Console.WriteLine(i + "-Hotkey is inventory");
                    byte index = player.inventory.getIndex(hk_info.page, hk_info.x, hk_info.y);
                    if (index == byte.MaxValue)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    if (hk_info.id == 0)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    ItemJar jar = player.inventory.getItem(hk_info.page, index);
                    if (jar == null)
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    //Console.WriteLine(i + "-Hotkey - jar Get");
                    if (hk_info.y > 1 || hk_info.page != 2 || !(hk_info.x == (i - 2) * 2 || hk_info.x == (i - 2) * 2 + 1))
                    {
                        HotKeyClear(i);
                        continue;
                    }
                    ItemAsset asset = jar.GetAsset();
                    //Console.WriteLine(i+"-HotKey:  " + i);
                    EffectManager.sendUIEffectImageURL(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", IconHelper.GetIcon(jar.item.id, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", true);
                    hk_info.quality.ChangeCount(player, jar.item.quality);
                    if (asset.type == EItemType.GUN || asset.type == EItemType.REFILL || asset.type == EItemType.SUPPLY || asset.type == EItemType.MAGAZINE)
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "x" + (asset.type != EItemType.GUN ? Convert.ToInt32(jar.item.amount).ToString() : Convert.ToInt32(jar.item.state[10]).ToString()));
                    else
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                    hk_info.isWaitForEdit = false;
                }
            }


            void HotKeyClear(int i)
            {
                if (i < 0 || i > 5) return;
                HotKeySimple hk_info = hudComponent.hotkeys.Find(x => x.hk_id == i);
                if (hk_info == null)
                {
                    //Console.WriteLine(i + "-Hotkey not exitst");
                    return;
                }
                //Console.WriteLine(i + "-Hotkey - Jar not exists or hk_info id == 0");
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", false);
                EffectManager.sendUIEffectImageURL(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                //Console.WriteLine(i + "-Hotkey - Cleared UI");
                hk_info.quality.ChangeCount(player, 0);
                hk_info.id = 0;
                hk_info.page = byte.MaxValue;
                hk_info.x = byte.MaxValue;
                hk_info.y = byte.MaxValue;
                hk_info.isWaitForEdit = false;
                //Console.WriteLine(i + "-Hotkey - All edited");
                //player.equipment.ServerClearItemHotkey(Convert.ToByte(hk_info.hk_id - 2));
                //Console.WriteLine(i + "-Hotkey - Hotkey cleared");
            }
        }

        private void OnChangeGroup(PlayerQuests sender, CSteamID oldGroupID, CSteamID newGroupID)
        {
            SendGroupInfo(sender.player);
            SendGroupInfoToGroup(oldGroupID);
        }

        private void SendGroupInfo(Player player)
        {
            if (GroupManager.getGroupInfo(player.quests.groupID) == null)
            {
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_team", false);
                return;
            }
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_team", true);

            List<CSteamID> playersInGroup = new List<CSteamID>();
            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.quests.groupID == player.quests.groupID) playersInGroup.Add(sp.playerID.steamID);
            for (int i = 0; i < 6; i++)
            {
                if (i >= playersInGroup.Count)
                {
                    foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.quests.groupID == player.quests.groupID))
                    {
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", false);
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", false);
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", false);
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_name", "");
                    }
                    continue;
                }
                CSteamID steamid = playersInGroup[i];
                var p = PlayerTool.getPlayer(steamid);
                if (!p) continue;
                bool isLeader = false;
                bool isDead = false;
                isLeader = !p.quests.canBeKickedFromGroup;
                isDead = p.life.isDead;
                foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.quests.groupID == player.quests.groupID))
                {
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", false);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", false);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", false);
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_name", p.channel.owner.playerID.nickName);
                    if (isDead)
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", true);
                    else if (isLeader)
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", true);
                    else
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", true);
                }
            }
        }

        private void SendGroupInfoToGroup(CSteamID groupID)
        {
            if (GroupManager.getGroupInfo(groupID) == null) return;

            List<CSteamID> playersInGroup = new List<CSteamID>();
            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.quests.groupID == groupID) playersInGroup.Add(sp.playerID.steamID);
            for (int i = 0; i < 6; i++)
            {
                if (i >= playersInGroup.Count)
                {
                    foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.quests.groupID == groupID))
                    {
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", false);
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", false);
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", false);
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_name", "");
                    }
                    continue;
                }
                CSteamID steamid = playersInGroup[i];
                var p = PlayerTool.getPlayer(steamid);
                if (!p) continue;
                bool isLeader = false;
                bool isDead = false;
                isLeader = !p.quests.canBeKickedFromGroup;
                isDead = p.life.isDead;
                foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.quests.groupID == groupID))
                {
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", false);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", false);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", false);
                    EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_name", p.channel.owner.playerID.nickName);
                    if (isDead)
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_died", true);
                    else if (isLeader)
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_leader", true);
                    else
                        EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_team_" + i.ToString() + "_active", true);
                }
            }
        }

        public void OnBleedUpdate(UnturnedPlayer player, bool bleeding)
        {
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_blood", bleeding);
        }

        private void OnVirusUpdate(UnturnedPlayer player, byte virus)
        {
            if (player.GetComponent<HUDComponent>().radiation == 0 && player.GetComponent<HUDComponent>().radiation != virus)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_radiation", false);
            if (player.GetComponent<HUDComponent>().radiation >= 0 && virus == 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_radiation", true);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_radiation_text_percent", Convert.ToInt32(virus).ToString());
            player.GetComponent<HUDComponent>().radiation = virus;
        }

        public void OnHealthUpdate(UnturnedPlayer player, byte health)
        {
            player.GetComponent<HUDComponent>().health.ChangeCount(player.Player, health);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_health_text", Convert.ToInt32(health).ToString());
            OnStanceUpdate(player);
        }

        private void OnWaterUpdate(UnturnedPlayer player, byte water)
        {
            if (water > 20 && player.GetComponent<HUDComponent>().water._current <= 20)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_dehydrate", false);
            if (water <= 20 && player.GetComponent<HUDComponent>().water._current >= 20)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_dehydrate", true);
            player.GetComponent<HUDComponent>().water.ChangeCount(player.Player, water);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_water_text", Convert.ToInt32(water).ToString());
            OnStanceUpdate(player);
        }

        private void OnFoodUpdate(UnturnedPlayer player, byte food)
        {
            if (food > 20 && player.GetComponent<HUDComponent>().food._current <= 20)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_straving", false);
            if (food <= 20 && player.GetComponent<HUDComponent>().food._current >= 20)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_straving", true);
            player.GetComponent<HUDComponent>().food.ChangeCount(player.Player, food);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_food_text", Convert.ToInt32(food).ToString());
            OnStanceUpdate(player);
        }

        public void OnStanceUpdate(UnturnedPlayer player)
        {
            if (player.Player.life.isBleeding)
            {
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "blood_name", "Кровотечение");
                //EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "blood_name", player.Player.life.bl);
            }
            if (player.Player.movement.isSafe)
            {
                if (!player.GetComponent<HUDComponent>().isSave && player.GetComponent<HUDComponent>().isSave != player.Player.movement.isSafe)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_safezone", false);
                if (player.GetComponent<HUDComponent>().isSave && player.GetComponent<HUDComponent>().isSave != player.Player.movement.isSafe)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_safezone", true);
                player.GetComponent<HUDComponent>().isSave = player.Player.movement.isSafe;
            }
            if (player.Player.life.temperature != player.GetComponent<HUDComponent>().temperature)
            {
                if (player.GetComponent<HUDComponent>().temperature == EPlayerTemperature.WARM)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_comfort", false);
                if (player.GetComponent<HUDComponent>().temperature == EPlayerTemperature.BURNING)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_fire", false);
                if (player.GetComponent<HUDComponent>().temperature == EPlayerTemperature.FREEZING && player.GetComponent<HUDComponent>().cold <= 85)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_cold", false);
            }
            if (player.Player.life.temperature == EPlayerTemperature.WARM && player.Player.life.temperature != player.GetComponent<HUDComponent>().temperature)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_comfort", true);
            if (player.Player.life.temperature == EPlayerTemperature.BURNING && player.Player.life.temperature != player.GetComponent<HUDComponent>().temperature)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_fire", true);
            if ((player.Player.life.temperature == EPlayerTemperature.FREEZING && player.Player.life.temperature != player.GetComponent<HUDComponent>().temperature) || player.GetComponent<HUDComponent>().cold > 85)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_cold", true);
            player.GetComponent<HUDComponent>().temperature = player.Player.life.temperature;

        }

        internal void OnCraftLevelUpdate(Player player, int level)
        {
            int currentLevel = player.GetComponent<CraftComponent>().craftLevel;
            if (currentLevel > 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_main_workbench" + currentLevel, false);
            player.GetComponent<CraftComponent>().craftLevel = currentLevel; 
            if (level > 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_main_workbench" + level, true);
        }

        internal void SendMessage(Player p, string v)
        {
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel", false);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel", v);
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel", true);
        }
    }
}
