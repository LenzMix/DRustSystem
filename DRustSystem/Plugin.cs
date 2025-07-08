using DRustSystem.Component;
using DRustSystem.Modules.Announcer;
using DRustSystem.Modules.Building;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.DeadPackModule;
using DRustSystem.Modules.HUD;
using DRustSystem.Modules.Kits;
using DRustSystem.Modules.Locker;
using DRustSystem.Modules.Modifies;
using DRustSystem.Modules.Recycle;
using DRustSystem.Modules.Respawn;
using DRustSystem.Modules.Sleeper;
using HarmonyLib;
using Rocket.Core.Plugins;
using Rocket.Unturned.Player;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    public class Plugin : RocketPlugin<Config>
    {
        public const string HarmonyInstanceId = "com.sodadevs.drust";
        public Harmony HarmonyInstance;
        public static Plugin Instance;

        public AnnouncerModule announcerModule = null;
        public DeadPackModule deadPackModule = null;
        public KitModule kitModule = null;
        public RespawnModule respawnModule = null;
        public StackModule stackModule = null;
        public LockerModule lockerModule = null;
        public RecycleModule recycleModule = null;
        public HUDModule hudModule = null;
        public SleeperModule sleepingModule = null;
        public CraftModule craftModule = null;
        public BuildingModule buildingModule = null;

        public DatabaseStorage DatabaseStorage = null;
        public XMLBaseStorage XMLStorage = null;

        protected override void Load()
        {
            Plugin.Instance = this;
            Rocket.Core.Logging.Logger.Log("------------------------------------------------------------", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                                                          |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                        Main System                       |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                 SodaDevs: Dirty Rust Sys                 |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                                                          |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("------------------------------------------------------------", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("Version: " + this.Assembly.GetName().Version?.ToString(), ConsoleColor.Blue);

            if (!Level.isLoaded)
                Level.onLevelLoaded += new LevelLoaded(this.OnLoad);
            else
                this.OnLoad(0);
        }

        private void OnLoad(int v)
        {
            Console.WriteLine("Harmony patching...");
            HarmonyInstance = new Harmony("com.sodadevs.drust");
            HarmonyInstance.PatchAll();
            Console.WriteLine("✅ Harmony patched all!");

            Rocket.Unturned.U.Events.OnPlayerConnected += OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected += OnDisconnect;

            // Загрузка функций
            DatabaseStorage = new DatabaseStorage();
            XMLStorage = new XMLBaseStorage();

            announcerModule = new AnnouncerModule();
            deadPackModule = new DeadPackModule();
            kitModule = new KitModule();
            respawnModule = new RespawnModule();
            lockerModule = new LockerModule();
            recycleModule = new RecycleModule();
            hudModule = new HUDModule();
            sleepingModule = new SleeperModule();
            craftModule = new CraftModule();
            buildingModule = new BuildingModule();

            stackModule = new StackModule();
            Provider.maxPlayers = 200;
        }

        protected override void Unload()
        {
            Rocket.Core.Logging.Logger.Log("------------------------------------------------------------", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                                                          |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                        Main System                       |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                     Deactivate Server                    |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("|                                                          |", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("------------------------------------------------------------", ConsoleColor.Blue);
            Rocket.Core.Logging.Logger.Log("Version: " + this.Assembly.GetName().Version?.ToString(), ConsoleColor.Blue);

            // Выключение функций
            announcerModule.OnDestroy();
            announcerModule = null;
            deadPackModule.OnDestroy();
            deadPackModule = null;
            kitModule.OnDestroy();
            kitModule = null;
            respawnModule.OnDestroy();
            respawnModule = null;
            lockerModule.OnDestroy();
            lockerModule = null;
            recycleModule.OnDestroy();
            recycleModule = null;
            hudModule.OnDestroy(); 
            hudModule = null;
            sleepingModule.OnDestroy();
            sleepingModule = null;
            craftModule.OnDestroy();
            craftModule = null;
            buildingModule.OnDestroy();
            buildingModule = null;

            stackModule.OnDestroy();
            stackModule = null;

            DatabaseStorage = null;
            XMLStorage = null;

            Rocket.Unturned.U.Events.OnPlayerConnected -= OnConnect;
            Rocket.Unturned.U.Events.OnPlayerDisconnected -= OnDisconnect;

            Plugin.Instance = null;
        }

        private void OnDisconnect(UnturnedPlayer player)
        {
            DatabaseStorage.SavePlayerAsync(player.CSteamID.m_SteamID);
        }

        private void OnConnect(UnturnedPlayer player)
        {
            Task.Run(() => DatabaseStorage.GetPlayerAsync(player.CSteamID.m_SteamID));
        }

        internal void OnConnectFinish(ulong playerid, PlayerInfo p)
        {
            UnturnedPlayer UP = UnturnedPlayer.FromCSteamID(new Steamworks.CSteamID(playerid));
            if (p == null)
            {
                UP.GetComponent<PlayerComponent>().firstJoin = DateTime.Now;
                UP.GetComponent<PlayerComponent>().level = 1;
                UP.GetComponent<PlayerComponent>().exp = 0;
                UP.GetComponent<PlayerComponent>().money = 0;
                UP.GetComponent<PlayerComponent>().isDead = false;
                RespawnPlayerInfo.GetItems(UP);
                DatabaseStorage.SavePlayerAsync(UP.CSteamID.m_SteamID);
            }
            else 
            { 
                UP.GetComponent<PlayerComponent>().firstJoin = p.startGame;
                UP.GetComponent<PlayerComponent>().level = p.level;
                UP.GetComponent<PlayerComponent>().exp = p.exp;
                UP.GetComponent<PlayerComponent>().money = p.money;
                UP.GetComponent<PlayerComponent>().isDead = p.isDead;
                if (p.isDead || !sleepingModule.sleepers.Exists(x => x.playerid == UP.CSteamID.m_SteamID))
                {
                    sleepingModule.KillPlayer(UP);
                }
                if (sleepingModule.sleepers.Exists(x => x.playerid == UP.CSteamID.m_SteamID))
                {
                    sleepingModule.ConnectPlayer(UP);
                }
            }
        }
    }
}
