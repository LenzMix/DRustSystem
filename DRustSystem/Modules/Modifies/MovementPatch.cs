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
using SDG.Framework.Water;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using UnityEngine.PlayerLoop;

namespace DRustSystem
{
    public static class MovementPatch
    {
        [HarmonyPatch(typeof(PlayerMovement))]
        [HarmonyPatch("simulate", typeof(uint), typeof(int), typeof(int), typeof(int), typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(float))]
        [HarmonyPrefix]
        public static bool simulate_Prefix(PlayerMovement __instance, uint simulation, int recov, int input_x, int input_y, float look_x, float look_y, ref bool inputJump, bool inputSprint, float deltaTime)
        {
            if (inputJump == false || __instance.player.GetComponent<PlayerComponent>().lastJump.AddSeconds(4f) < DateTime.Now)
            {
                if (inputJump) __instance.player.GetComponent<PlayerComponent>().lastJump = DateTime.Now;
                return true;
            }
            inputJump = false;
            return true;
        }
    }
}
