using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DRustSystem.Component;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.Locker;
using DRustSystem.Modules.Respawn;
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
            Console.WriteLine(command.CommandText);
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            if (NpgsqlDataReader1.Read())
                p = new PlayerInfo
                {
                    playerid = playerid,
                    playername = NpgsqlDataReader1.GetString(1),
                    image = NpgsqlDataReader1.GetString(2),
                    level = NpgsqlDataReader1.GetInt64(3),
                    exp = NpgsqlDataReader1.GetInt64(4),
                    money = NpgsqlDataReader1.GetInt64(5),
                    isDead = NpgsqlDataReader1.GetBoolean(6),
                    startGame = NpgsqlDataReader1.GetDateTime(7)
                };
            connection.Close();
            Console.WriteLine("Player loaded");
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
            Console.WriteLine(command.CommandText);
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
                Console.WriteLine(command.CommandText);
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

        public bool SaveBedAsync(BedPosition bed)
        {
            Task.Run(() => SaveBed(bed));
            return true;
        }

        public bool ClearBedAsync(uint instance_id)
        {
            Task.Run(() => ClearBed(instance_id));
            return true;
        }

        public bool SaveBed(BedPosition bed)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.bed_del({0}::int8);", bed.instanceID);
            connection.Open();
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
            command.ExecuteNonQuery();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.bed_add({0}::int8,{1}::int8,{2}::text);", bed.instanceID, bed.playerid, bed.bedName);
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public bool ClearBed(uint instance_id)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.bed_del({0}::int8);", instance_id);
            connection.Open();
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public List<BedPosition> GetBeds()
        {
            List<BedPosition> kits = new List<BedPosition>();
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from rust_unturned.bed_get();");
            Console.WriteLine(command.CommandText);
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            while (NpgsqlDataReader1.Read())
                kits.Add(new BedPosition
                {
                    instanceID = (ushort)NpgsqlDataReader1.GetInt64(0),
                    playerid = (uint)NpgsqlDataReader1.GetInt64(1),
                    bedName = NpgsqlDataReader1.GetString(2),
                });
            NpgsqlDataReader1.Close();
            connection.Close();
            return kits;
        }


        public void GetLockersAsync()
        {
            List<StorageItemTemp> storages = GetLockers();
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.lockerModule.CheckStorages(storages));
        }

        public List<StorageItemTemp> GetLockers()
        {
            List<StorageItemTemp> kits = new List<StorageItemTemp>();
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_get();");
            Console.WriteLine(command.CommandText);
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            int i = NpgsqlDataReader1.GetOrdinal("itemid");
            Console.WriteLine("ItemID Index " + i);
            while (NpgsqlDataReader1.Read())
                kits.Add(new StorageItemTemp
                {
                    itemID = (ushort)NpgsqlDataReader1.GetInt32(0),
                    tempID = (uint)NpgsqlDataReader1.GetInt64(1),
                    lockItemType = NpgsqlDataReader1.GetInt32(2) == 1 ? ELockItemType.storage : ELockItemType.door,
                    lockType = NpgsqlDataReader1.GetInt32(3) == 1 ? ELockType.keylock : ELockType.codelock,
                    code = NpgsqlDataReader1.GetString(4),
                    players = new List<ulong>(),
                    pos = new UnityEngine.Vector3
                    {
                        x = (float)NpgsqlDataReader1.GetDouble(5),
                        y = (float)NpgsqlDataReader1.GetDouble(6),
                        z = (float)NpgsqlDataReader1.GetDouble(7),
                    }
                });
            NpgsqlDataReader1.Close();
            command.CommandText = string.Format("select * from  rust_unturned.lockers_players_get();");
            Console.WriteLine(command.CommandText);
            NpgsqlDataReader1 = command.ExecuteReader();
            while (NpgsqlDataReader1.Read())
            {
                uint instanceID = (uint)NpgsqlDataReader1.GetInt64(1);
                if (kits.Exists(x => x.tempID == instanceID))
                    kits.Find(x => x.tempID == instanceID).players.Add((ulong)NpgsqlDataReader1.GetInt64(0));
            }
            Console.WriteLine("DB Lockers - Count: " + kits.Count);
            connection.Close();
            return kits;
        }

        public bool SaveLockersAsync(List<StorageItemTemp> storage)
        {
            return SaveLockers(storage);
        }

        public bool SaveLockers(List<StorageItemTemp> kits)
        {
            Console.WriteLine("DB Lockers - Save Count: " + kits.Count);
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_del();");
            command.ExecuteNonQuery();
            connection.Open();
            foreach (StorageItemTemp kit in kits)
            {
                command.CommandType = System.Data.CommandType.Text;
                command.CommandText = string.Format("select * from  rust_unturned.lockers_add({0}::int8,{1}::int4,{2}::int4,{3}::int4,'{4}'::text,{5}::float,{6}::float,{7}::float);",
                     kit.tempID,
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
                         kit.tempID,
                         player
                    );
                }
                Console.WriteLine("DB Lockers - Command: " + command.CommandText);
                command.ExecuteNonQuery();
            }
            connection.Close();
            return true;
        }

        public bool SaveLocker(StorageItemTemp kit)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_del({0}::int8);", kit.tempID);
            connection.Open();
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
            command.ExecuteNonQuery();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.lockers_add({0}::int8,{1}::int4,{2}::int4,{3}::int4,'{4}',{5},{6},{7});",
                 kit.tempID,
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
                     kit.tempID,
                     player
                );
            }
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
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
            Console.WriteLine("DB Lockers - Command: " + command.CommandText);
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
            command.CommandText = string.Format("select * from rust_unturned.sleeper_get();");
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            while (NpgsqlDataReader1.Read())
                sleeper.Add(new SleeperPackDB
                {
                    playerid = Convert.ToUInt64(NpgsqlDataReader1.GetInt64(0)),
                    playerName = NpgsqlDataReader1.GetString(1),
                    position = new UnityEngine.Vector3(
                        (float)NpgsqlDataReader1.GetDouble(3),
                        (float)NpgsqlDataReader1.GetDouble(4),
                        (float)NpgsqlDataReader1.GetDouble(5)
                    ),
                    exitPoint = NpgsqlDataReader1.GetDateTime(6),
                    instanceID = Convert.ToUInt32(NpgsqlDataReader1.GetInt32(2)),
                    inventory = new Helpers.InventoryHelper.ListInventory()
                });
            connection.Close();
            connection.Open();
            command.CommandText = string.Format("select * from rust_unturned.sleeper_get_items();");
            NpgsqlDataReader1 = command.ExecuteReader();
            while (NpgsqlDataReader1.Read())
            {
                ulong playerid = Convert.ToUInt64(NpgsqlDataReader1.GetInt64(0));
                string itemStatus = NpgsqlDataReader1.GetString(1);
                bool isClothes = false;
                if (itemStatus == "hat")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.hat = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.hatQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.hatState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "shirt")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.shirt = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.shirtQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.shirtState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "pants")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.pants = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.pantsQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.pantsState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "vest")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.vest = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.vestQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.vestState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "backpack")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.backpack = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.backpackQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.backpackState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "mask")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.mask = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.maskQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.maskState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (itemStatus == "glasses")
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null)
                    {
                        l.inventory.glasses = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2));
                        l.inventory.glassesQuality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4));
                        l.inventory.glassesState = Convert.FromBase64String(NpgsqlDataReader1.GetString(5));
                    }
                    isClothes = true;
                }
                if (!isClothes)
                {
                    SleeperPackDB l = sleeper.Find(x => x.playerid == playerid);
                    if (l != null) l.inventory.items.Add(new Helpers.InventoryHelper.InventoryItem
                    {
                        id = Convert.ToUInt16(NpgsqlDataReader1.GetInt32(2)),
                        amount = Convert.ToByte(NpgsqlDataReader1.GetInt32(3)),
                        quality = Convert.ToByte(NpgsqlDataReader1.GetInt32(4)),
                        state = Convert.FromBase64String(NpgsqlDataReader1.GetString(5)),
                        x = Convert.ToByte(NpgsqlDataReader1.GetInt32(6)),
                        y = Convert.ToByte(NpgsqlDataReader1.GetInt32(7)),
                        rot = Convert.ToByte(NpgsqlDataReader1.GetInt32(8)),
                        page = Convert.ToByte(NpgsqlDataReader1.GetInt32(9)),
                        x_deadpack = Convert.ToByte(NpgsqlDataReader1.GetInt32(10)),
                        y_deadpack = Convert.ToByte(NpgsqlDataReader1.GetInt32(11))
                    });
                }
            }
            connection.Close();
            return sleeper;
        }

        public void GetLearns(ulong steamID)
        {
            List<ushort> p = GetLearnsAsync(steamID);
            TaskDispatcher.QueueOnMainThread(() => Plugin.Instance.craftModule.SetLearn(steamID, p));
        }

        public List<ushort> GetLearnsAsync(ulong steamID)
        {
            List<ushort> learn = new List<ushort>();
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format($"select * from rust_unturned.learn_get({steamID}::int8);");
            connection.Open();
            NpgsqlDataReader NpgsqlDataReader1 = command.ExecuteReader();
            while (NpgsqlDataReader1.Read())
                learn.Add(Convert.ToUInt16(NpgsqlDataReader1.GetInt32(0)));
            connection.Close();
            return learn;
        }

        public void SaveLearns(ulong steamID, List<ushort> learns)
        {
            Task.Run(() => SaveLearnsAsync(steamID, learns));
            
        }

        public void SaveLearnsAsync(ulong steamID, List<ushort> learns)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            string text = $"select * from rust_unturned.learn_del({steamID}::int8);";
            foreach (ushort learn in learns)
            {
                text += $"select * from rust_unturned.learn_add({steamID}::int8, {learn}::int4);";
            }
            command.CommandText = text;
            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();
            return;
        }

        public bool SaveSleeperAsync(ulong playerid, SleeperPackDB sleeper)
        {
            if (sleeper == null) Task.Run(() => ClearSleeper(playerid));
            else Task.Run(() => SaveSleeper(playerid, sleeper));
            return true;
        }
        public bool SaveSleepersAsync(List<SleeperPackDB> sleeper)
        {
            Task.Run(() => ClearSleepers(sleeper));
            Task.Run(() => SaveSleepers(sleeper));
            return true;
        }

        public bool SaveSleeper(ulong playerid, SleeperPackDB sleeper)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            ClearSleeper(playerid);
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
        public bool SaveSleepers(List<SleeperPackDB> sleepers)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = "";
            foreach (SleeperPackDB sleeper in sleepers)
                command.CommandText += string.Format("select * from rust_unturned.sleeper_add({0}::int8, '{1}'::text {2}::int8, {3}::float8, {4}::float8, {5}::float8, '{6}'::timestamp);",
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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
                    (object)sleeper.playerid,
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

        public bool ClearSleeper(ulong playerid)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.sleeper_clear({0}::int8);", (object)playerid);
            Console.WriteLine("Clear sleeper: " + command.CommandText);
            connection.Open();
            command.ExecuteNonQuery();
            connection.Close();
            return true;
        }

        public bool ClearSleepers(List<SleeperPackDB> sleepers)
        {
            NpgsqlConnection connection = new NpgsqlConnection(connect);
            NpgsqlCommand command = connection.CreateCommand();
            command.CommandType = System.Data.CommandType.Text;
            command.CommandText = string.Format("select * from  rust_unturned.sleeper_clear();");
            Console.WriteLine("Clear sleepers: " + command.CommandText);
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
