using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Modules.Craft;
using HarmonyLib;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Modifies
{
    /*
    public static class ReceiveTakeItemRequesthMain
    {
        [HarmonyPatch(typeof(ItemManager), "ReceiveTakeItemRequest")]
        public static class ReceiveTakeItemRequestpPatch
        {
            [HarmonyPrefix]
            public static bool ReceiveTakeItemRequest_Prefix(ItemManager __instance, in ServerInvocationContext context, byte x, byte y, uint instanceID, byte to_x, byte to_y, byte to_rot, byte to_page)
            {
                if (!Regions.checkSafe(x, y))
                    return false;

                Player player = context.GetPlayer();
                if (player == null || player.life.isDead || player.animator.gesture == EPlayerGesture.ARREST_START)
                    return false;

                ItemRegion itemRegion = ItemManager.regions[x, y];
                for (ushort num = 0; num < itemRegion.items.Count; num++)
                {
                    ItemData itemData = itemRegion.items[num];
                    if (itemData.instanceID == instanceID)
                    {
                        if ((itemData.point - player.transform.position).sqrMagnitude > 400f)
                            break;

                        bool shouldAllow = true;
                        if (ItemManager.onTakeItemRequested != null)
                            try
                            {
                                ItemManager.onTakeItemRequested(player, x, y, instanceID, to_x, to_y, to_rot, to_page, itemData, ref shouldAllow);
                            }
                            catch (Exception e)
                            {
                                UnturnedLog.exception(e, "Caught exception invoking onTakeItemRequested:");
                            }

                        if (!shouldAllow)
                            break;

                        if ((to_page != byte.MaxValue) ? player.inventory.tryAddItem(ItemManager.regions[x, y].items[num].item, to_x, to_y, to_page, to_rot) : player.inventory.tryAddItem(ItemManager.regions[x, y].items[num].item, auto: true))
                        {
                            if (!player.equipment.wasTryingToSelect && !player.equipment.HasValidUseable)
                                player.animator.sendGesture(EPlayerGesture.PICKUP, all: true);

                            ItemManager.regions[x, y].items.RemoveAt(num);
                            player.sendStat(EPlayerStat.FOUND_ITEMS);
                            ItemManager.ReceiveDestroyItem(x, y, instanceID, false);
                            return false;
                        }

                        bool isFullget = false;
                        byte amountLast = 0;
                        EItemType type = ((ItemAsset)Assets.find(EAssetType.ITEM, itemData.item.id)).type;
                        if (type != EItemType.BOX
                            && type != EItemType.FARM
                            && type != EItemType.MAGAZINE
                            && type != EItemType.MEDICAL
                            && type != EItemType.REFILL
                            && type != EItemType.SUPPLY
                            && type != EItemType.THROWABLE
                            && type != EItemType.WATER
                            && type != EItemType.FOOD
                            && type != EItemType.CLOUD
                        )
                        {
                            amountLast = 255;
                            player.sendMessage(EPlayerMessage.SPACE);
                            return false;
                        }
                        else
                        {
                            byte maxAmount = ((ItemAsset)Assets.find(EAssetType.ITEM, itemData.item.id)).MaxAmountAsByte;
                            amountLast = itemData.item.amount;
                            for (byte index = 0; index < (byte)7; ++index)
                            {
                                if (player.inventory.items[(int)index].getItemCount() > (byte)0)
                                {
                                    foreach (ItemJar itemJar in player.inventory.items[(int)index].items.FindAll(l => l.item.id == itemData.item.id))
                                    {
                                        if (itemJar.item.amount >= maxAmount) continue;
                                        byte currentAmount = itemJar.item.amount;
                                        byte currentSpace = Convert.ToByte(maxAmount < currentAmount ? 0 : Convert.ToInt32(maxAmount) - Convert.ToInt32(currentAmount));
                                        if (amountLast >= currentSpace)
                                        {
                                            itemJar.item.amount = maxAmount;
                                            player.inventory.ReceiveUpdateAmount(index, player.inventory.getIndex(index, itemJar.x, itemJar.y), itemJar.item.amount);
                                            amountLast -= currentSpace;
                                        }
                                        else
                                        {
                                            itemJar.item.amount += amountLast;
                                            player.inventory.ReceiveUpdateAmount(index, player.inventory.getIndex(index, itemJar.x, itemJar.y), itemJar.item.amount);
                                            amountLast = 0;
                                        }
                                    }
                                }
                            }
                            if (amountLast == 0) isFullget = true;
                        }

                        if (!player.equipment.wasTryingToSelect && !player.equipment.HasValidUseable)
                            player.animator.sendGesture(EPlayerGesture.PICKUP, all: true);

                        ItemManager.regions[x, y].items.RemoveAt(num);
                        player.sendStat(EPlayerStat.FOUND_ITEMS);
                        ItemManager.ReceiveDestroyItem(x, y, instanceID, false);

                        if (!isFullget && amountLast > 0)
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(itemData.item.id, amountLast, itemData.item.quality, itemData.item.state), itemData.point, false, itemData.isDropped, true);
                        }

                        break;
                    }
                }
                return false;
            }
        }
    }*/
}
