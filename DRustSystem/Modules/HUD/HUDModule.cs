using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.DeadPackModule;
using DRustSystem.Modules.Door;
using DRustSystem.Modules.Loot;
using DRustSystem.Modules.Sleeper;
using Rocket.Core.Assets;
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
            Rocket.Unturned.U.Events.OnPlayerDisconnected += DisconnectPlayer;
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
            var component = equipment.player.GetComponent<HUDComponent>();

            byte index = equipment.player.inventory.getIndex(equipment.equippedPage, equipment.equipped_x, equipment.equipped_y);
            if (index == byte.MaxValue)
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID + "_active", false);
                component.lastEquippedID = 0;
                return;
            }
            ItemJar jar = equipment.player.inventory.getItem(equipment.equippedPage, index);
            if (jar == null)
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID + "_active", false);
                component.lastEquippedID = 0;
                return;
            }

            HotKeySimple hk = component.hotkeys.Find(x => (x.id == jar.item.id && jar.x % 2 == 0 && jar.y == 0 && x.hk_id == (jar.x / 2) && equipment.equippedPage == 2) || (equipment.equippedPage < 2 && x.hk_id == equipment.equippedPage));

            if (hk != null)
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID + "_active", false);

                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (hk.hk_id + 1) + "_active", true);
                component.lastEquippedID = hk.hk_id + 1;
            }
            else
            {
                if (component.lastEquippedID > 0)
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID + "_active", false);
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
            UpdatePlayersCountersForAll();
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
            if (!Plugin.Instance.Configuration.Instance.isVanilla)
            {
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players", true);
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players_online_count", Provider.clients.Count().ToString());
            }
            else
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_players", false);
            OnHotkeyUpdate(player.Player, true); // Принудительно обновить все слоты
            PlayerEquipment eq = player.Player.equipment;
            if (eq != null && eq.isEquipped)
            {
                OnUsage(eq); // Принудительно подсветить текущий слот
            }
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
            // Лучи
            StructureData sdata; StructureDrop sdrop;
            Transform st = RaycastHelper.GetStructureTransform(sp.player, out sdata, out sdrop);

            BarricadeData data; BarricadeDrop drop;
            Transform t = RaycastHelper.GetBarricadeTransform(sp.player, out data, out drop);

            if (t != null && (drop == null || drop.model != t.root))
            {
                drop = BarricadeManager.FindBarricadeByRootTransform(t.root);
                if (drop != null)
                {
                    // Актуализируем data.point, если надо
                    data = drop.GetServersideData();
                }
            }

            HUDComponent hudcomp = sp.player.GetComponent<HUDComponent>();

            // Обновление блока ремонта (может скрыть/показать свой HUD независимо)
            CheckRepair();

            // Если ничего не смотрим — закрыть подсказки курсора
            if (t == null || sp.player.GetComponent<LockerComponent>().isUI || sp.player.inventory.isStoring || sp.player.GetComponent<BuildComponent>().isUI || sp.player.GetComponent<RespawnComponent>().isBedUI)
            {
                if (hudcomp.LookIsShow) CloseOld();
                return;
            }

            // 1) выбрать, что показать
            string nextKey = null;
            string nextText = null;

            // dead pack
            if (Plugin.Instance.deadPackModule != null &&
                Plugin.Instance.deadPackModule.Packs.Exists(x => x.dropInstance == drop.instanceID))
            {
                var dp = Plugin.Instance.deadPackModule.Packs.Find(x => x.position == data.point);
                if (dp != null)
                {
                    nextKey = "hud_cursor_dead";
                    nextText = dp.playerName + "\nF - Открыть";
                }
            }
            // sleeper
            else if (Plugin.Instance.sleepingModule != null &&
                     Plugin.Instance.sleepingModule.sleepers.Exists(x => x.drop == drop))
            {
                Console.WriteLine("HUD - Sleeper1");
                var dp = Plugin.Instance.sleepingModule.sleepers.Find(x => x.drop == drop);
                if (dp != null)
                {
                    Console.WriteLine("HUD - Sleeper2");
                    nextKey = "hud_cursor_sleeper";
                    nextText = dp.playerName + "\nE - Открыть инвентарь\nF - Открыть одежду";
                }
            }
            // bed
            else if (Plugin.Instance.respawnModule != null &&
                     Plugin.Instance.respawnModule.BedPositions.Exists(x => x.instanceID == drop.instanceID))
            {
                Console.WriteLine("HUD - Bed1");
                var dp = Plugin.Instance.respawnModule.BedPositions.Find(x => x.instanceID == drop.instanceID);
                if (dp != null)
                {
                    Console.WriteLine("HUD - Bed2");
                    nextKey = "hud_cursor_sleeper";
                    nextText = dp.bedName + (sp.playerID.steamID.m_SteamID == dp.playerid ? "\nЛКМ - Открыть настройки\n" : "");
                }
            }
            // замки
            else if (Plugin.Instance.lockerModule != null &&
                     Plugin.Instance.lockerModule.storages.Exists(x => x.drop == drop))
            {
                var storage = Plugin.Instance.lockerModule.storages.Find(x => x.drop == drop);
                if (storage.players.Contains(sp.playerID.steamID.m_SteamID))
                {
                    nextKey = "hud_cursor_autorizated";
                    nextText = "Вы авторизованы\nE - Открыть меню\nF - Открыть " +
                               (storage.lockItemType == Locker.ELockItemType.door ? "дверь" : "хранилище");
                }
                else
                {
                    nextKey = "hud_cursor_deautorizated";
                    nextText = "Вы не авторизованы\nE - Открыть меню";
                }
            }
            // печь
            else if (Plugin.Instance.recycleModule != null &&
                     Plugin.Instance.recycleModule.config.OvenID.Contains(drop.asset.id))
            {
                nextKey = "hud_cursor_use";
                nextText = "Печь\nF - Использовать";
            }
            // НФЗ
            else if (Plugin.Instance.recycleModule != null &&
                     Plugin.Instance.recycleModule.config.NFZID.Contains(drop.asset.id))
            {
                nextKey = "hud_cursor_use";
                nextText = "НФЗ\nF - Использовать";
            }
            // переработчик
            else if (Plugin.Instance.recycleModule != null &&
                     Plugin.Instance.recycleModule.config.RecycleID.Contains(drop.asset.id))
            {
                nextKey = "hud_cursor_use";
                nextText = "Переработчик\nF - Использовать";
            }
            // Дверь закрыта
            else if (Plugin.Instance.doorModule != null &&
                     Plugin.Instance.doorModule.config.doors.Exists(x => x.doorID == drop.asset.id) && !Plugin.Instance.doorModule.openedDoors.ContainsKey(drop.instanceID))
            {
                DoorInfo info = Plugin.Instance.doorModule.config.doors.Find(x => x.doorID == drop.asset.id);
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, info.keyID);
                nextKey = "hud_cursor_use";
                nextText = "Дверь - Закрыто\nТребуется ключ: " + asset.itemName;
            }
            // Дверь открыта
            else if (Plugin.Instance.doorModule != null &&
                     Plugin.Instance.doorModule.config.doors.Exists(x => x.doorID == drop.asset.id) && Plugin.Instance.doorModule.openedDoors.ContainsKey(drop.instanceID))
            {
                nextKey = "hud_cursor_use";
                nextText = "Дверь - Открыто";
            }
            // Ящик закрыта
            else if (Plugin.Instance.lootModule != null &&
                     Plugin.Instance.lootModule.config.lootboxes.Exists(x => x.barricadeID == drop.asset.id) && !Plugin.Instance.lootModule._boxCooldowns.Exists(x => x.lastInstance == drop.instanceID))
            {
                LootBox info = Plugin.Instance.lootModule.config.lootboxes.Find(x => x.barricadeID == drop.asset.id);
                nextKey = "hud_cursor_use";
                if (info.isNeedKey)
                {
                    ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, info.keyID);
                    nextText = "Ящик - Закрыто\nТребуется ключ: " + asset.itemName;
                }
                else
                {
                    nextText = "Ящик";
                }
            }
            // Ящик открыта
            else if (Plugin.Instance.lootModule != null &&
                     Plugin.Instance.lootModule.config.lootboxes.Exists(x => x.barricadeID == drop.asset.id) && Plugin.Instance.lootModule._boxCooldowns.Exists(x => x.lastInstance == drop.instanceID))
            {
                nextKey = "hud_cursor_use";
                nextText = "Ящик - Открыто";
            }
            // обычное хранилище
            else if (drop.asset.type == EItemType.STORAGE)
            {
                nextKey = "hud_cursor_storage";
                nextText = "F - Использовать";
            }
            // любой useable
            else if (drop.interactable is Interactable)
            {
                nextKey = "hud_cursor_use";
                nextText = "F - Использовать";
            }

            // 2) применить изменения
            if (string.IsNullOrEmpty(nextKey))
            {
                if (hudcomp.LookIsShow) CloseOld();
            }
            else
            {
                bool sameTarget = (drop.model.position - hudcomp.LookPosition).sqrMagnitude < 0.0001f;
                bool sameKey = hudcomp.LookIsShow && hudcomp.LookUse == nextKey;

                if (!sameKey || !sameTarget)
                {
                    if (hudcomp.LookIsShow) CloseOld();

                    var conn = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);

                    // установить текст в нужное поле
                    if (nextKey == "hud_cursor_dead")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_dead_text", nextText);
                    else if (nextKey == "hud_cursor_sleeper")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_sleeper_text", nextText);
                    else if (nextKey == "hud_cursor_autorizated")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_autorizated_text", nextText);
                    else if (nextKey == "hud_cursor_deautorizated")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_deautorizated_text", nextText);
                    else if (nextKey == "hud_cursor_storage")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_storage_text", nextText);
                    else if (nextKey == "hud_cursor_use")
                        EffectManager.sendUIEffectText(UIKey, conn, true, "hud_cursor_use_text", nextText);

                    // показать выбранную панель
                    EffectManager.sendUIEffectVisibility(UIKey, conn, true, nextKey, true);

                    // сохранить состояние
                    hudcomp.LookIsShow = true;
                    hudcomp.LookUse = nextKey;
                    hudcomp.LookPosition = data.point;
                }
            }

            // ===== локальные функции =====
            void CloseOld()
            {
                if (!hudcomp.LookIsShow || string.IsNullOrEmpty(hudcomp.LookUse))
                    return;

                var conn = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, hudcomp.LookUse, false);
                hudcomp.LookIsShow = false;
                hudcomp.LookPosition = UnityEngine.Vector3.zero;
                hudcomp.LookUse = string.Empty;
            }

            void CheckRepair()
            {
                bool hasDamageTarget = (hudcomp.damageBarricade != uint.MaxValue) || (hudcomp.damageStructure != uint.MaxValue);

                // если инструмент не ремонтный или цели нет — скрыть блок ремонта
                if ((!Plugin.Instance.buildingModule.config.repairTools.Contains(sp.player.equipment.itemID) && hasDamageTarget)
                    || (st == null && t == null && hasDamageTarget))
                {
                    var conn = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);
                    EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_damage", false);
                    hudcomp.damageBarricade = uint.MaxValue;
                    hudcomp.damageStructure = uint.MaxValue;
                    hudcomp.damageTextCount = "";
                }

                if (!Plugin.Instance.buildingModule.config.repairTools.Contains(sp.player.equipment.itemID))
                    return;

                bool hasBarr = drop != null;
                bool hasStr = sdrop != null;

                if (!hasBarr && !hasStr)
                {
                    var conn = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);
                    EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_damage", false);
                    hudcomp.damageBarricade = uint.MaxValue;
                    hudcomp.damageStructure = uint.MaxValue;
                    hudcomp.damageTextCount = "";
                    return;
                }

                uint curBarrId = hasBarr ? drop.instanceID : uint.MaxValue;
                uint curStrId = hasStr ? sdrop.instanceID : uint.MaxValue;

                string name = "Стабильность";

                ushort health = hasBarr ? data.barricade.health : sdata.structure.health;
                ushort maxHealth = hasBarr ? drop.asset.health : sdrop.asset.health;
                string text = $"{health}/{maxHealth}";

                var conn2 = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);

                if (hudcomp.damageBarricade != curBarrId || hudcomp.damageStructure != curStrId || string.IsNullOrEmpty(hudcomp.damageTextCount))
                    EffectManager.sendUIEffectVisibility(UIKey, conn2, true, "hud_damage", true);

                if (hudcomp.damageBarricade != curBarrId || hudcomp.damageStructure != curStrId)
                    EffectManager.sendUIEffectText(UIKey, conn2, true, "hud_damage_name", name);

                if (hudcomp.damageTextCount != text)
                {
                    EffectManager.sendUIEffectText(UIKey, conn2, true, "hud_damage_count", text);
                    int percent = (maxHealth > 0) ? (int)Math.Round(health * 100.0 / maxHealth) : 0;
                    percent = Math.Min(100, Math.Max(0, percent));
                    hudcomp.damageItem.ChangeCount(sp.player, (byte)percent);
                }

                hudcomp.damageBarricade = curBarrId;
                hudcomp.damageStructure = curStrId;
                hudcomp.damageTextCount = text;
            }
        }

        public IEnumerator WetRutine()
        {
            while (true)
            {
                foreach (SteamPlayer sp in Provider.clients)
                {
                    if (sp.player.life.isBleeding)
                        EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_main_blood_text_percent", BleedTimeHelper.GetBleedSecondsLeft(sp.player).ToString("0"));
                    CheckWet(sp);
                }
                yield return new WaitForSeconds(0.1f);
            }
            yield break;
        }

        private void CheckWet(SteamPlayer sp)
        {
            var hud = sp.player.GetComponent<HUDComponent>();
            var conn = Provider.findTransportConnection(sp.player.channel.owner.playerID.steamID);

            int currentWet = hud.wet;
            int currentCold = hud.cold;

            if (sp.player.movement.inRain)
            {
                if (hud.wetLowDateTime.AddSeconds(15) <= DateTime.Now)
                {
                    if (hud.wet < 100) hud.wet++;
                    hud.wetLowDateTime = DateTime.Now;
                    EffectManager.sendUIEffectText(UIKey, conn, true, "hud_main_wet_text_percent", hud.wet.ToString());
                }
            }

            if (sp.player.stance.stance == EPlayerStance.SWIM)
            {
                if (hud.wet < 100) hud.wet++;
                hud.wetLowDateTime = DateTime.Now;
                EffectManager.sendUIEffectText(UIKey, conn, true, "hud_main_wet_text_percent", hud.wet.ToString());
            }

            if (sp.player.stance.stance != EPlayerStance.SWIM && !sp.player.movement.inRain)
            {
                double secs = 30 * (sp.player.life.temperature == EPlayerTemperature.WARM ? 0.5 : 1.0);
                if (hud.wetLowDateTime.AddSeconds(secs) <= DateTime.Now)
                {
                    if (hud.wet > 0) hud.wet--;
                    hud.wetLowDateTime = DateTime.Now;
                    // ВАЖНО: обновить текст при сушке
                    EffectManager.sendUIEffectText(UIKey, conn, true, "hud_main_wet_text_percent", hud.wet.ToString());
                }
            }

            // Остальной код без изменений...
            if (hud.wet > 85)
            {
                if (hud.coldLowDateTime.AddSeconds(24 / (LightingManager.isDaytime ? 1 : 2)) <= DateTime.Now)
                {
                    if (hud.cold < 100) hud.cold++;
                    hud.coldLowDateTime = DateTime.Now;
                }
            }
            if (hud.wet < 65)
            {
                if (hud.coldLowDateTime.AddSeconds(12) <= DateTime.Now)
                {
                    if (hud.cold > 0) hud.cold--;
                    hud.coldLowDateTime = DateTime.Now;
                }
            }
            if (hud.cold > 85)
            {
                // мелкая опечатка у тебя тут ещё была:
                // проверялся damageLowDateTime, а сбрасывался coldLowDateTime
                if (hud.damageLowDateTime.AddSeconds(15) <= DateTime.Now)
                {
                    sp.player.life.askDamage(1, sp.player.transform.position, EDeathCause.FREEZING, ELimb.RIGHT_FRONT, new Steamworks.CSteamID(), out EPlayerKill _);
                    hud.damageLowDateTime = DateTime.Now; // ← должен сбрасываться именно damageLowDateTime
                }
            }

            if (hud.wet > 0 && currentWet <= 0)
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_wet", true);
            if (hud.wet <= 0 && currentWet > 0)
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_wet", false);

            if (hud.temperature != EPlayerTemperature.FREEZING && hud.cold <= 85 && currentCold > 85)
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_cold", false);
            if (hud.temperature == EPlayerTemperature.FREEZING && hud.cold > 85 && currentCold <= 85)
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_cold", true);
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
            OnHotkey();
            foreach (SteamPlayer sp in Provider.clients)
            {
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_players_online_count", Provider.clients.Count().ToString());
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(sp.playerID.steamID), true, "hud_players_sleep_count", Plugin.Instance.sleepingModule.sleepers.Count().ToString());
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

            UpdatePlayersCountersForAll();
        }

        public void OnDequip(PlayerEquipment equipment, ref bool shouldAllow)
        {
            HUDComponent component = equipment.player.GetComponent<HUDComponent>();
            //Console.WriteLine("OnDequip - Last hud_hotkey_" + component.lastEquippedID.ToString() + "_active");
            if (component.lastEquippedID > 0)
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(equipment.player.channel.owner.playerID.steamID), true, "hud_hotkey_" + component.lastEquippedID.ToString() + "_active", false);
            component.lastEquippedID = 0;
        }

        /*public void OnHotkeyUpdate(Player player, bool isFull)
        {
            HUDComponent hudComponent = player.GetComponent<HUDComponent>();
            for (int i = 0; i < 6; i++)
            {
                HotKeySimple hk_info = hudComponent.hotkeys.Find(x => x.hk_id == i);
                if (hk_info == null)
                {
                    break;
                }
                if (!hk_info.isWaitForEdit && !isFull) continue;
                byte index = player.inventory.getIndex(2, Convert.ToByte(i*2), 0);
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
                ItemJar jar = player.inventory.getItem(2, index);
                if (jar == null)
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
                if (asset.type == EItemType.GUN && GunHelper.TryParseGunMeta(jar.item.state, out GunHelper.GunMeta meta))
                {
                    ItemGunAsset gunAsset = (ItemGunAsset)asset;
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_barrel", gunAsset.hasBarrel);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_scope", gunAsset.hasSight);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_grip", gunAsset.hasGrip);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_tactical", gunAsset.hasTactical);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_modules", true);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_barrel_trigger", meta.Barrel != 0 && meta.Barrel != ushort.MaxValue);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_scope_trigger", meta.Sight != 0 && meta.Sight != ushort.MaxValue);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_grip_trigger", meta.Grip != 0 && meta.Grip != ushort.MaxValue);
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_tactical_trigger", meta.Tactical != 0 && meta.Tactical != ushort.MaxValue);
                }
                else
                    EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_modules", false);
                hk_info.isWaitForEdit = false;
            }


            void HotKeyClear(int i)
            {
                if (i < 0 || i > 5) return;
                HotKeySimple hk_info = hudComponent.hotkeys.Find(x => x.hk_id == i);
                if (hk_info == null) return;
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_image", false);
                EffectManager.sendUIEffectImageURL(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_text", "");
                EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "hud_hotkey_" + (i + 1).ToString() + "_modules", false);
                hk_info.quality.ChangeCount(player, 0);
                hk_info.id = 0;
                hk_info.isWaitForEdit = false;
            }
        }*/

        public void OnHotkeyUpdate(Player player, bool isFull)
        {
            HUDComponent hudComponent = player.GetComponent<HUDComponent>();
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);

            for (int i = 0; i < 6; i++)
            {
                HotKeySimple hk_info = hudComponent.hotkeys.Find(l => l.hk_id == i);
                if (hk_info == null) continue; // не break — иначе справа слоты не обновятся

                if (!hk_info.isWaitForEdit && !isFull) continue;

                byte page = 2, x = (byte)(i * 2), y = 0;
                byte index = player.inventory.getIndex(page, x, y);

                if (index == byte.MaxValue)
                {
                    HotKeyClear(i);
                    continue;
                }

                ItemJar jar = player.inventory.getItem(page, index);
                if (jar == null)
                {
                    HotKeyClear(i);
                    continue;
                }

                ItemAsset asset = jar.GetAsset();
                if (asset == null)
                {
                    HotKeyClear(i);
                    continue;
                }

                // держим hk_info в актуальном состоянии
                hk_info.id = jar.item.id;

                string pref = "hud_hotkey_" + (i + 1);

                string image = IconHelper.GetIcon(jar.item.id, Plugin.Instance.Configuration.Instance.LinkImageLoader);

                // иконка
                if (hk_info.imagelink != image)
                {
                    EffectManager.sendUIEffectImageURL(UIKey, conn, true, pref + "_image", image);
                    EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_image", true);
                    hudComponent.hotkeys.Find(l => l.hk_id == i).id = jar.item.id;
                    hudComponent.hotkeys.Find(l => l.hk_id == i).imagelink = image;
                }

                // шкала качества
                if (hk_info.quality._current != jar.item.quality) hk_info.quality.ChangeCount(player, jar.item.quality);

                // подпись (xN)
                bool isGun =
                    asset.type == EItemType.GUN;
                bool isConsumable =
                    asset.type == EItemType.REFILL ||
                    asset.type == EItemType.SUPPLY ||
                    asset.type == EItemType.MAGAZINE;

                string amountText = "";
                if (isGun)
                {
                    // защита от выхода за пределы state
                    byte ammo = (jar.item.state != null && jar.item.state.Length > 10) ? jar.item.state[10] : (byte)0;
                    amountText = "" + (int)ammo;
                }
                else if (isConsumable)
                {
                    amountText = "" + (int)jar.item.amount;
                }
                if (hk_info.amount != amountText)
                {
                    EffectManager.sendUIEffectText(UIKey, conn, true, pref + "_text", amountText);
                    hudComponent.hotkeys.Find(l => l.hk_id == i).amount = amountText;
                }

                // блок модулей для оружия
                bool showModules = false;
                bool barrelOn = false, sightOn = false, gripOn = false, tacticalOn = false;

                if (isGun)
                {
                    if (asset is ItemGunAsset gunAsset)
                    {
                        showModules = true;

                        // наличие слотов у оружия
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_barrel", gunAsset.hasBarrel);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_scope", gunAsset.hasSight);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_grip", gunAsset.hasGrip);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_tactical", gunAsset.hasTactical);

                        if (GunHelper.TryParseGunMeta(jar.item.state, out GunHelper.GunMeta meta))
                        {
                            barrelOn = meta.Barrel != 0 && meta.Barrel != ushort.MaxValue;
                            sightOn = meta.Sight != 0 && meta.Sight != ushort.MaxValue;
                            gripOn = meta.Grip != 0 && meta.Grip != ushort.MaxValue;
                            tacticalOn = meta.Tactical != 0 && meta.Tactical != ushort.MaxValue;
                        }
                    }
                }

                    EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_modules", showModules);
                    if (showModules)
                    {
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_barrel_trigger", barrelOn);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_scope_trigger", sightOn);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_grip_trigger", gripOn);
                        EffectManager.sendUIEffectVisibility(UIKey, conn, true, pref + "_tactical_trigger", tacticalOn);
                    }

                hk_info.isWaitForEdit = false;
            }

            // локальная функция — очистка слота HUD
            void HotKeyClear(int i)
            {
                if (i < 0 || i > 5) return;

                HotKeySimple hk_info = hudComponent.hotkeys.Find(x => x.hk_id == i);
                if (hk_info == null) return;

                var conn2 = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
                string pref = "hud_hotkey_" + (i + 1);

                // прячем картинку
                EffectManager.sendUIEffectVisibility(UIKey, conn2, true, pref + "_image", false);
                hudComponent.hotkeys.Find(l => l.hk_id == i).imagelink = "";
                // чистим текст (НЕ через ImageURL)
                EffectManager.sendUIEffectText(UIKey, conn2, true, pref + "_text", "");
                hudComponent.hotkeys.Find(l => l.hk_id == i).amount = "";
                // прячем блок модулей
                EffectManager.sendUIEffectVisibility(UIKey, conn2, true, pref + "_modules", false);
                // снимаем возможную подсветку “active”
                EffectManager.sendUIEffectVisibility(UIKey, conn2, true, pref + "_active", false);

                hk_info.quality.ChangeCount(player, 0);
                hk_info.id = 0;
                hk_info.isWaitForEdit = false;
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
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(player.CSteamID), true, "hud_main_blood_text_percent", BleedTimeHelper.GetBleedSecondsLeft(player.Player).ToString("0"));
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

        private void UpdatePlayersCountersForAll()
        {
            int online = Provider.clients.Count; // без LINQ
            int sleepers = Plugin.Instance.sleepingModule?.sleepers?.Count ?? 0;

            foreach (var sp in Provider.clients)
            {
                var conn = Provider.findTransportConnection(sp.playerID.steamID);

                // на всякий случай синхронизируем видимость блока
                bool show = !Plugin.Instance.Configuration.Instance.isVanilla;
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_players", show);

                if (!show) continue;

                EffectManager.sendUIEffectText(UIKey, conn, true, "hud_players_online_count", online.ToString());
                EffectManager.sendUIEffectText(UIKey, conn, true, "hud_players_sleep_count", sleepers.ToString());
            }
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
            var cc = player.GetComponent<CraftComponent>();
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);

            // скрыть предыдущую плашку, если была
            if (cc.craftLevel > 0)
                EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_workbench" + cc.craftLevel, false);

            // сохранить НОВЫЙ уровень
            cc.craftLevel = level;

            // показать актуальную плашку
            EffectManager.sendUIEffectVisibility(UIKey, conn, true, "hud_main_workbench" + level, level > 0);
        }

        internal void SendMessage(Player p, string v)
        {
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel", false);
            EffectManager.sendUIEffectText(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel_text", v);
            EffectManager.sendUIEffectVisibility(UIKey, Provider.findTransportConnection(p.channel.owner.playerID.steamID), true, "hud_hotkey_infopanel", true);
        }
    }
}
