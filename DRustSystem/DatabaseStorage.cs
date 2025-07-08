using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Modules.Locker;
using DRustSystem.Modules.Sleeper;
using Npgsql;
using Rocket.Core.Utils;
using Rocket.Unturned.Player;
using SDG.Unturned;
using static DRustSystem.Component.KitComponent;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem
{
    public class DatabaseStorage
    {

        internal string connect = "";

        public DatabaseStorage()
        {
            connect = string.Format("Server={0};Port={1};Database={2};User ID={3};Password={4};"
            , Plugin.Instance.Configuration.Instance.DBIP
            , Plugin.Instance.Configuration.Instance.DBPort
            , Plugin.Instance.Configuration.Instance.DBDatabase
            , Plugin.Instance.Configuration.Instance.DBUser
            , Plugin.Instance.Configuration.Instance.DBPassword);
            this.CheckTable();
        }

        public void CheckTable()
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            connection.Open();
            NpgsqlCommand command7 = connection.CreateCommand();
            command7.CommandType = System.Data.CommandType.Text;
            command7.CommandText = "select 1;";
            command7.ExecuteNonQuery();
            connection.Close();
        }

        public void GetPlayerAsync(ulong playerid)
        {
            PlayerInfo p = GetPlayer(playerid);
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.OnConnectFinish(playerid, p));
        }

        public PlayerInfo GetPlayer(ulong playerid)
        {
            PlayerInfo p = new PlayerInfo();
            if (!this.IsPlayerExists(playerid))
                return null;
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.player_get({0}::int8);", (object)playerid);
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
                p = new PlayerInfo
                {
                    playerid = playerid,
                    playername= NpgsqlDataReader1.GetString(1),
                    image = NpgsqlDataReader1.GetString(2),
                    level = NpgsqlDataReader1.GetInt64(3),
                    exp = NpgsqlDataReader1.GetInt64(4),
                    isDead = NpgsqlDataReader1.GetBoolean(6),
                    money = NpgsqlDataReader1.GetInt64(5),
                    startGame = NpgsqlDataReader1.GetDateTime(7)
                };
            connection.Close();
            return p;
        }

        public bool SavePlayerAsync(ulong playerid)
        {
            var p = PlayerTool.getPlayer(new Steamworks.CSteamID(playerid));
            if (p == null) return false;
            PlayerInfo kits = new PlayerInfo
            {
                playerid = playerid,
                playername = UnturnedPlayer.FromPlayer(p).DisplayName,
                image = UnturnedPlayer.FromPlayer(p).SteamProfile.AvatarFull.AbsoluteUri,
                exp = p.GetComponent<PlayerComponent>().exp,
                level = p.GetComponent<PlayerComponent>().level,
                startGame = p.GetComponent<PlayerComponent>().firstJoin,
                isDead = p.life.isDead,
                money = p.GetComponent<PlayerComponent>().money
            };
            Task.Run(() => SavePlayer(playerid, kits));
            return true;
        }

        public bool SavePlayer(ulong playerid, PlayerInfo kits)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.player_upt({0}::int8, '{1}'::text, '{2}'::text, {3}::int8, {4}::int8, {5}::int8, '{6}'::timestamp, {7}::bool);", (object)playerid, kits.playername, kits.image, kits.level, kits.exp, kits.money, kits.startGame.ToString("yyyy-MM-dd HH:mm:ss"), kits.isDead ? "true" : "false");
            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public void GetKitsAsync(ulong playerid)
        {
            List<PlayerKit> kits = GetKits(playerid);
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.kitModule.OnConnectFinish(playerid, kits));
        }

        public List<PlayerKit> GetKits(ulong playerid)
        {
            List<PlayerKit> kits = new List<PlayerKit>();
            if (!this.IsPlayerExists(playerid))
                return kits;
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.kits_get({0}::int8);", (object)playerid);
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
                kits.Add(new PlayerKit
                {
                    kitID = NpgsqlDataReader1.GetString(1),
                    kitLastUse = NpgsqlDataReader1.GetDateTime(2)
                });
            connection.Close();
            return kits;
        }

        public bool SaveKitsAsync(ulong playerid, List<PlayerKit> kits)
        {
            return SaveKits(playerid, kits);
        }

        public bool SaveKits(ulong playerid, List<PlayerKit> kits)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.kits_del({0}::int8);", (object)playerid);
            connection.Open();
            command.ExecuteNonQuery();
            foreach (PlayerKit kit in kits)
            {
                command.CommandType = System.Data.CommandType.Text;
                command.CommandText = string.Format("select * from  rust_unturned.kit_add({0}::int8,'{1}'::text,'{2}'::timestamp);",
                     (object)playerid,
                     kit.kitID,
                     kit.kitLastUse.ToString("yyyy-MM-dd HH:mm:ss"));
                connection.Open();
                command.ExecuteNonQuery();
                connection.Close();
            }
            connection.Close();
            return true;
        }

        internal bool IsPlayerExists(ulong playerid)
        {

            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.is_player_exists({0});", (object)playerid);
            connection.Open();
            bool obj = (bool)command.ExecuteScalar();
            connection.Close();
            return obj;
        }

        public void GetLockersAsync()
        {
            List<StorageItem> storages = GetLockers();
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.lockerModule.CheckStorages(storages));
        }

        public List<StorageItem> GetLockers()
        {
            List<StorageItem> kits = new List<StorageItem>();
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_get();");
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
                kits.Add(new StorageItem
                {
                    itemID = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(1)),
                    instanceID = Convert.ToUInt32(NpgsqlDataReader1.GetInt64(2)),
                    lockItemType = NpgsqlDataReader1.GetInt32(3) == 1 ? ELockItemType.storage : ELockItemType.door,
                    lockType = NpgsqlDataReader1.GetInt32(4) == 1 ? ELockType.keylock : ELockType.codelock,
                    code = NpgsqlDataReader1.GetString(5),
                    players = new List<ulong>(),
                    pos = new UnityEngine.Vector3
                    {
                        x = (float)NpgsqlDataReader1.GetDouble(6),
                        y = (float)NpgsqlDataReader1.GetDouble(7),
                        z = (float)NpgsqlDataReader1.GetDouble(8),
                    }
                });
            command.CommandText = string.Format("select * from  rust_unturned.lockers_players_get();");
            NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
            {
                uint instanceID = Convert.ToUInt32(NpgsqlDataReader1.GetInt64(1));
                if (kits.Exists(x => x.instanceID == instanceID))
                {
                    kits.Find(x => x.instanceID == instanceID).players.Add(Convert.ToUInt32(NpgsqlDataReader1.GetInt64(2)));
                }
            }
            connection.Close();
            return kits;
        }

        public bool SaveLockersAsync(List<StorageItem> storage)
        {
            return SaveLockers(storage);
        }

        public bool SaveLockers(List<StorageItem> kits)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_del();");
            connection.Open();
            foreach (StorageItem kit in kits)
            {
                command.CommandType = System.Data.CommandType.Text;
                command.CommandText = string.Format("select * from  rust_unturned.lockers_add({0}::int8,{1}::int4,{2}::int4,{3}::int4,'{4}'::text,{5}::float,{6}::float,{7}::float);",
                     kit.instanceID,
                     kit.itemID,
                     kit.lockItemType == ELockItemType.storage ? 1 : 0,
                     kit.lockType == ELockType.keylock ? 1 : 0,
                     kit.code,
                     kit.pos.x.ToString().Replace(",", "."),
                     kit.pos.y.ToString().Replace(",", "."),
                     kit.pos.z.ToString().Replace(",", ".")
                );
                foreach (ulong player in kit.players)
                {
                    command.CommandText += string.Format("select * from  rust_unturned.lockers_add_player({0}::int8,{1}::int8);",
                         kit.instanceID,
                         player
                    );
                }
                command.ExecuteNonQuery();
            }
            connection.Close();
            return true;
        }

        public bool SaveLockerAsync(StorageItem storage)
        {
            return SaveLocker(storage);
        }

        public bool SaveLocker(StorageItem kit)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_del({0}::int8);", kit.instanceID);
            connection.Open();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_add({0}::int8,{1}::int4,{2}::int4,{3}::int4,'{4}',{5},{6},{7});",
                 kit.instanceID,
                 kit.itemID,
                 kit.lockItemType == ELockItemType.storage ? 1 : 0,
                 kit.lockType == ELockType.keylock ? 1 : 0,
                 kit.code,
                 kit.pos.x.ToString().Replace(",", "."),
                 kit.pos.y.ToString().Replace(",", "."),
                 kit.pos.z.ToString().Replace(",", ".")
            );
            foreach (ulong player in kit.players)
            {
                command.CommandText += string.Format("select * from  rust_unturned.lockers_add_player({0}::int8,{1}::int8);",
                     kit.instanceID,
                     player
                );
            }
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public bool SaveLockerAsync(uint storage)
        {
            return SaveLocker(storage);
        }

        public bool SaveLocker(uint kit)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_del({0}::int8);", kit);
            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public void GetSleepersAsync()
        {
            List<SleeperPackDB> p = GetSleepers();
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.sleepingModule.LoadSleepersFinish(p));
        }

        public List<SleeperPackDB> GetSleepers()
        {
            List<SleeperPackDB> sleeper = new List<SleeperPackDB>();
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.sleeper_get();");
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
                sleeper.Add(new SleeperPackDB
                {
                    playerid = Convert.ToUInt64(NpgsqlDataReader1.GetInt64(1)),
                    playerName = NpgsqlDataReader1.GetString(2),
                    position = new UnityEngine.Vector3(
                        (float)NpgsqlDataReader1.GetDouble(4),
                        (float)NpgsqlDataReader1.GetDouble(5),
                        (float)NpgsqlDataReader1.GetDouble(6)
                    ),
                    exitPoint = NpgsqlDataReader1.GetDateTime(7),
                    instanceID = Convert.ToUInt32(NpgsqlDataReader1.GetInt32(3)),
                    inventory = new Helpers.InventoryHelper.ListInventory()
                });
            command.CommandText = string.Format("select * from   шеу");
            NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
            {
                ulong playerid = Convert.ToUInt64(NpgsqlDataReader1.GetInt64(1));
                string itemStatus = NpgsqlDataReader1.GetString(2);
                bool isClothes = false;
                if (itemStatus == "hat")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.hat = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.hatQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.hatState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "shirt")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.shirt = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.shirtQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.shirtState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "pants")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.pants = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.pantsQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.pantsState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "vest")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.vest = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.vestQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.vestState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "backpack")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.backpack = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.backpackQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.backpackState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "mask")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.mask = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.maskQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.maskState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (itemStatus == "glasses")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.glasses = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3));
                        l.inventory.glassesQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5));
                        l.inventory.glassesState = Convert.FromBase64String(NpgsqlDataReader1.GetString(6));
                    }
                    isClothes = true;
                }
                if (!isClothes)
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null) l.inventory.items.Add(new Helpers.InventoryHelper.InventoryItem
                    {
                        id = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(3)),
                        amount = Convert.ToByte(NpgsqlDataReader1.GetInt32(4)),
                        quality = Convert.ToByte(NpgsqlDataReader1.GetInt32(5)),
                        state = Convert.FromBase64String(NpgsqlDataReader1.GetString(6)),
                        x = Convert.ToByte(NpgsqlDataReader1.GetInt32(7)),
                        y = Convert.ToByte(NpgsqlDataReader1.GetInt32(8)),
                        rot = Convert.ToByte(NpgsqlDataReader1.GetInt32(9)),
                        page = Convert.ToByte(NpgsqlDataReader1.GetInt32(10)),
                        x_deadpack = Convert.ToByte(NpgsqlDataReader1.GetInt32(11)),
                        y_deadpack = Convert.ToByte(NpgsqlDataReader1.GetInt32(12))
                    });
                }
            }
            connection.Close();
            return sleeper;
        }

        public bool SaveSleeperAsync(ulong playerid, SleeperPackDB sleeper)
        {
            if (sleeper == null) Task.Run(() => ClearSleeper(playerid, sleeper));
            else Task.Run(() => SaveSleeper(playerid, sleeper));
            return true;
        }
        public bool SaveSleepersAsync(ulong playerid, List<SleeperPackDB> sleeper)
        {
            Task.Run(() => SaveSleepers(playerid, sleeper));
            return true;
        }

        public bool SaveSleeper(ulong playerid, SleeperPackDB sleeper)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from rust_unturned.sleeper_add({0}::int8, '{1}'::text, {2}::int8, {3}::float8, {4}::float8, {5}::float8, '{6}'::timestamp);",
                (object)playerid,
                sleeper.playerName,
                sleeper.instanceID,
                sleeper.position.x.ToString().Replace(",", "."),
                sleeper.position.y.ToString().Replace(",", "."),
                sleeper.position.z.ToString().Replace(",", "."),
                sleeper.exitPoint.ToString("yyyy-MM-dd HH:mm:ss"));
            connection.Open();
            command.ExecuteNonQuery();
            string text = "";
            foreach (Helpers.InventoryHelper.InventoryItem item in sleeper.inventory.items)
                text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "inventory",
                item.id,
                item.amount,
                item.quality,
                Convert.ToBase64String(item.state),
                item.x,
                item.y,
                item.rot,
                item.page,
                item.x_deadpack,
                item.y_deadpack);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "hat",
                sleeper.inventory.hat,
                0,
                sleeper.inventory.hatQuality,
                Convert.ToBase64String(sleeper.inventory.hatState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "mask",
                sleeper.inventory.mask,
                0,
                sleeper.inventory.maskQuality,
                Convert.ToBase64String(sleeper.inventory.maskState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "glasses",
                sleeper.inventory.glasses,
                0,
                sleeper.inventory.glassesQuality,
                Convert.ToBase64String(sleeper.inventory.glassesState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "vest",
                sleeper.inventory.vest,
                0,
                sleeper.inventory.vestQuality,
                Convert.ToBase64String(sleeper.inventory.vestState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "backpack",
                sleeper.inventory.backpack,
                0,
                sleeper.inventory.backpackQuality,
                Convert.ToBase64String(sleeper.inventory.backpackState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "shirt",
                sleeper.inventory.shirt,
                0,
                sleeper.inventory.shirtQuality,
                Convert.ToBase64String(sleeper.inventory.shirtState),
                255,
                255,
                255,
                255,
                255,
                255);
            text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                (object)playerid,
                "pants",
                sleeper.inventory.pants,
                0,
                sleeper.inventory.pantsQuality,
                Convert.ToBase64String(sleeper.inventory.pantsState),
                255,
                255,
                255,
                255,
                255,
                255);
            command.CommandText = text;
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }
        public bool SaveSleepers(ulong playerid, List<SleeperPackDB> sleepers)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = "";
            foreach (SleeperPackDB sleeper in sleepers)
                command.CommandText += string.Format("select * from rust_unturned.sleeper_add({0}::int8, '{1}'::text {2}::int8, {3}::float8, {4}::float8, {5}::float8, '{6}'::timestamp);",
                    (object)playerid,
                    sleeper.playerName,
                    sleeper.instanceID,
                    sleeper.position.x.ToString().Replace(",", "."),
                    sleeper.position.y.ToString().Replace(",", "."),
                    sleeper.position.z.ToString().Replace(",", "."),
                    sleeper.exitPoint.ToString("yyyy-MM-dd HH:mm:ss"));
            connection.Open();
            command.ExecuteNonQuery();
            foreach (SleeperPackDB sleeper in sleepers)
            {
                string text = "";
                foreach (Helpers.InventoryHelper.InventoryItem item in sleeper.inventory.items)
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                    (object)playerid,
                    "inventory",
                    item.id,
                    item.amount,
                    item.quality,
                    Convert.ToBase64String(item.state),
                    item.x,
                    item.y,
                    item.rot,
                    item.page,
                    item.x_deadpack,
                    item.y_deadpack);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "hat",
                        sleeper.inventory.hat,
                        0,
                        sleeper.inventory.hatQuality,
                        Convert.ToBase64String(sleeper.inventory.hatState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "mask",
                        sleeper.inventory.mask,
                        0,
                        sleeper.inventory.maskQuality,
                        Convert.ToBase64String(sleeper.inventory.maskState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "glasses",
                        sleeper.inventory.glasses,
                        0,
                        sleeper.inventory.glassesQuality,
                        Convert.ToBase64String(sleeper.inventory.glassesState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "vest",
                        sleeper.inventory.vest,
                        0,
                        sleeper.inventory.vestQuality,
                        Convert.ToBase64String(sleeper.inventory.vestState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "backpack",
                        sleeper.inventory.backpack,
                        0,
                        sleeper.inventory.backpackQuality,
                        Convert.ToBase64String(sleeper.inventory.backpackState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "shirt",
                        sleeper.inventory.shirt,
                        0,
                        sleeper.inventory.shirtQuality,
                        Convert.ToBase64String(sleeper.inventory.shirtState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                    text += string.Format("select * from  rust_unturned.sleeper_add_item({0}::int8, '{1}'::text, {2}::int4, {3}::int4, {4}::int4, '{5}'::text, {6}::int4, {7}::int4, {8}::int4, {9}::int4, {10}::int4, {11}::int4);",
                        (object)playerid,
                        "pants",
                        sleeper.inventory.pants,
                        0,
                        sleeper.inventory.pantsQuality,
                        Convert.ToBase64String(sleeper.inventory.pantsState),
                        255,
                        255,
                        255,
                        255,
                        255,
                        255);
                command.CommandText = text;
                command.ExecuteNonQuery();
            }
            connection.Close();
            return true;
        }

        public bool ClearSleeper(ulong playerid, SleeperPackDB sleeper)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.sleeper_clear({0}::int8);", (object)playerid);
            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }
    }

    public class PlayerInfo
    {
        public ulong playerid;
        public string playername;
        public string image;
        public long level;
        public long exp;
        public long money;
        public bool isDead;
        public DateTime startGame;
    }
}
