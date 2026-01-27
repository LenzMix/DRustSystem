using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static SDG.Unturned.GunAttachmentEventHook;

namespace DRustSystem.Modules.Door
{
    public class DoorModule
    {
        public DoorConfig config;
        public Dictionary<uint, DateTime> openedDoors = new Dictionary<uint, DateTime>(); // instanceID двери -> время до закрытия

        public DoorModule()
        {
            config = XMLBaseStorage.LoadDoors();
            BarricadeManager.onDamageBarricadeRequested += OnDamageDoor;
            Rocket.Core.Logging.Logger.Log("Door Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            BarricadeManager.onDamageBarricadeRequested -= OnDamageDoor;
            Rocket.Core.Logging.Logger.Log("Door Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnDamageDoor(CSteamID instigator, Transform barricade, ref ushort pendingDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {

            UnturnedPlayer player = UnturnedPlayer.FromCSteamID(instigator);
            if (player == null || player.Player == null) return;

            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(barricade);
            if (drop == null) return;

            ushort doorID = drop.asset.id;
            DoorInfo info = config.doors.Find(x => x.doorID == doorID);
            if (info == null) return;

            shouldAllow = false; // отключаем стандартный урон по двери

            Player p = PlayerTool.getPlayer(instigator);
            if (!p) return;

            if (openedDoors.ContainsKey(drop.instanceID)) return;

                // Проверка ключа
            ushort heldItem = player.Player.equipment.itemID;
            
            if (info.isNeedKey)
            {
                if (heldItem != info.keyID)
                {
                    EffectManager.sendEffect(config.DoorBadEffect, 200, player.Position);
                    return;
                }

                if (info.isDestroyKey)
                {
                    byte page = p.equipment.equippedPage;
                    byte index = p.inventory.getIndex(page, p.equipment.equipped_x, p.equipment.equipped_y);
                    ItemJar jar = p.inventory.getItem(p.equipment.equippedPage, index);
                    if (info.isAmountableKey)
                    {
                        if (jar.item.amount > 1)
                        {
                            jar.item.amount -= 1;
                            p.inventory.updateAmount(page, index, jar.item.amount);
                            p.inventory.ReceiveUpdateAmount(page, index, jar.item.amount);
                            p.inventory.sendUpdateAmount(page, jar.x, jar.y, jar.item.amount);
                        }
                        else
                        {
                            p.inventory.removeItem(page, index);
                            p.inventory.ReceiveItemRemove(page, jar.x, jar.y);
                        }
                    }
                    else
                    {
                        // нестакаемый — просто удаляем предмет
                        p.inventory.removeItem(page, index);
                        p.inventory.ReceiveItemRemove(page, jar.x, jar.y);
                    }
                }

            }
            openedDoors.Add(drop.instanceID, DateTime.Now.AddSeconds(info.reloadTimer));
            EffectManager.sendEffect(config.DoorGoodEffect, 200, player.Position);

            // Тут можно реализовать открытие (например, снять коллизию, дать пройти сквозь дверь, проиграть анимацию)
            OpenDoor(drop);
        }

        private void OpenDoor(BarricadeDrop drop)
        {
            if (drop.interactable is InteractableDoor door)
                BarricadeManager.ServerSetDoorOpen(door, true);
        }

        public void Update()
        {
            // Проверяем таймеры открытия
            List<uint> toClose = new List<uint>();
            foreach (var door in openedDoors)
            {
                if (door.Value < DateTime.Now)
                {
                    toClose.Add(door.Key);
                }
            }

            foreach (var id in toClose)
            {
                CloseDoor(id);
                openedDoors.Remove(id);
            }
        }

        private void CloseDoor(uint instanceID)
        {
            BarricadeDrop drop = RaycastHelper.GetBarricadeByInstanceID(instanceID);
            if (drop.interactable is InteractableDoor door)
                BarricadeManager.ServerSetDoorOpen(door, false);
        }
    }
}