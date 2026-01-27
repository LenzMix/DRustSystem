using DRustSystem.Modules.Craft;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Helpers
{
    public static class NeedHelper
    {
        public static bool isNeedsExists(Player player, List<Need> needs)
        {
            foreach (Need need in needs)
            {
                int count = need.count;
                for (int page = 0; page < 7; page++)
                {
                    foreach (ItemJar itemJar in player.inventory.items[page].items.FindAll(x => x.item.id == need.id))
                        if (need.isAmountable)
                            count -= itemJar.item.amount;
                        else
                            count--;
                }
                if (count > 0) return false;
            }
            return true;
        }

        public static bool isNeedsExists(InteractableStorage storage, List<Need> needs)
        {
            foreach (Need need in needs)
            {
                int count = 0;
                foreach (ItemJar itemJar in storage.items.items.FindAll(x => x.item.id == need.id))
                    if (need.isAmountable)
                        count += itemJar.item.amount;
                    else
                        count++;
                if (count < need.count) return false;
            }
            return true;
        }

        public static bool RemoveNeeds(Player player, List<Need> needs)
        {
            if (!isNeedsExists(player, needs)) return false;
            foreach (Need need in needs)
            {
                int count = need.count;
                for (byte page = 0; page < 7; page++)
                {
                    var jars = player.inventory.items[page].items
                        .Where(x => x.item.id == need.id)
                        .ToList();

                    foreach (var itemJar in jars)
                    {
                        byte index = player.inventory.getIndex(page, itemJar.x, itemJar.y);
                        if (need.isAmountable)
                        {
                            if (Convert.ToInt32(itemJar.item.amount) <= Convert.ToInt32(count))
                            {
                                count -= Convert.ToInt32(itemJar.item.amount);
                                player.inventory.removeItem(page, index);
                                player.inventory.ReceiveItemRemove(page, itemJar.x, itemJar.y);
                            }
                            else
                            {
                                itemJar.item.amount -= Convert.ToByte(count);
                                count = 0;
                                player.inventory.updateAmount(page, index, itemJar.item.amount);
                                player.inventory.ReceiveUpdateAmount(page, index, itemJar.item.amount);
                                player.inventory.sendUpdateAmount(page, itemJar.x, itemJar.y, itemJar.item.amount);
                            }
                        }
                        else
                        {
                            player.inventory.removeItem(page, index);
                            player.inventory.ReceiveItemRemove(page, itemJar.x, itemJar.y);
                            count--;
                        }
                        if (count <= 0) break;
                    }
                }
                if (count > 0) return false;
            }
            return true;
        }

        public static void GiveNeeds(Player player, List<Need> needs, float destroyMultipe)
        {
            foreach (Need need in needs)
            {
                int count = Convert.ToInt32(need.count * destroyMultipe);
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, need.id);
                if (need.isAmountable)
                {
                    while (count > 0)
                        if (count > asset.MaxAmount)
                        {
                            if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(need.id, asset.MaxAmountAsByte, asset.qualityMax, asset.getState()), false, false, false, false))
                                ItemManager.dropItem(new SDG.Unturned.Item(need.id, asset.MaxAmountAsByte, asset.qualityMax, asset.getState()), player.transform.position, true, true, true);
                            count -= asset.MaxAmount;
                        }
                        else
                        {
                            if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(need.id, Convert.ToByte(count), asset.qualityMax, asset.getState()), false, false, false, false))
                                ItemManager.dropItem(new SDG.Unturned.Item(need.id, Convert.ToByte(count), asset.qualityMax, asset.getState()), player.transform.position, true, true, true);
                            count = 0;
                        }
                }
                else
                    for (int i = 0; i < need.count; i++)
                        if (!player.inventory.tryAddItemAuto(new SDG.Unturned.Item(need.id, 1, asset.qualityMax, asset.getState()), false, false, false, false))
                            ItemManager.dropItem(new SDG.Unturned.Item(need.id, 1, asset.qualityMax, asset.getState()), player.transform.position, true, true, true);
            }
        }

        public static void GiveNeeds(UnityEngine.Vector3 point, List<Need> needs, float destroyMultipe)
        {
            foreach (Need need in needs)
            {
                int count = Convert.ToInt32(need.count * destroyMultipe);
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, need.id);
                if (need.isAmountable)
                {
                    while (count > 0)
                        if (count > asset.MaxAmount)
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(need.id, asset.MaxAmountAsByte, asset.qualityMax, asset.getState()), point, true, true, true);
                            count -= asset.MaxAmount;
                        }
                        else
                        {
                            ItemManager.dropItem(new SDG.Unturned.Item(need.id, Convert.ToByte(count), asset.qualityMax, asset.getState()), point, true, true, true);
                            count = 0;
                        }
                }
                else
                    for (int i = 0; i < need.count; i++)
                        ItemManager.dropItem(new SDG.Unturned.Item(need.id, 1, asset.qualityMax, asset.getState()), point, true, true, true);
            }
        }

        public static bool RemoveNeeds(InteractableStorage storage, List<Need> needs)
        {
            if (!isNeedsExists(storage, needs)) return false;
            foreach (Need need in needs)
            {
                int countGet = need.count;
                foreach (ItemJar itemJar in storage.items.items.FindAll(x => x.item.id == need.id))
                {
                    byte index = storage.items.getIndex(itemJar.x, itemJar.y);
                    if (countGet <= 0) break;
                    if (need.isAmountable)
                    {
                        if (Convert.ToInt32(itemJar.item.amount) <= Convert.ToInt32(countGet))
                        {
                            countGet -= itemJar.item.amount;
                            storage.items.removeItem(index);
                            //foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.isStoring && x.player.inventory.storage.GetInstanceID() == storage.GetInstanceID()))
                            //    sp.player.inventory.sendStorage();
                        }
                        else
                        {
                            itemJar.item.amount -= Convert.ToByte(countGet);
                            countGet = 0;
                            storage.items.updateAmount(index, itemJar.item.amount);
                            foreach (SteamPlayer sp in Provider.clients.FindAll(x => x.player.inventory.isStoring && x.player.inventory.storage.GetInstanceID() == storage.GetInstanceID()))
                                sp.player.inventory.sendUpdateAmount(7, itemJar.x, itemJar.y, itemJar.item.amount);
                        }
                    }
                    else
                    {
                        storage.items.removeItem(index);
                        countGet--;
                    }
                }
                if (countGet > 0) return false;
            }
            return true;
        }

        public static string GetNeedText(List<Need> needs)
        {
            string text = "";
            foreach (Need need in needs)
            {
                if (text != "") text += "\n";
                ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, need.id);
                text += "x" + need.count + " " + asset.itemName;
            }
            return text;
        }

    }
}
