using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using DRustSystem.Component;
using DRustSystem.Helpers;
using Rocket.API;
using Rocket.Core.Assets;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using UnityEngine.Assertions;

namespace DRustSystem.Modules.Respawn
{
    public class RespawnModule
    {
        public RespawnConfig config = null;
        public List<BedPosition> BedPositions = null;
        public RespawnUIEffect uicontroller = null;

        public RespawnModule()
        {
            config = XMLBaseStorage.LoadRespawns();
            uicontroller = new RespawnUIEffect();
            Rocket.Unturned.U.Events.OnPlayerConnected += OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected += OnDisconnect;
            BarricadeManager.onDeployBarricadeRequested += OnDeploy;
            BarricadeManager.onDamageBarricadeRequested += OnDamage;
            BarricadeManager.onBarricadeSpawned += OnSpawn;
            BarricadeDrop.OnSalvageRequested_Global += OnSalvage;
            UnturnedPlayerEvents.OnPlayerUpdateGesture += OnGesture;
            EffectManager.onEffectButtonClicked += uicontroller.OnUI;
            EffectManager.onEffectTextCommitted += uicontroller.OnUIText;
            PlayerLife.onPlayerDied += OnDeath;
            BedPositions = new List<BedPosition>();
            Rocket.Core.Logging.Logger.Log("Respawn Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            XMLBaseStorage.SaveRespawns(config);
            Rocket.Unturned.U.Events.OnPlayerConnected -= OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= OnDisconnect;
            BarricadeManager.onDeployBarricadeRequested -= OnDeploy;
            BarricadeManager.onDamageBarricadeRequested -= OnDamage;
            BarricadeDrop.OnSalvageRequested_Global -= OnSalvage;
            UnturnedPlayerEvents.OnPlayerUpdateGesture -= OnGesture;
            EffectManager.onEffectButtonClicked -= uicontroller.OnUI;
            EffectManager.onEffectTextCommitted -= uicontroller.OnUIText;
            PlayerLife.onPlayerDied -= OnDeath;
            PlayerLife.OnRevived_Global -= OnRevive;
            uicontroller = null;
            Rocket.Core.Logging.Logger.Log("Respawn Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnRevive(PlayerLife life)
        {
            Modify(UnturnedPlayer.FromPlayer(life.player));
        }

        private void OnDisconnect(UnturnedPlayer player)
        {
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowDeathMenu, false);
            Modify(player);
        }

        private void OnConnect(UnturnedPlayer player)
        {
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.ShowDeathMenu, false);
            Modify(player);
        }

        private void Modify(UnturnedPlayer player)
        {
            byte x, y;
            RespawnPlayerInfo.GetBestPocket(player, out x, out y);
            if (x == 0 || y == 0)
                return;

            var items = player.Player.inventory.items[2];
            if (items.height != y || items.width != x)
                items.resize((byte)x, (byte)y);
        }

        private void OnGesture(UnturnedPlayer player, UnturnedPlayerEvents.PlayerGesture gesture)
        {
            if (gesture == UnturnedPlayerEvents.PlayerGesture.InventoryOpen)
            { Modify(player); return; }
            if (gesture != UnturnedPlayerEvents.PlayerGesture.Point && gesture != UnturnedPlayerEvents.PlayerGesture.PunchLeft && gesture != UnturnedPlayerEvents.PlayerGesture.PunchRight) return;
            BarricadeData data;
            BarricadeDrop drop;
            Transform transform = RaycastHelper.GetBarricadeTransform(player.Player, out data, out drop);
            if (transform == null) return;
            if (!BedPositions.Exists(x => x.bedPosition == data.point)) return;
            BedPosition bp = BedPositions.Find(x => x.bedPosition == data.point);
            OpenBedMenu(player, bp);
        }

        private void OpenBedMenu(UnturnedPlayer player, BedPosition bp)
        {
            if (config.BedUI <= 10) return;
            player.GetComponent<RespawnComponent>().currentBedPosition = bp;
            EffectManager.sendUIEffect(config.BedUI, config.BedUIKey, Provider.findTransportConnection(player.CSteamID), true);
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            if (bp.isClaimed && bp.playerid == player.CSteamID.m_SteamID)
            {
                EffectManager.sendUIEffectVisibility(config.BedUIKey, Provider.findTransportConnection(player.CSteamID), true, "bed_unclaim", true);
                EffectManager.sendUIEffectVisibility(config.BedUIKey, Provider.findTransportConnection(player.CSteamID), true, "bed_rename", true);
                return;
            }
            if (!bp.isClaimed)
            {
                EffectManager.sendUIEffectVisibility(config.BedUIKey, Provider.findTransportConnection(player.CSteamID), true, "bed_claim", true);
                return;
            }
            return;
        }

        private void CloseBedMenu(UnturnedPlayer player)
        {
            player.GetComponent<RespawnComponent>().currentBedPosition = null;
            player.Player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            EffectManager.askEffectClearByID(config.BedUI, Provider.findTransportConnection(player.CSteamID));
            return;
        }

        private void OnSalvage(BarricadeDrop barricade, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            UnturnedPlayer unturnedPlayer = UnturnedPlayer.FromSteamPlayer(instigatorClient);
            if (barricade.asset.build != EBuild.BED) return;
            foreach (SteamPlayer sp in Provider.clients)
                if (sp.player.GetComponent<RespawnComponent>().currentBedPosition == BedPositions.Find(x => x.bedPosition == barricade.GetServersideData().point)) CloseBedMenu(UnturnedPlayer.FromSteamPlayer(sp));
            BedPositions.RemoveAll(x => x.bedPosition == barricade.GetServersideData().point);
            shouldAllow = true;
            return;
        }

        private void OnSpawn(BarricadeRegion region, BarricadeDrop drop)
        {
            BarricadeData data = drop.GetServersideData();
            var p = PlayerTool.getPlayer(new CSteamID(data.owner));
            if (!p) return;
            if (!(drop.interactable is InteractableBed)) return;
            BedPositions.Add(new BedPosition
            {
                bedID = drop.asset.id,
                lastSpawnTime = DateTime.UtcNow,
                bedName = drop.asset.itemName,
                bedPosition = data.point,
                isClaimed = p,
                map_x = GetXBed(data.point),
                map_y = GetYBed(data.point),
                playerid = p ? data.owner : 0
            });
            if (p) ChatManager.serverSendMessage("Вы поставили спальник", Color.yellow, null, p.channel.owner, EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
        }

        private void OnDamage(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            UnturnedPlayer unturnedPlayer = UnturnedPlayer.FromCSteamID(instigatorSteamID);
            BarricadeDrop barricadeByRootTransform = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            BarricadeManager.tryGetRegion(barricadeTransform, out byte _, out byte _, out ushort _, out BarricadeRegion _);
            BarricadeData data = barricadeByRootTransform.GetServersideData();
            if (barricadeByRootTransform.asset.build != EBuild.BED) return;
            if (damageOrigin == EDamageOrigin.Punch)
            {
                shouldAllow = false;
                return;
            }
            if ((int)data.barricade.health - (int)pendingTotalDamage <= 0)
            {
                foreach (SteamPlayer sp in Provider.clients)
                    if (sp.player.GetComponent<RespawnComponent>().currentBedPosition == BedPositions.Find(x => x.bedPosition == barricadeByRootTransform.GetServersideData().point)) CloseBedMenu(UnturnedPlayer.FromSteamPlayer(sp));
                BedPositions.RemoveAll(x => x.bedPosition == data.point);
                shouldAllow = true;
                return;
            }

        }

        private void OnDeploy(Barricade barricade, ItemBarricadeAsset asset, Transform hit, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            if (asset.build != EBuild.BED) return;
            ulong nowOwner = owner;
            UnityEngine.Vector3 pos = point;
            if (!Provider.clients.Exists(x => x.playerID.steamID.m_SteamID == nowOwner))
            {
                // Добавить сохранение
                shouldAllow = true;
                return;
            }
            SteamPlayer sp = Provider.clients.Find(x => x.playerID.steamID.m_SteamID == nowOwner);
            List<BedPosition> ownerBeds = BedPositions.FindAll(x => x.isClaimed && x.playerid == nowOwner);
            int countNow = ownerBeds.Count;
            if (countNow >= config.maxHouseCount)
            {
                ChatManager.serverSendMessage("Вы достигли максимального количества кроватей", Color.yellow, null, sp, EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
                shouldAllow = false;
                return;
            }
            if (ownerBeds.Exists(x => UnityEngine.Vector3.Distance(pos, x.bedPosition) <= config.minRadius))
            {
                ChatManager.serverSendMessage("Данная кровать находится слишком близко к одной из ваших кроватей", Color.yellow, null, sp, EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
                shouldAllow = false;
                return;
            }
            shouldAllow = true;
            return;
        }

        private string GetTime(float craftSeconds)
        {
            return (((int)craftSeconds / 3600) > 0 ? ((int)craftSeconds / 3600).ToString("00") + "ч" : "") + ((((int)craftSeconds % 3600) / 60) > 0 ? (((int)craftSeconds % 3600) / 60).ToString("00") + "м" : "") + ((int)craftSeconds % 60).ToString("00")+"c";
        }

        private int GetYBed(UnityEngine.Vector3 pos)
        {
            return Convert.ToInt32((config.maxY + pos.z) / ((config.maxY - config.minY) / config.maxSectors));
        }

        private int GetXBed(UnityEngine.Vector3 pos)
        {
            return Convert.ToInt32((config.maxX + pos.x) / ((config.maxX - config.minX) / config.maxSectors));
        }

        public void OnDeath(PlayerLife sender, EDeathCause cause, ELimb limb, CSteamID murderer)
        {
            Player player = sender.player;
            Console.WriteLine("DeadMenu - Start");
            ClearAllUI(sender);
            Console.WriteLine("DeadMenu - All UI Clear");
            player.setPluginWidgetFlag(EPluginWidgetFlags.ShowDeathMenu, false);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            Console.WriteLine("DeadMenu - Set flag");
            string deadName = "МЁРТВ";
            string time = GetTime(Convert.ToSingle((DateTime.Now - player.GetComponent<RespawnComponent>().lastRestart).TotalSeconds));
            player.GetComponent<RespawnComponent>().lifeTime = 0;
            if ((new System.Random()).Next(0, 100) == 69) deadName = "Потрачено, CJ...";
            Console.WriteLine("DeadMenu - Finished with text");
            EffectManager.sendUIEffect(config.RespawnUI, config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true);
            EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_text", deadName);
            EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_alive_text", time);
            Console.WriteLine("DeadMenu - Get time");
            var killer = PlayerTool.getPlayer(murderer);
            if (killer /*&& cause != EDeathCause.SUICIDE -- Add on start*/)
            {
                Console.WriteLine("DeadMenu - Have a killer");
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_line1", true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_line2", true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_killer", true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_distance", true);
                EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_killer_text", killer.channel.owner.playerID.characterName);
                UnturnedPlayer p = UnturnedPlayer.FromPlayer(killer);
                player.GetComponent<RespawnComponent>().killerName = p.DisplayName;
                player.GetComponent<RespawnComponent>().killerSteamID = p.CSteamID.m_SteamID;
                player.GetComponent<RespawnComponent>().killerWeapon = "";
                EffectManager.sendUIEffectImageURL(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_killer_image", p.SteamProfile.AvatarMedium.AbsoluteUri);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_report", true);
                float distance = UnityEngine.Vector3.Distance(player.transform.position, p.Position);
                EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_distance_text", distance.ToString("0.0") + "м");
            }
            if (killer && killer.equipment.itemID > 0)
            {
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, killer.equipment.itemID);
                string wName = asset.itemName;
                string wImage = IconHelper.GetIcon(asset.id, Plugin.Instance.Configuration.Instance.LinkImageLoader);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_weapon", true);
                EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_weapon_text", wName);
                EffectManager.sendUIEffectImageURL(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_head_info_weapon_image", wImage);
            }
            UnityEngine.Vector3 deadPos = player.transform.position;
            int x = GetXBed(deadPos);
            int y = GetYBed(deadPos);
            Console.WriteLine("DeadMenu - Get dead pos X" + x + " Y" + y);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_point", true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_icon", true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_icon_16", true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "X" + x.ToString(), true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Y" + y.ToString(), true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_point", false);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "X" + x.ToString(), false);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Y" + y.ToString(), false);
            LoadInfo(player);
            player.GetComponent<RespawnComponent>().isDeadUI = true;
        }

        private void ClearAllUI(PlayerLife sender)
        {
            if (sender.player.GetComponent<BuildComponent>().isUI) Plugin.Instance.buildingModule.CloseUI(sender.player);
            if (sender.player.GetComponent<LockerComponent>().isUI) Plugin.Instance.lockerModule.CloseUI(sender.player);
            if (sender.player.GetComponent<UIComponent>().isUI) Plugin.Instance.craftModule.CloseUI(sender.player);
            //if (sender.player.GetComponent<RecycleComponent>().isStoring) ;
        }

        private void LoadInfo(Player player)
        {
            player.GetComponent<RespawnComponent>().availableBeds = BedPositions.FindAll(xm => xm.playerid == player.channel.owner.playerID.steamID.m_SteamID && xm.isClaimed);
            float getmin = RespawnPlayerInfo.GetMinBedReload(player);
            Console.WriteLine("DeadMenu - Get house");
            for (int i = 0; i < player.GetComponent<RespawnComponent>().availableBeds.Count; i++)
            {
                BedPosition bed = player.GetComponent<RespawnComponent>().availableBeds[i];
                Console.WriteLine("DeadMenu - Bed" + i + " X" + bed.map_x + " Y" + bed.map_y);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i+1).ToString(), true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_home_" + (i + 1).ToString(), true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "X" + bed.map_x.ToString(), true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Y" + bed.map_y.ToString(), true);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "X" + bed.map_x.ToString(), false);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "Y" + bed.map_y.ToString(), false);
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_home_" + (i + 1).ToString(), false);
                    EffectManager.sendUIEffectImageURL(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "spawn_item_icon_" + (i + 1).ToString(), IconHelper.GetIcon(bed.bedID, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                int timeLast = Convert.ToInt32((DateTime.Now - (bed.lastSpawnTime.AddSeconds(Convert.ToSingle(getmin)))).TotalSeconds);
                if (timeLast <= 0)
                {
                    Console.WriteLine("DeadMenu - House allow");
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "spawn_icon_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "noneactive_icon_" + (i + 1).ToString(), false);
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "spawn_button_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectImageURL(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString() + "_icon", IconHelper.GetIcon(bed.bedID, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                    EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString() + "_text", bed.bedName);
                }
                else
                {
                    Console.WriteLine("DeadMenu -  House disallow");
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "spawn_icon_" + (i + 1).ToString(), false);
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "noneactive_icon_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "spawn_button_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "noneactive_timer_" + (i + 1).ToString(), timeLast + "с");
                    EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString(), true);
                    EffectManager.sendUIEffectImageURL(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString() + "_icon", IconHelper.GetIcon(bed.bedID, Plugin.Instance.Configuration.Instance.LinkImageLoader));
                    EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_foot_house_" + (i + 1).ToString() + "_text", bed.bedName + " (" + timeLast + "с)");
                }
            }
            for (int i = 0; i < player.GetComponent<RespawnComponent>().availableBeds.Count; i++)
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_home_" + (i + 1).ToString(), true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_point", true);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "dead_map_point", false);
        }

        public void RespawnPlayer(UnturnedPlayer UP)
        {
            if (!UP.GetComponent<RespawnComponent>().isDeadUI) return;
            EffectManager.askEffectClearByID(config.RespawnUI, Provider.findTransportConnection(UP.CSteamID));
            UP.Player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            UP.Player.life.ReceiveRespawnRequest(false);
            UP.Player.life.sendRespawn(false);
            UP.GetComponent<RespawnComponent>().availableBeds = new List<BedPosition>();
            UP.GetComponent<RespawnComponent>().isDeadUI = false;
            RespawnPlayerInfo.GetItems(UP);
        }

        internal void RespawnHomePlayer(UnturnedPlayer UP, BedPosition bp)
        {
            if (!UP.GetComponent<RespawnComponent>().isDeadUI) return;
            if (!BedPositions.Exists(x => x.playerid == UP.CSteamID.m_SteamID && x.isClaimed && x.map_x == bp.map_x && x.map_y == bp.map_y))
            {
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_error", true);
                EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_error_text", "Данная кровать повреждена или изчезла. Выберите другую");
                return;
            }
            EffectManager.askEffectClearByID(config.RespawnUI, Provider.findTransportConnection(UP.CSteamID));
            UP.Player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            UP.Player.life.ReceiveRespawnRequest(false);
            UP.Player.life.sendRespawn(false);
            UnityEngine.Vector3 pos = bp.bedPosition;
            pos.y += 2;
            UP.Teleport(pos, 0f);
            UP.GetComponent<RespawnComponent>().availableBeds = new List<BedPosition>();
            UP.GetComponent<RespawnComponent>().isDeadUI = false;
        }

        internal void SendReportMenu(UnturnedPlayer UP)
        {
            if (!UP.GetComponent<RespawnComponent>().isDeadUI) return;
            if (UP.GetComponent<RespawnComponent>().killerReportText.Count() < 4)
            {
                EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_error", true);
                EffectManager.sendUIEffectText(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_error_text", "Для жалобы нужно минимум 4 символа текста");
            } 
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_head_report", false);
            EffectManager.sendUIEffectVisibility(config.RespawnUIKey, Provider.findTransportConnection(UP.CSteamID), true, "dead_head_report_window", false);
            foreach (SteamPlayer sp in Provider.clients)
            {
                if (UnturnedPlayer.FromSteamPlayer(sp).HasPermission("admin.report")) continue;
                ChatManager.serverSendMessage("Игрок '" + UP.DisplayName + "' пожаловался на игрока '" + UP.GetComponent<RespawnComponent>().killerName + "'", Color.yellow, null, sp, EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
                ChatManager.serverSendMessage("SteamID нарушителя: " + UP.GetComponent<RespawnComponent>().killerSteamID.ToString(), Color.yellow, null, sp, EChatMode.SAY, Plugin.Instance.Configuration.Instance.LinkImage, true);
            }
        }
    }

    public class BedPosition
    {
        public ulong playerid;
        public bool isClaimed;
        public string bedName;
        public UnityEngine.Vector3 bedPosition;
        public ushort bedID;
        public DateTime lastSpawnTime;
        public int map_x;
        public int map_y;
    }
}
