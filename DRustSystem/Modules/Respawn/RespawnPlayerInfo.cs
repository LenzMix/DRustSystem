using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Rocket.API;
using Rocket.Unturned.Player;
using SDG.Unturned;

namespace DRustSystem.Modules.Respawn
{
    public static class RespawnPlayerInfo
    {

        public static float GetMinBedReload(Player player)
        {
            float ReloadBed = float.MaxValue;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.reloadSeconds < ReloadBed) ReloadBed = rule.reloadSeconds;
            return ReloadBed;
        }

        public static byte GetMaxFood(Player player)
        {
            byte info = (byte)0;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.startFood > info) info = rule.startFood;
            return info;
        }

        public static byte GetMaxWaer(Player player)
        {
            byte info = (byte)0;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.startWater > info) info = rule.startWater;
            return info;
        }

        public static byte GetMaxHealth(Player player)
        {
            byte info = (byte)0;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.startHealth > info) info = rule.startHealth;
            return info;
        }

        public static byte GetMaxVirus(Player player)
        {
            byte info = (byte)0;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.startVirus > info) info = rule.startVirus;
            return info;
        }

        public static float GetMinTeleport(Player player)
        {
            float info = float.MaxValue;
            UnturnedPlayer UP = UnturnedPlayer.FromPlayer(player);
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.teleportSeconds < info) info = rule.teleportSeconds;
            return info;
        }

        internal static void GetItems(UnturnedPlayer UP)
        {
            List<ushort> items = new List<ushort>();
            int i = 0;
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.itemsPriority > i)
                {
                    i = rule.itemsPriority;
                    items = rule.items;
                };
            foreach (ushort id in items)
                if (UP.Inventory.tryAddItemAuto(new Item(id, true), true, true, true, false))
                    ItemManager.dropItem(new Item(id, true), UP.Position, false, true, true);
        }

        internal static void GetBestPocket(UnturnedPlayer UP, out byte x, out byte y)
        {
            x = 10; y = 6;
            List<ushort> items = new List<ushort>();
            int i = 0;
            List<RespawnRule> rules = new List<RespawnRule>();
            foreach (RespawnRule rule in Plugin.Instance.respawnModule.config.respawnRules)
                if (UP.HasPermission(rule.permission)) rules.Add(rule);
            foreach (RespawnRule rule in rules)
                if (rule.inventory_x * rule.inventory_y > i)
                {
                    i = rule.inventory_x * rule.inventory_y;
                    x = rule.inventory_x; y = rule.inventory_y;
                };
        }
    }
}
