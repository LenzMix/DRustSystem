using DRustSystem.Modules.Sleeper;
using HarmonyLib;
using SDG.Framework.Devkit;
using SDG.NetTransport;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using static DRustSystem.Helpers.InventoryHelper;
using static UnityEngine.UI.GridLayoutGroup;

namespace DRustSystem
{
    /*public static class dropStructurePatchMain
    {
        *[HarmonyPatch(typeof(PlayerEquipment), "use")]
        public static class Patch_PlayerEquipment_Use_KeepInHand
        {
            [HarmonyPrefix]
            public static bool Prefix(PlayerEquipment __instance)
            {
                Console.WriteLine("Use Prefix - Start");
                if (!__instance.HasValidUseable) return true;
                Console.WriteLine("Use Prefix - Start Patching");
                var asset = __instance.asset as ItemStructureAsset;
                if (asset == null) return true;
                Console.WriteLine("Use Prefix - It's Structure");
                byte page = __instance.equippedPage;
                byte x = __instance.equipped_x;
                byte y = __instance.equipped_y;
                __instance.ServerEquip(page, x, y);
                return false;
            }
        }

        [HarmonyPatch(nameof(UseableStructure.simulate))]
        public static class Simulate_ConsumeKeepEquipped
        {
            [HarmonyPrefix]
            public static bool Prefix(UseableStructure __instance, uint simulation, bool inputSteady)
            {
                var p = __instance.player;
                // условия из vanilla
                var isUsePlaying = Traverse.Create(__instance).Field("isUseAnimationPlaying").GetValue<bool>();
                var hasFinished = Traverse.Create(__instance).Property("HasFinishedUseAnimation").GetValue<bool>();

                if (!isUsePlaying || !hasFinished)
                    return false;

                p.equipment.isBusy = false;
                if (!Provider.isServer)
                    return false;

                var serverPos = Traverse.Create(__instance).Field("serverPlacementPosition").GetValue<Vector3>();
                var serverYaw = Traverse.Create(__instance).Field("serverPlacementYaw").GetValue<float>();

                if (!IsPendingPositionValid(p, serverPos))
                {
                    // vanilla: dequip(); — мы не декипаем
                    return false;
                }

                string obstructionHint = string.Empty;

                var itemStructureAsset = __instance.equippedStructureAsset;
                bool placed = false;
                if (itemStructureAsset != null)
                {
                    p.sendStat(EPlayerStat.FOUND_BUILDABLES);
                    placed = StructureManager.dropStructure(
                        new Structure(itemStructureAsset, itemStructureAsset.health),
                        serverPos, 0f, serverYaw, 0f,
                        p.channel.owner.playerID.steamID.m_SteamID,
                        p.quests.groupID.m_SteamID);
                }

                if (placed)
                {
                    __instance.player.equipment.use();
                }

                return false; // полностью подменили simulate

                bool IsPendingPositionValid(Player player, Vector3 pendingPlacementPosition)
                {
                    SteamChannel channel = player.channel;
                    if (player.movement.isSafe && player.movement.isSafeInfo.noBuildables)
                    {
                        if (channel.IsLocalPlayer)
                        {
                            PlayerUI.hint(null, EPlayerMessage.SAFEZONE);
                        }

                        return false;
                    }

                    if (!Level.isPointWithinValidHeight(pendingPlacementPosition.y))
                    {
                        PlayerUI.hint(null, EPlayerMessage.BOUNDS);
                        return false;
                    }

                    if (!ClaimManager.checkCanBuild(pendingPlacementPosition, channel.owner.playerID.steamID, player.quests.groupID, isClaim: false))
                    {
                        if (channel.IsLocalPlayer)
                        {
                            PlayerUI.hint(null, EPlayerMessage.CLAIM);
                        }

                        return false;
                    }

                    if (VolumeManager<PlayerClipVolume, PlayerClipVolumeManager>.Get().IsPositionInsideAnyVolume(pendingPlacementPosition))
                    {
                        if (channel.IsLocalPlayer)
                        {
                            PlayerUI.hint(null, EPlayerMessage.BOUNDS);
                        }

                        return false;
                    }

                    if (!LevelPlayers.checkCanBuild(pendingPlacementPosition))
                    {
                        if (channel.IsLocalPlayer)
                        {
                            PlayerUI.hint(null, EPlayerMessage.SPAWN);
                        }

                        return false;
                    }

                    return true;
                }
            }
        }

        /*[HarmonyPatch(typeof(PlayerEquipment), "dequip")]
        public static class Patch_PlayerEquipment_Dequip
        {
            [HarmonyPrefix]
            public static bool Prefix(PlayerEquipment __instance)
            {
                Console.WriteLine("Dequip Prefix - Start Patching");
                var asset = __instance.asset as ItemStructureAsset;
                if (asset == null) return true;
                Console.WriteLine("Dequip Prefix - It's Structure");
                byte page = __instance.equippedPage;
                byte x = __instance.equipped_x;
                byte y = __instance.equipped_y;
                byte index = __instance.player.inventory.getIndex(page, x, y);
                if (index == byte.MaxValue) return true;
                __instance.ServerEquip(__instance.equippedPage, __instance.equipped_x, __instance.equipped_y);
                return false;
            }
        }
    }*/

