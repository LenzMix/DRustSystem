using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using Rocket.Core.Assets;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Building
{
    public class BuildingModule
    {
        public BuildingConfig config = null;
        public Coroutine damageStructureCoroutine = null;
        public BuildingUIController UIController = null;
        
        public List<BarricadeDrop> newBarricades = new List<BarricadeDrop>();
        public List<StructureDrop> newStructures = new List<StructureDrop>();

        public BuildingModule()
        {
            config = XMLBaseStorage.LoadBuildings();
            newBarricades = new List<BarricadeDrop>();
            newStructures = new List<StructureDrop>();
            StructureDrop.OnSalvageRequested_Global += OnSalvage;
            StructureManager.onDamageStructureRequested += OnUseRepair;
            StructureManager.onDeployStructureRequested += OnStructureBuild;
            BarricadeManager.onDeployBarricadeRequested += OnBarricadeBuild;
            PlayerAnimator.OnLeanChanged_Global += OnLean;
            UIController = new BuildingUIController();
            EffectManager.onEffectButtonClicked += UIController.OnButton;
            damageStructureCoroutine = Plugin.Instance.StartCoroutine(DamageStructuresRutine());
            Rocket.Core.Logging.Logger.Log("Building Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            config = null;
            StructureDrop.OnSalvageRequested_Global -= OnSalvage;
            StructureManager.onDamageStructureRequested -= OnUseRepair;
            StructureManager.onDeployStructureRequested -= OnStructureBuild;
            BarricadeManager.onDeployBarricadeRequested -= OnBarricadeBuild;
            PlayerAnimator.OnLeanChanged_Global -= OnLean;
            Plugin.Instance.StopCoroutine(damageStructureCoroutine);
            EffectManager.onEffectButtonClicked -= UIController.OnButton;
            UIController = null;
            Rocket.Core.Logging.Logger.Log("Buildings Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnLean(PlayerAnimator animator)
        {
            if (!animator.leanRight) return;
            if (config.buildClasses.Exists(x => x.buildabable.Contains(animator.player.equipment.itemID)))
            {
                OpenBuildUI(animator.player);
                return;
            }
            if (config.upgradeTools.Contains(animator.player.equipment.itemID))
            {
                OpenUpdateUI(animator.player);
                return;
            }
        }

        private void OpenUpdateUI(Player player)
        {
            StructureDrop drop;
            StructureData data;
            Transform transform = RaycastHelper.GetStructureTransform(player, out data, out drop);
            if (drop == null) return;
            BuildComponent component = player.GetComponent<BuildComponent>();
            if (component.isUI) return;
            if (transform == null) return;
            if (data == null) return;
            if (!isAllowBuild(player, data.point))
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данная структура не является вашей!");
                return;
            }
            BuildClass buildClass = config.buildClasses.Find(x => x.buildabable.Contains(drop.asset.id));
            if (buildClass == null) return;
            List<BuildItem> items = config.structureItems.FindAll(x => buildClass.buildabable.Contains(drop.asset.id));
            BuildItem currentItem = items.Find(x => x.id == drop.asset.id);
            if (currentItem == null) return;
            int currentLevel = GetLevel(currentItem.buildLevel);
            EffectManager.sendUIEffect(config.UpgradeUIID, config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            for (int i = 1; i < 5; i++)
            {
                BuildItem item = items.Find(x => x.buildLevel == GetELevel(i));
                if (currentLevel <= i || item == null)
                    EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "upgrade_" + GetUpgradeButtonName(currentLevel) + "_button", false);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_inner_button_" + GetUpgradeButtonName(currentLevel) + "_cost", NeedHelper.GetNeedText(item.needs));

            }
            component.isUI = true;
            component.transform = transform;
        }

        public string GetUpgradeButtonName(int currentLevel)
        {
            if (currentLevel == 1) return "wood";
            if (currentLevel == 2) return "stone";
            if (currentLevel == 3) return "metal";
            if (currentLevel == 4) return "top";
            return "";
        }

        public int GetUpgradeButtonInt(string currentLevel)
        {
            if (currentLevel == "wood") return 1;
            if (currentLevel == "stone") return 2;
            if (currentLevel == "metal") return 3;
            if (currentLevel == "top") return 4;
            return 0;
        }

        private void OpenBuildUI(Player player)
        {
            if (!config.buildClasses.Exists(x => x.buildabable.Contains(player.equipment.itemID))) return;
            BuildComponent component = player.GetComponent<BuildComponent>();
            if (component.isUI) return;
            component.isUI = true;
            EffectManager.sendUIEffect(config.BuildUIID, config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            foreach (BuildClass buildClass in config.buildClasses)
            {
                BuildItem buildItem = config.structureItems.Find(x => buildClass.buildabable.Contains(x.id) && x.buildLevel == EBuildLevel.basic);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_inner_button_" + buildClass.UIButton + "_cost", buildItem == null ? "Недоступно" : NeedHelper.GetNeedText(buildItem.needs));
            }
            component.isUI = true;

        }

        public void SelectBuildItem(Player player, string UIName)
        {
            BuildClass buildClass = config.buildClasses.Find(x1 => x1.buildabable.Contains(player.equipment.itemID));
            if (buildClass == null)
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данный тип сейчас недоступен");
                return;
            }
            BuildItem item = config.structureItems.Find(x1 => buildClass.buildabable.Contains(x1.id) && x1.buildLevel == EBuildLevel.basic);
            if (item == null)
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данный тип сейчас недоступен");
                return;
            }
            byte amount = 1;
            byte quality = 100;
            ItemJar itemJar = player.inventory.getItem(player.equipment.equippedPage, player.inventory.getIndex(player.equipment.equippedPage, player.equipment.equipped_x, player.equipment.equipped_y));
            amount = itemJar.item.amount;
            quality = itemJar.item.quality;
            byte page = player.equipment.equippedPage;
            byte x = player.equipment.equipped_x;
            byte y = player.equipment.equipped_y;
            byte rot = itemJar.rot;
            player.inventory.ReceiveItemRemove(page, x, y);
            player.inventory.tryAddItem(new SDG.Unturned.Item(item.id, amount, quality), x, y, page, rot);
            player.equipment.ReceiveEquipRequest(page,x,y);
        }

        public void CloseUI(Player player)
        {
            EffectManager.askEffectClearByID(config.BuildUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID));
            EffectManager.askEffectClearByID(config.UpgradeUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID));
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            player.GetComponent<BuildComponent>().isUI = false;
            player.GetComponent<BuildComponent>().transform = null;
        }

        private void OnBarricadeBuild(Barricade barricade, ItemBarricadeAsset asset, Transform hit, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            UnityEngine.Vector3 pos = point;
            var player = PlayerTool.getPlayer(new CSteamID(owner));
            if (!player) return;
            if (!isAllowBuild(player, pos))
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Нельзя поставить структуру на вражеской территории");
                return;
            }
            if (config.shelfs.Contains(asset.id))
            {
                BarricadeDrop drop = UnautorizedShelfNearest(player, pos, config.sheldRadius * 2);
                if (drop != null)
                    if (isAllowBuild(player, pos))
                    {
                        shouldAllow = false;
                        if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Территория нового шкафа пересекается с чужой территорией");
                        return;
                    }
            }
            shouldAllow = true;
        }

        private void OnStructureBuild(Structure structure, ItemStructureAsset asset, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            UnityEngine.Vector3 pos = point;
            var player = PlayerTool.getPlayer(new CSteamID(owner));
            if (!player) return;
            if (isAllowBuild(player,pos))
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Нельзя поставить структуру на вражеской территории");
                return;
            }
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(asset.id));
            if (classBuild == null) return;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == asset.id);
            if (currentItem == null) return;
            if (currentItem.buildLevel != EBuildLevel.basic)
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Неизвестная структура. [E] - Выбрать структуру");
                return;
            }
            List<Need> needsForRepair = currentItem.needs;
            if (!NeedHelper.isNeedsExists(player, needsForRepair))
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Недостаточно ресурсов");
                return;
            }
            if (!NeedHelper.RemoveNeeds(player, needsForRepair))
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Недостаточно ресурсов");
                return;
            }
            shouldAllow = true;
        }

        private void OnUseRepair(CSteamID instigatorSteamID, Transform structureTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            var player = PlayerTool.getPlayer(instigatorSteamID);
            if (!player) return;
            if (!config.repairTools.Contains(player.equipment.itemID)) return;
            shouldAllow = false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            BuildItem item = config.structureItems.Find(x => x.id == drop.asset.id);
            if (item == null) return;
            List<Need> needsForRepair = item.costPerFix;
            if (!NeedHelper.isNeedsExists(player, needsForRepair)) return;
            if (!NeedHelper.RemoveNeeds(player, needsForRepair)) return;
            drop.GetServersideData().structure.askRepair(Convert.ToUInt16(item.repairPerUse));
        }

       public bool TryUpgrade(Player player, Transform structureTransform, EBuildLevel elevel)
        {
            if (!config.upgradeTools.Contains(player.equipment.itemID)) return false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            if (drop == null) return false;
            if (!isAllowBuild(player, drop.GetServersideData().point)) return false;
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(drop.asset.id));
            if (classBuild == null) return false;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == drop.asset.id);
            if (currentItem == null) return false;
            BuildItem targetItem = config.structureItems.Find(x1 => x1.buildLevel == elevel && classBuild.buildabable.Contains(x1.id));
            if (targetItem == null) return false;
            int currentLevel = GetLevel(currentItem.buildLevel);
            int targetLevel = GetLevel(elevel);
            if (currentLevel >= targetLevel) return false;

            List<Need> needsForRepair = targetItem.needs;
            if (!NeedHelper.isNeedsExists(player, needsForRepair)) return false;
            if (!NeedHelper.RemoveNeeds(player, needsForRepair)) return false;

            byte x, y;
            StructureRegion region;
            if (!StructureManager.tryGetRegion(structureTransform, out x, out y, out region)) return false;

            StructureData data = drop.GetServersideData();
            UnityEngine.Vector3 point = data.point;
            UnityEngine.Quaternion rotation = data.rotation;

            if (!StructureManager.dropReplicatedStructure(new Structure(Assets.find(EAssetType.ITEM, targetItem.id) as ItemStructureAsset, (Assets.find(EAssetType.ITEM, targetItem.id) as ItemStructureAsset).health), point, rotation, player.channel.owner.playerID.steamID.m_SteamID, player.quests.groupID.m_SteamID)) return false;

            StructureManager.destroyStructure(drop, x, y, new UnityEngine.Vector3(0, 0, 0));

            return true;
        }

        public bool TryDestroy(Player player, Transform structureTransform)
        {
            if (!config.upgradeTools.Contains(player.equipment.itemID)) return false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            if (drop == null) return false;
            if (!isAllowBuild(player, drop.GetServersideData().point)) return false;
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(drop.asset.id));
            if (classBuild == null) return false;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == drop.asset.id);
            if (currentItem == null) return false;
            List<Need> needs = currentItem.needs;
            NeedHelper.GiveNeeds(drop.GetServersideData().point, needs, currentItem.destroyMultipe);

            byte x, y;
            StructureRegion region;
            if (!StructureManager.tryGetRegion(structureTransform, out x, out y, out region)) return false;

            StructureManager.destroyStructure(drop, x, y, new UnityEngine.Vector3(0, 0, 0));

            return true;
        }

        public bool isAutorizedShelfNear(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                if (Plugin.Instance.lockerModule == null)
                {
                    BarricadeData data = drop.GetServersideData();
                    if (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID) return true;
                }
                else
                    if (Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))) return true;
            }
            return false;
        }

        public bool isUnautorizedShelfNear(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                if (Plugin.Instance.lockerModule == null)
                {
                    BarricadeData data = drop.GetServersideData();
                    if (data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID) return true;
                }
                else
                    if (Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))) return true;
            }
            return false;
        }

        public BarricadeDrop AutorizedShelfNearest(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(player.transform.position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID))
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            return nearestDrop;
        }

        public BarricadeDrop UnautorizedShelfNearest(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(player.transform.position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID)
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            return nearestDrop;
        }

        public BarricadeDrop AutorizedShelfNearest(Player player, UnityEngine.Vector3 position, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID))
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            return nearestDrop;
        }

        public BarricadeDrop UnautorizedShelfNearest(Player player, UnityEngine.Vector3 position, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID)
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            return nearestDrop;
        }

        public bool isAllowBuild(Player player)
        {
            BarricadeDrop enemyDrop = UnautorizedShelfNearest(player, config.sheldRadius);
            if (enemyDrop == null) return true;
            BarricadeDrop allowDrop = AutorizedShelfNearest(player, config.sheldRadius);
            if (allowDrop == null) return false;
            return UnityEngine.Vector3.Distance(enemyDrop.GetServersideData().point, player.transform.position) > UnityEngine.Vector3.Distance(allowDrop.GetServersideData().point, player.transform.position);
        }

        public bool isAllowBuild(Player player, UnityEngine.Vector3 position)
        {
            BarricadeDrop enemyDrop = UnautorizedShelfNearest(player, position, config.sheldRadius);
            if (enemyDrop == null) return true;
            BarricadeDrop allowDrop = AutorizedShelfNearest(player, position, config.sheldRadius);
            if (allowDrop == null) return false;
            return UnityEngine.Vector3.Distance(enemyDrop.GetServersideData().point, position) > UnityEngine.Vector3.Distance(allowDrop.GetServersideData().point, position);
        }

        public int GetLevel(EBuildLevel elevel)
        {
            if (elevel == EBuildLevel.mvk) return 4;
            if (elevel == EBuildLevel.metal) return 3;
            if (elevel == EBuildLevel.stone) return 2;
            if (elevel == EBuildLevel.wood) return 1;
            return 0;
        }

        public EBuildLevel GetELevel(int level)
        {
            if (level == 4) return EBuildLevel.mvk;
            if (level == 3) return EBuildLevel.metal;
            if (level == 2) return EBuildLevel.stone;
            if (level == 1) return EBuildLevel.wood;
            return 0;
        }

        public IEnumerator DamageStructuresRutine()
        {
            while (true)
            {
                Console.WriteLine("Starting damage structures and barricades and get pay");
                DamageAllStructures();
                GetAllShelfPay();
                yield return new WaitForSeconds(600f);
            }
        }

        private void OnSalvage(StructureDrop structure, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            UnturnedPlayer UP = UnturnedPlayer.FromSteamPlayer(instigatorClient);
            if (!UP.GetComponent<PlayerComponent>().isAdminMode) shouldAllow = false;
        }

        public List<BarricadeDrop> GetBarricadesInRadius(UnityEngine.Vector3 point, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(point, radius, search, transforms);
            List<BarricadeDrop> drops = new List<BarricadeDrop>();

            foreach (Transform t in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                if (drop == null) continue;
                if (!config.barricadeItems.Exists(x => x.id == drop.asset.id)) continue;
                drops.Add(drop);
            }

            return drops;
        }

        public List<StructureDrop> GetStructuresInRadius(UnityEngine.Vector3 point, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            StructureManager.getStructuresInRadius(point, radius, search, transforms);
            List<StructureDrop> drops = new List<StructureDrop>();

            foreach (Transform t in transforms)
            {
                StructureDrop drop = StructureManager.FindStructureByRootTransform(t);
                if (drop == null) continue;
                if (!config.structureItems.Exists(x => x.id == drop.asset.id)) continue;
                drops.Add(drop);
            }

            return drops;
        }

        public List<BarricadeDrop> GetShelfs()
        {
            List<BarricadeDrop> drops = new List<BarricadeDrop>();
            foreach (BarricadeRegion region in BarricadeManager.regions)
            {
                List<BarricadeDrop> regionDrops = region.drops.FindAll(x => config.shelfs.Contains(x.asset.id));
                drops.AddRange(regionDrops);
            }
            return drops;
        }

        public List<Need> GetCostByShelf(BarricadeDrop drop)
        {
            List<Need> needs = new List<Need>();
            List<BarricadeDrop> barricadeDrops = GetBarricadesInRadius(drop.model.position, config.sheldRadius);
            List<StructureDrop> structureDrops = GetStructuresInRadius(drop.model.position, config.sheldRadius);
            foreach (BarricadeDrop barricadeDrop in barricadeDrops)
            {
                BuildItem item = config.barricadeItems.Find(x => x.id == barricadeDrop.asset.id);
                if (item == null) continue;
                foreach (Need need in item.costPer10minutes)
                {
                    Need alreadyNeed = needs.Find(x => x.id == need.id);
                    if (alreadyNeed == null)
                        needs.Add(need);
                    else
                        alreadyNeed.count += need.count;
                }
            }
            foreach (StructureDrop structureDrop in structureDrops)
            {
                BuildItem item = config.structureItems.Find(x => x.id == structureDrop.asset.id);
                if (item == null) continue;
                foreach (Need need in item.costPer10minutes)
                {
                    Need alreadyNeed = needs.Find(x => x.id == need.id);
                    if (alreadyNeed == null)
                        needs.Add(need);
                    else
                        alreadyNeed.count += need.count;
                }
            }
            return needs;
        }

        public bool isShelfWork(BarricadeDrop drop)
        {
            if (!(drop.interactable is InteractableStorage)) return false;
            InteractableStorage storage = drop.interactable as InteractableStorage;
            List<Need> needs = GetCostByShelf(drop);
            return NeedHelper.isNeedsExists(storage, needs);
        }

        public void DamageAllStructures()
        {
            DateTime startDateTime = DateTime.Now;
            List<BarricadeDrop> shelfs = GetShelfs().FindAll(x => isShelfWork(x));
            List<StructureDrop> structuresSafe = new List<StructureDrop>();
            List<BarricadeDrop> barricadesSafe = new List<BarricadeDrop>();
            foreach (BarricadeDrop shelf in shelfs)
            {
                structuresSafe.AddRange(GetStructuresInRadius(shelf.GetServersideData().point, config.sheldRadius));
                barricadesSafe.AddRange(GetBarricadesInRadius(shelf.GetServersideData().point, config.sheldRadius));
            }
            List<BarricadeDrop> barricadesDamage = new List<BarricadeDrop>();
            foreach (BarricadeRegion region in BarricadeManager.regions)
            {
                List<BarricadeDrop> regionDrops = region.drops.FindAll(x => config.barricadeItems.Exists(y => y.id == x.asset.id) && !barricadesSafe.Exists(y => y == x) && !newBarricades.Exists(y=> y ==x));
                barricadesDamage.AddRange(regionDrops);
            }
            List<StructureDrop> structuresDamage = new List<StructureDrop>();
            foreach (StructureRegion region in StructureManager.regions)
            {
                List<StructureDrop> regionDrops = region.drops.FindAll(x => config.structureItems.Exists(y => y.id == x.asset.id) && !structuresSafe.Exists(y => y == x) && !newStructures.Exists(y => y == x));
                structuresDamage.AddRange(regionDrops);
            }
            foreach (BarricadeDrop barricade in barricadesDamage)
            {
                BuildItem item = config.barricadeItems.Find(x => x.id == barricade.asset.id);
                barricade.GetServersideData().barricade.askDamage(Convert.ToUInt16(item.damagePerTenMinute));
            }
            foreach (StructureDrop structure in structuresDamage)
            {
                BuildItem item = config.structureItems.Find(x => x.id == structure.asset.id);
                structure.GetServersideData().structure.askDamage(Convert.ToUInt16(item.damagePerTenMinute));
            }
            newBarricades = new List<BarricadeDrop>();
            newStructures = new List<StructureDrop>();
            DateTime endDateTime = DateTime.Now;
            Console.WriteLine("Damage "+(structuresDamage.Count() + barricadesDamage.Count()).ToString()+" builds in" + (endDateTime - startDateTime).TotalMilliseconds.ToString() + " milliseconds");
        }

        public void GetAllShelfPay()
        {
            DateTime startDateTime = DateTime.Now;
            List<BarricadeDrop> shelfs = GetShelfs().FindAll(x => isShelfWork(x));
            foreach (BarricadeDrop shelf in shelfs)
            {
                if (!(shelf.interactable is InteractableStorage)) continue;
                InteractableStorage storage = shelf.interactable as InteractableStorage;
                List<Need> needs = GetCostByShelf(shelf);
                NeedHelper.RemoveNeeds(storage, needs);
            }
            DateTime endDateTime = DateTime.Now;
            Console.WriteLine("Gat pay from "+ shelfs.Count().ToString() + " shelfs in" + (endDateTime - startDateTime).TotalMilliseconds.ToString() + " milliseconds");
        }
    }
}
