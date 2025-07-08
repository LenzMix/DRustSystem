using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using HarmonyLib;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using static DRustSystem.Helpers.InventoryHelper;

namespace DRustSystem.Modules.Sleeper
{
    public static class SwapPatchMain
    {
        [HarmonyPatch(typeof(InteractableMannequin), "updateClothes")]
        public static class SwapClothesPatch
        {
            [HarmonyPostfix]
            public static void swap_Postfix(
              InteractableMannequin __instance,
              ushort newShirt, 
              byte newShirtQuality, 
              byte[] newShirtState, 
              ushort newPants, 
              byte newPantsQuality, 
              byte[] newPantsState, 
              ushort newHat, 
              byte newHatQuality, 
              byte[] newHatState, 
              ushort newBackpack, 
              byte newBackpackQuality, 
              byte[] newBackpackState, 
              ushort newVest, 
              byte newVestQuality,
              byte[] newVestState, 
              ushort newMask, 
              byte newMaskQuality, 
              byte[] newMaskState, 
              ushort newGlasses, 
              byte newGlassesQuality, 
              byte[] newGlassesState)
            {
                if (Plugin.Instance.sleepingModule == null) return;
                SleeperPack sp = Plugin.Instance.sleepingModule.sleepers.Find(x => x.mannequin == __instance);
                if (sp == null) return;
                ListInventory inventory = Plugin.Instance.sleepingModule.sleepers.Find(x => x.mannequin == __instance).inventory;
                inventory.hat = newHat;
                inventory.hatQuality = newHatQuality;  
                inventory.hatState = newHatState;
                inventory.shirt = newShirt;
                inventory.shirtQuality = newShirtQuality;
                inventory.shirtState = newShirtState;
                inventory.pants = newPants;
                inventory.pantsQuality = newPantsQuality;
                inventory.pantsState = newPantsState;
                inventory.backpack = newBackpack;
                inventory.backpackQuality = newBackpackQuality;
                inventory.backpackState = newBackpackState;
                inventory.vest = newVest;
                inventory.vestQuality = newVestQuality; 
                inventory.vestState = newVestState;
                inventory.mask = newMask;
                inventory.maskQuality = newMaskQuality;
                inventory.maskState = newMaskState;
                inventory.glasses = newGlasses;
                inventory.glassesQuality = newGlassesQuality;
                inventory.glassesState = newGlassesState;
            }
        }
    }
}
