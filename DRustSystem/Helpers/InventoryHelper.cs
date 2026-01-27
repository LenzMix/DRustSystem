using DRustSystem.Component;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Helpers
{
    public class InventoryHelper
    {
        public static InventoryHelper.ListInventory GetItems(UnturnedPlayer UP)
        {
            List<InventoryHelper.InventoryItem> inventoryItemList = new List<InventoryHelper.InventoryItem>();
            for (byte index = 0; index < (byte)7; ++index)
            {
                if (UP.Inventory.items[(int)index].getItemCount() > (byte)0)
                {
                    foreach (ItemJar itemJar in UP.Inventory.items[(int)index].items)
                    {
                        if (itemJar != null)
                            inventoryItemList.Add(new InventoryHelper.InventoryItem()
                            {
                                x = itemJar.x,
                                y = itemJar.y,
                                rot = itemJar.rot,
                                id = itemJar.item.id,
                                amount = itemJar.item.amount,
                                quality = itemJar.item.quality,
                                state = itemJar.item.state,
                                page = index,
                                x_deadpack = null,
                                y_deadpack = null
                            });
                    }
                }
            }
            PlayerClothing clothing = UP.Player.clothing;
            return new InventoryHelper.ListInventory()
            {
                shirt = clothing.shirt,
                shirtState = clothing.shirtState,
                shirtQuality = clothing.shirtQuality,
                pants = clothing.pants,
                pantsState = clothing.pantsState,
                pantsQuality = clothing.pantsQuality,
                glasses = clothing.glasses,
                glassesState = clothing.glassesState,
                glassesQuality = clothing.glassesQuality,
                mask = clothing.mask,
                maskState = clothing.maskState,
                maskQuality = clothing.maskQuality,
                vest = clothing.vest,
                vestState = clothing.vestState,
                vestQuality = clothing.vestQuality,
                backpack = clothing.backpack,
                backpackState = clothing.backpackState,
                backpackQuality = clothing.backpackQuality,
                hat = clothing.hat,
                hatState = clothing.hatState,
                hatQuality = clothing.hatQuality,
                items = inventoryItemList,
                health = UP.Health,
                food = UP.Player.life.food,
                virus = UP.Player.life.virus,
                water = UP.Player.life.water
            };
        }

        public static void ClearItems(UnturnedPlayer UP)
        {
            Items[] items1 = UP.Player.inventory.items;
            for (byte slot = 0; (int)slot < (int)PlayerInventory.PAGES - 2; ++slot)
            {
                Items items2 = items1[(int)slot];
                int num1;
                if (items2 == null)
                {
                    num1 = 0;
                }
                else
                {
                    int? count = items2.items?.Count;
                    int num2 = 0;
                    num1 = count.GetValueOrDefault() == num2 & count.HasValue ? 1 : 0;
                }
                if (num1 == 0)
                {
                    for (int index = (int)items1[(int)slot].getItemCount() - 1; index >= 0; --index)
                        items1[(int)slot].removeItem((byte)index);
                    if ((int)slot < (int)PlayerInventory.SLOTS)
                        UP.Player.equipment.sendSlot(slot);
                }
            }
            PlayerClothing clothing = UP.Player.clothing;
            HumanClothes thirdClothes = clothing.thirdClothes;
            thirdClothes.shirt = (ushort)0;
            clothing.askWearShirt((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.pants = (ushort)0;
            clothing.askWearPants((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.backpack = (ushort)0;
            clothing.askWearBackpack((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.glasses = (ushort)0;
            clothing.askWearGlasses((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.hat = (ushort)0;
            clothing.askWearHat((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.mask = (ushort)0;
            clothing.askWearMask((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.vest = (ushort)0;
            clothing.askWearVest((ushort)0, (byte)0, new byte[0], true);
            return;
        }

        public static void ClearItemsNoClothes(UnturnedPlayer UP)
        {
            Items[] items1 = UP.Player.inventory.items;
            for (byte slot = 0; (int)slot < (int)PlayerInventory.PAGES - 2; ++slot)
            {
                Items items2 = items1[(int)slot];
                int num1;
                if (items2 == null)
                {
                    num1 = 0;
                }
                else
                {
                    int? count = items2.items?.Count;
                    int num2 = 0;
                    num1 = count.GetValueOrDefault() == num2 & count.HasValue ? 1 : 0;
                }
                if (num1 == 0)
                {
                    for (int index = (int)items1[(int)slot].getItemCount() - 1; index >= 0; --index)
                        items1[(int)slot].removeItem((byte)index);
                    if ((int)slot < (int)PlayerInventory.SLOTS)
                        UP.Player.equipment.sendSlot(slot);
                }
            }
            PlayerClothing clothing = UP.Player.clothing;
            HumanClothes thirdClothes = clothing.thirdClothes;
            thirdClothes.backpack = (ushort)0;
            clothing.askWearBackpack((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.glasses = (ushort)0;
            clothing.askWearGlasses((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.hat = (ushort)0;
            clothing.askWearHat((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.mask = (ushort)0;
            clothing.askWearMask((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.vest = (ushort)0;
            clothing.askWearVest((ushort)0, (byte)0, new byte[0], true);
            return;
        }

        public static void GiveItems(UnturnedPlayer UP, InventoryHelper.ListInventory inventory)
        {
            if (inventory.shirt > (ushort)0)
                UP.Player.clothing.askWearShirt(inventory.shirt, inventory.shirtQuality, inventory.shirtState, false);
            if (inventory.shirt > (ushort)0)
                UP.Player.clothing.thirdClothes.shirt = inventory.shirt;
            if (inventory.pants > (ushort)0)
                UP.Player.clothing.askWearPants(inventory.pants, inventory.pantsQuality, inventory.pantsState, false);
            if (inventory.pants > (ushort)0)
                UP.Player.clothing.thirdClothes.pants = inventory.pants;
            if (inventory.vest > (ushort)0)
                UP.Player.clothing.askWearVest(inventory.vest, inventory.vestQuality, inventory.vestState, false);
            if (inventory.vest > (ushort)0)
                UP.Player.clothing.thirdClothes.vest = inventory.vest;
            if (inventory.backpack > (ushort)0)
                UP.Player.clothing.askWearBackpack(inventory.backpack, inventory.backpackQuality, inventory.backpackState, false);
            if (inventory.backpack > (ushort)0)
                UP.Player.clothing.thirdClothes.backpack = inventory.backpack;
            if (inventory.hat > (ushort)0)
                UP.Player.clothing.askWearHat(inventory.hat, inventory.hatQuality, inventory.hatState, false);
            if (inventory.hat > (ushort)0)
                UP.Player.clothing.thirdClothes.hat = inventory.hat;
            if (inventory.mask > (ushort)0)
                UP.Player.clothing.askWearMask(inventory.mask, inventory.maskQuality, inventory.maskState, false);
            if (inventory.mask > (ushort)0)
                UP.Player.clothing.thirdClothes.mask = inventory.mask;
            if (inventory.glasses > (ushort)0)
                UP.Player.clothing.askWearGlasses(inventory.glasses, inventory.glassesQuality, inventory.glassesState, false);
            if (inventory.glasses > (ushort)0)
                UP.Player.clothing.thirdClothes.glasses = inventory.glasses;
            try
            {
                /*if ((int)UP.Player.life.health > (int)inventory.health)
                    UP.Player.life.askDamage((byte)((uint)UP.Player.life.health - (uint)inventory.health), new Vector3(), EDeathCause.PUNCH, ELimb.SPINE, new CSteamID(), out EPlayerKill _);
                else
                    UP.Player.life.askHeal((byte)((uint)inventory.health - (uint)UP.Player.life.health), true, true);
                if ((int)UP.Player.life.food > (int)inventory.food)
                    UP.Player.life.askStarve((byte)((uint)UP.Player.life.food - (uint)inventory.food));
                else
                    UP.Player.life.askEat((byte)((uint)inventory.food - (uint)UP.Player.life.food));
                if ((int)UP.Player.life.water > (int)inventory.water)
                    UP.Player.life.askDehydrate((byte)((uint)UP.Player.life.water - (uint)inventory.water));
                else
                    UP.Player.life.askDrink((byte)((uint)inventory.water - (uint)UP.Player.life.water));
                if ((int)UP.Player.life.virus > (int)inventory.virus)
                    UP.Player.life.askInfect((byte)((uint)UP.Player.life.virus - (uint)inventory.virus));
                else
                    UP.Player.life.askDisinfect((byte)((uint)inventory.virus - (uint)UP.Player.life.virus));*/
            }
            catch
            {
            }
            foreach (InventoryHelper.InventoryItem inventoryItem in inventory.items)
                if (inventoryItem.page < 7 && inventoryItem.x != byte.MaxValue && inventoryItem.y != byte.MaxValue)
                    UP.Inventory.items[(int)inventoryItem.page].addItem(inventoryItem.x, inventoryItem.y, inventoryItem.rot, new Item(inventoryItem.id, inventoryItem.amount, inventoryItem.quality, inventoryItem.state));
                else
                    if (!UP.Inventory.items[(int)inventoryItem.page].tryAddItem(new Item(inventoryItem.id, inventoryItem.amount, inventoryItem.quality, inventoryItem.state))) ItemManager.dropItem(new Item(inventoryItem.id, inventoryItem.amount, inventoryItem.quality, inventoryItem.state), UP.Position, false, true, true);
        }

        internal static void DeadDrop(UnturnedPlayer UP)
        {
            InventoryHelper.ListInventory items = GetItems(UP);
            Items[] items1 = UP.Player.inventory.items;
            for (byte slot = 0; (int)slot < (int)PlayerInventory.PAGES - 2; ++slot)
            {
                Items items2 = items1[(int)slot];
                int num1;
                if (items2 == null)
                {
                    num1 = 0;
                }
                else
                {
                    int? count = items2.items?.Count;
                    int num2 = 0;
                    num1 = count.GetValueOrDefault() == num2 & count.HasValue ? 1 : 0;
                }
                if (num1 == 0)
                {
                    for (int index = (int)items1[(int)slot].getItemCount() - 1; index >= 0; --index)
                        items1[(int)slot].removeItem((byte)index);
                    if ((int)slot < (int)PlayerInventory.SLOTS)
                        UP.Player.equipment.sendSlot(slot);
                }
            }
            PlayerClothing clothing = UP.Player.clothing;
            HumanClothes thirdClothes = clothing.thirdClothes;
            thirdClothes.backpack = (ushort)0;
            clothing.askWearBackpack((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.glasses = (ushort)0;
            clothing.askWearGlasses((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.hat = (ushort)0;
            clothing.askWearHat((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.mask = (ushort)0;
            clothing.askWearMask((ushort)0, (byte)0, new byte[0], true);
            thirdClothes.vest = (ushort)0;
            clothing.askWearVest((ushort)0, (byte)0, new byte[0], true);
            if (items.items.Count > 0) foreach (InventoryItem i in items.items)
                    ItemManager.dropItem(new Item(i.id, i.amount, i.quality, i.state), UP.Position, false, true, false);
            ItemManager.dropItem(new Item(items.vest, 1, items.vestQuality, items.vestState), UP.Position, false, true, false);
            ItemManager.dropItem(new Item(items.mask, 1, items.maskQuality, items.maskState), UP.Position, false, true, false);
            ItemManager.dropItem(new Item(items.glasses, 1, items.glassesQuality, items.glassesState), UP.Position, false, true, false);
            ItemManager.dropItem(new Item(items.hat, 1, items.hatQuality, items.hatState), UP.Position, false, true, false);
            ItemManager.dropItem(new Item(items.backpack, 1, items.backpackQuality, items.backpackState), UP.Position, false, true, false);
            return;
        }

        internal static void OnDrop(Item item, ref Vector3 location, ref bool shouldAllow)
        {
            if (item.GetAsset().type == EItemType.SHIRT || item.GetAsset().type == EItemType.PANTS) shouldAllow = false;
        }

        internal static void OnDrop2(Transform model, InteractableItem interactableItem)
        {
            throw new NotImplementedException();
        }

        public class InventoryItem
        {
            public byte x;
            public byte y;
            public byte rot;
            public byte page;
            public byte? x_deadpack;
            public byte? y_deadpack;
            public byte amount;
            public byte quality;
            public byte[] state;
            public ushort id;
        }

        public class ListInventory
        {
            public byte[] glassesState;
            public byte[] maskState;
            public byte[] vestState;
            public byte[] hatState;
            public byte[] pantsState;
            public byte[] shirtState;
            public byte[] backpackState;
            public byte glassesQuality;
            public byte maskQuality;
            public byte vestQuality;
            public byte backpackQuality;
            public byte pantsQuality;
            public byte shirtQuality;
            public byte hatQuality;
            public ushort shirt = 0;
            public ushort pants = 0;
            public ushort hat = 0;
            public ushort backpack = 0;
            public ushort vest = 0;
            public ushort glasses = 0;
            public ushort mask = 0;
            public byte health = 0;
            public byte food = 0;
            public byte water = 0;
            public byte virus = 0;
            public List<InventoryHelper.InventoryItem> items = new List<InventoryHelper.InventoryItem>();
        }
    }
}