    [HarmonyPatch(typeof(UseableMelee))]
    public static class Patch_UseableMelee_SecondaryForUpgrade
    {
        [HarmonyPrefix]
        [HarmonyPatch("startSecondary")]
        static bool StartSecondary_OpenUpgradeUI(UseableMelee __instance, ref bool __result)
        {
            var p = __instance.player;
            if (Plugin.Instance.buildingModule.config.upgradeTools.Contains(p.equipment.itemID))
            {
                Plugin.Instance.buildingModule.OpenUpdateUI(p);
                __result = false;
                return false;
            }
            __result = true;
            return true;
        }

        // ----- startPrimary: НЕ декипаем при серверном отказе -----
        [HarmonyPrefix]
        [HarmonyPatch(nameof(UseableMelee.startPrimary))]
        static bool StartPrimary_NoDequip_OnReject(UseableMelee __instance, ref bool __result)
        {
            var p = __instance.player;
            if (p.equipment.isBusy || p.movement.getVehicle() != null)
            {
                __result = true;
                return true; // полностью перехватили
            }

            var tr = Traverse.Create(__instance);

            bool approved = tr.Field("isServerBuildRequestInitiallyApproved").GetValue<bool>();
            bool hasServer = tr.Field("hasServerReceivedBuildRequest").GetValue<bool>();

            if (approved)
            {
                var pos = tr.Field("pendingPlacementPosition").GetValue<Vector3>();
                var yaw = tr.Field("pendingPlacementYaw").GetValue<float>();
                var rotOff = tr.Field("customRotationOffset").GetValue<float>();

                // отправим серверу build-запрос как ванила
                if (p.channel.IsLocalPlayer)
                {
                    var sendBuild = tr.Field("SendBuildStructure").GetValue<ServerInstanceMethod<Vector3, float>>();
                    var getNetId = Traverse.Create((Useable)__instance).Method("GetNetId").GetValue<NetId>();
                    sendBuild?.Invoke(getNetId, ENetReliability.Reliable, pos, yaw + rotOff);
                }

                p.equipment.isBusy = true;

                // PlayUseAnimation()
                tr.Method("PlayUseAnimation").GetValue();

                // расшарим звук/анимацию на клиентов
                if (Provider.isServer)
                {
                    var sendConstruct = tr.Field("SendPlayConstruct").GetValue<ClientInstanceMethod>();
                    var getNetId = Traverse.Create((Useable)__instance).Method("GetNetId").GetValue<NetId>();
                    sendConstruct?.Invoke(getNetId, ENetReliability.Unreliable, p.channel.GatherRemoteClientConnectionsExcludingOwner());
                }
            }
            else if (hasServer)
            {
                // Ванила тут делает dequip(); — мы ЭТО НЕ ДЕЛАЕМ.
                // Можно показать свой HUD-хинт, если хочется.
            }

            __result = true;
            return true;
        }
    }

    [HarmonyPatch(typeof(UseableStructure))]
    public static class Patch_UseableStructure_KeepEquipped
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(UseableStructure.startSecondary))]
        static bool StartSecondary_NoDequip_OnReject(UseableStructure __instance, ref bool __result)
        {

            var p = __instance.player;
            if (Plugin.Instance.buildingModule.config.buildClasses.Exists(x => x.buildabable.Contains(p.equipment.itemID)))
            {
                Plugin.Instance.buildingModule.OpenBuildUI(p);
                __result = true;
                return true;
            }
            if (Plugin.Instance.buildingModule.config.upgradeTools.Contains(p.equipment.itemID))
            {
                Plugin.Instance.buildingModule.OpenUpdateUI(p);
                __result = true;
                return true;
            }
            __result = true;
            return true;
        }

        // ----- startPrimary: НЕ декипаем при серверном отказе -----
        [HarmonyPrefix]
        [HarmonyPatch(nameof(UseableStructure.startPrimary))]
        static bool StartPrimary_NoDequip_OnReject(UseableStructure __instance, ref bool __result)
        {
            var p = __instance.player;
            if (p.equipment.isBusy || p.movement.getVehicle() != null)
            {
                __result = false;
                return false; // полностью перехватили
            }

            var tr = Traverse.Create(__instance);

            bool approved = tr.Field("isServerBuildRequestInitiallyApproved").GetValue<bool>();
            bool hasServer = tr.Field("hasServerReceivedBuildRequest").GetValue<bool>();

            if (approved)
            {
                var pos = tr.Field("pendingPlacementPosition").GetValue<Vector3>();
                var yaw = tr.Field("pendingPlacementYaw").GetValue<float>();
                var rotOff = tr.Field("customRotationOffset").GetValue<float>();

                // отправим серверу build-запрос как ванила
                if (p.channel.IsLocalPlayer)
                {
                    var sendBuild = tr.Field("SendBuildStructure").GetValue<ServerInstanceMethod<Vector3, float>>();
                    var getNetId = Traverse.Create((Useable)__instance).Method("GetNetId").GetValue<NetId>();
                    sendBuild?.Invoke(getNetId, ENetReliability.Reliable, pos, yaw + rotOff);
                }

                p.equipment.isBusy = true;

                // PlayUseAnimation()
                tr.Method("PlayUseAnimation").GetValue();

                // расшарим звук/анимацию на клиентов
                if (Provider.isServer)
                {
                    var sendConstruct = tr.Field("SendPlayConstruct").GetValue<ClientInstanceMethod>();
                    var getNetId = Traverse.Create((Useable)__instance).Method("GetNetId").GetValue<NetId>();
                    sendConstruct?.Invoke(getNetId, ENetReliability.Unreliable, p.channel.GatherRemoteClientConnectionsExcludingOwner());
                }
            }
            else if (hasServer)
            {
                // Ванила тут делает dequip(); — мы ЭТО НЕ ДЕЛАЕМ.
                // Можно показать свой HUD-хинт, если хочется.
            }

            __result = true;
            return false;
        }

        // ----- simulate: ставим структуру и остаёмся экипированными -----
        [HarmonyPrefix]
        [HarmonyPatch(nameof(UseableStructure.simulate))]
        static bool Simulate_ConsumeOne_KeepEquipped(UseableStructure __instance, uint simulation, bool inputSteady)
        {
            var tr = Traverse.Create(__instance);

            bool isUsePlaying = tr.Field("isUseAnimationPlaying").GetValue<bool>();
            bool hasFinished = (Time.timeAsDouble - tr.Field("useAnimationStartTime").GetValue<double>()) >
                                tr.Field("useAnimationDuration").GetValue<float>();

            if (!isUsePlaying || !hasFinished)
                return false; // пусть ванила дотикает, пока анимация не закончилась

            var p = __instance.player;
            p.equipment.isBusy = false;

            if (!Provider.isServer)
                return false; // клиентская часть пусть идёт по ваниле

            // Берём позицию/угол, присланные владельцем (ванила так же делает)
            var pos = tr.Field("serverPlacementPosition").GetValue<Vector3>();
            var yaw = tr.Field("serverPlacementYaw").GetValue<float>();

            var asset = __instance.equippedStructureAsset;
            bool placed = false;

            if (asset != null)
            {
                p.sendStat(EPlayerStat.FOUND_BUILDABLES);

                placed = StructureManager.dropStructure(
                    new Structure(asset, asset.health),
                    pos, 0f, yaw, 0f,
                    p.channel.owner.playerID.steamID.m_SteamID,
                    p.quests.groupID.m_SteamID
                );
            }

            if (placed)
            {
                // «Мягко» потребляем 1 шт и оставляем предмет в руках:
                ConsumeOneAndReequipSameSlot(p, asset);
            }
            else
            {
                // Ванила: dequip(); — мы НЕ декипаем при фейле.
            }

            return false; // мы полностью взяли simulate на себя
        }

        // «Съесть» один предмет с текущего слота и мгновенно вернуть следующий такой же в те же координаты
        private static void ConsumeOneAndReequipSameSlot(Player p, ItemStructureAsset asset)
        {
            var eq = p.equipment;
            byte pg = eq.equippedPage;
            byte ex = eq.equipped_x;
            byte ey = eq.equipped_y;

            if (pg == byte.MaxValue) return;

            byte idx = p.inventory.getIndex(pg, ex, ey);
            if (idx == byte.MaxValue) return;

            var jar = p.inventory.getItem(pg, idx);
            if (jar == null) return;

            byte rot = jar.rot;

            // Удаляем текущий стак
            p.inventory.removeItem(pg, idx);

            // Тихий локальный декип (чтоб не мигало), сразу следом – переэкип

            // Если в инвентаре есть ещё такой же айтем — вернем в тот же слот и серв-экипнем
            if (p.inventory.FindFirstItemByAsset(asset, out var found))
            {
                p.inventory.ReceiveDragItem(found.Page, found.Jar.x, found.Jar.y, pg, ex, ey, rot);
                eq.ServerEquip(pg, ex, ey);
            }
        }
    }

}
