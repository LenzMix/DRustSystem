using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Serialization;
using DRustSystem.Modules.Building;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.Door;
using DRustSystem.Modules.Kits;
using DRustSystem.Modules.Locker;
using DRustSystem.Modules.Loot;
using DRustSystem.Modules.Recycle;
using DRustSystem.Modules.Respawn;

namespace DRustSystem
{
    public class XMLBaseStorage
    {
        // Конфиг китов
        public static KitConfig LoadKits()
        {
            if (!File.Exists("Plugins/DRustSystem/Kits.xml"))
                return CreateKit();
            return (KitConfig)new XmlSerializer(typeof(KitConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Kits.xml")));
        }

        public static void SaveKits(KitConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(KitConfig));
            StringWriter stringWriter = new StringWriter();
            KitConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Kits.xml", stringWriter.ToString());
        }

        private static KitConfig CreateKit()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(KitConfig));
            StringWriter stringWriter = new StringWriter();
            KitConfig o = new KitConfig
            {
                ID = 100,
                IDKey = 1000,
                Packs = new List<KitPack>
                {
                    new KitPack
                    {
                        kitID = "kit_id",
                        kitName = "KIT NAME",
                        kitDescription = "KIT DESCR",
                        kitImage = "KIT IMAGE",
                        kitLink = "Ссылка на предмет в магазине",
                        cooldownTimer = 3600,
                        permissionName = "kit.permission",
                        items = new List<KitItem> {
                            new KitItem
                            {
                                itemID = 1,
                                amount = 100,
                                quality = 100,
                                count = 10,
                                state = new byte[0],
                                
                            }
                        }
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Kits.xml", stringWriter.ToString());
            return o;
        }

        // Конфиг респавна
        public static RespawnConfig LoadRespawns()
        {
            if (!File.Exists("Plugins/DRustSystem/Respawns.xml"))
                return CreateRespawns();
            return (RespawnConfig)new XmlSerializer(typeof(RespawnConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Respawns.xml")));
        }

        public static void SaveRespawns(RespawnConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(RespawnConfig));
            StringWriter stringWriter = new StringWriter();
            RespawnConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Respawns.xml", stringWriter.ToString());
        }

        private static RespawnConfig CreateRespawns()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(RespawnConfig));
            StringWriter stringWriter = new StringWriter();
            RespawnConfig o = new RespawnConfig
            {
                RespawnUI = 1001,
                RespawnUIKey = 200,
                BedUI = 1002,
                BedUIKey = 201,
                mapImageURL = "https://",
                maxSectors = 10000,
                maxHouseCount = 15,
                maxX = 10000f,
                minX = -10000f,
                maxY = 10000f,
                minY = -10000f,
                minRadius = 30f,
                respawnRules = new List<RespawnRule>
                {
                    new RespawnRule
                    {
                        permission = "respawn.standart",
                        startFood = 20,
                        startHealth = 20,
                        startVirus = 20,
                        startWater = 20,
                        reloadSeconds = 300f,
                        teleportSeconds = 3f,
                        items = new List<ushort>
                        {
                            1,
                            2
                        },
                        itemsPriority = 1,
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Respawns.xml", stringWriter.ToString());
            return o;
        }

        // Конфиг локеров
        public static LockerConfig LoadLockers()
        {
            if (!File.Exists("Plugins/DRustSystem/Lockers.xml"))
                return CreateLockers();
            return (LockerConfig)new XmlSerializer(typeof(LockerConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Lockers.xml")));
        }

        public static void SaveLockers(LockerConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(LockerConfig));
            StringWriter stringWriter = new StringWriter();
            LockerConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Lockers.xml", stringWriter.ToString());
        }

        private static LockerConfig CreateLockers()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(LockerConfig));
            StringWriter stringWriter = new StringWriter();
            LockerConfig o = new LockerConfig
            {
                LockUIID = 40001,
                KeyLockUIID = 58,
                codeLockID = 40230,
                keyLockID = 40254,
                damagePerWrongCode = 5,
                WrongCodeEffectID = 0,
                WrongKeyEffectID = 0,
                GoodCodeEffectID = 0,
                GoodKeyEffectID = 0,
                HornEffectID = 0,
                storageLockers = new List<LockUpdate>
                {
                    new LockUpdate
                    {
                        lockName = "Маленький деревянный ящик",
                        items = new List<LockItem>
                        {
                            new LockItem
                            {
                                itemID = 40313,
                                lockType = ELockType.none
                            },
                            new LockItem
                            {
                                itemID = 40314,
                                lockType = ELockType.keylock
                            },
                            new LockItem
                            {
                                itemID = 40315,
                                lockType = ELockType.codelock
                            }
                        }
                    }
                },
                doorLockers = new List<LockUpdate>
                {
                    new LockUpdate
                    {
                        lockName = "Деревянная дверь",
                        items = new List<LockItem>
                        {
                            new LockItem
                            {
                                itemID = 40216,
                                lockType = ELockType.none
                            },
                            new LockItem
                            {
                                itemID = 40222,
                                lockType = ELockType.keylock
                            },
                            new LockItem
                            {
                                itemID = 40217,
                                lockType = ELockType.codelock
                            }
                        }
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Lockers.xml", stringWriter.ToString());
            return o;
        }

        // Конфиг переработчиков
        public static RecycleConfig LoadRecycles()
        {
            if (!File.Exists("Plugins/DRustSystem/Recycles.xml"))
                return CreateRecycles();
            return (RecycleConfig)new XmlSerializer(typeof(RecycleConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Recycles.xml")));
        }

        public static void SaveRecycles(RecycleConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(RecycleConfig));
            StringWriter stringWriter = new StringWriter();
            RecycleConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Recycles.xml", stringWriter.ToString());
        }

        private static RecycleConfig CreateRecycles()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(RecycleConfig));
            StringWriter stringWriter = new StringWriter();
            RecycleConfig o = new RecycleConfig
            {
                UIID = 8222,
                UIKey = 123,
                RecycleID = new List<ushort> { 2 },
                OvenID = new List<ushort> { 1 },
                RepairID = new List<ushort> { 2 },
                ovenGases = new List<OvenGas>
                {
                    new OvenGas
                    {
                        id = 1,
                        timePerItem = 2,
                        getItems = new List<ItemInfo>
                        {
                            new ItemInfo
                            {
                                id = 12,
                                isAmountable = true,
                                amountInt = 100,
                                quality = 100,
                                chance = 100,
                                state = new byte[16],
                            }
                        }
                    }
                },
                recycleItems = new List<RecycleItem>
                {
                    new RecycleItem
                    {
                        id = 1,
                        isAmountable = true,
                        isQualityCheck = true,
                        getItems = new List<ItemInfo>
                        {
                            new ItemInfo
                            {
                                id = 12,
                                isAmountable = true,
                                amountInt = 100,
                                quality = 100,
                                chance = 100,
                                state = new byte[16],
                            }
                        }
                    }
                },
                ovenItems = new List<OvenItem>
                {
                    new OvenItem
                    {
                        id = 14,
                        getItems = new List<ItemInfo>
                        {
                            new ItemInfo
                            {
                                id = 12,
                                isAmountable = true,
                                amountInt = 100,
                                quality = 1,
                                chance = 100,
                                state = new byte[16],
                            }
                        },

                    }
                },
                nfzItems = new List<OvenItem>
                {
                    new OvenItem
                    {
                        id = 14,
                        getItems = new List<ItemInfo>
                        {
                            new ItemInfo
                            {
                                id = 12,
                                isAmountable = true,
                                amountInt = 100,
                                quality = 1,
                                chance = 100,
                                state = new byte[16],
                            }
                        },

                    }
                },
                repairItems = new List<RepairItem>
                {
                    new RepairItem
                    {
                        id = 100,
                        isQualityUse = true,
                        getItems = new List<ItemInfo>
                        {
                            new ItemInfo
                            {
                                id = 1,
                                amountInt = 300,
                                state = new byte[16],
                                chance = 100,
                                quality = 100,
                                isAmountable = true
                            }
                        }
                    }
                },
                recycleTime = 2f
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Recycles.xml", stringWriter.ToString());
            return o;
        }

        // Конфиг крафта
        public static CraftConfig LoadCrafts()
        {
            if (!File.Exists("Plugins/DRustSystem/Crafts.xml"))
                return CreateCrafts();
            return (CraftConfig)new XmlSerializer(typeof(CraftConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Crafts.xml")));
        }

        public static void SaveCrafts(CraftConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(CraftConfig));
            StringWriter stringWriter = new StringWriter();
            CraftConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Crafts.xml", stringWriter.ToString());
        }

        private static CraftConfig CreateCrafts()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(CraftConfig));
            StringWriter stringWriter = new StringWriter();
            CraftConfig o = new CraftConfig
            {
                UIID = 8222,
                UIKey = 123,
                multipleWithoutTable = 0.1f,
                radiusTableWork = 15f,
                tables = new List<CraftTable>
                {
                    new CraftTable
                    {
                        id = 2001,
                        level = 1,
                    },
                    new CraftTable
                    {
                        id = 2002,
                        level = 2,
                    },
                    new CraftTable
                    {
                        id = 2003,
                        level = 3,
                    }
                },
                learnTables = new List<CraftTable>
                {
                    new CraftTable
                    {
                        id = 2001,
                        level = 1,
                    }
                },
                crafts = new List<Craft>
                {
                    new Craft
                    {
                        type = craftType.other,
                        id = 1050,
                        amount = 100,
                        quality = 100,
                        MaxAmountItems = 20,
                        seconds = 30f,
                        isAmountable = true,
                        secondsAdditionalPerCount = 5f,
                        levelTableNeed = 1,
                        isNeedToLearn = false,
                        needToLearn = 1050,
                        needs = new List<Need>
                        {
                            new Need
                            {
                                id = 30000,
                                count = 3000,
                                isAmountable = true
                            }
                        }
                    }
                },
                learns = new List<Learn>
                {
                    new Learn
                    {
                        id = 1050,
                        learnedId = 1030,
                        needs = new List<Need>
                        {
                            new Need
                            {
                                id = 30000,
                                count = 3000,
                                isAmountable = true
                            }
                        }
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Crafts.xml", stringWriter.ToString());
            return o;
        }

        // Конфиг строительства
        public static BuildingConfig LoadBuildings()
        {
            if (!File.Exists("Plugins/DRustSystem/Buildings.xml"))
                return CreateBuildings();
            return (BuildingConfig)new XmlSerializer(typeof(BuildingConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Buildings.xml")));
        }

        public static void SaveBuildings(BuildingConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(BuildingConfig));
            StringWriter stringWriter = new StringWriter();
            BuildingConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Buildings.xml", stringWriter.ToString());
        }

        private static BuildingConfig CreateBuildings()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(BuildingConfig));
            StringWriter stringWriter = new StringWriter();
            BuildingConfig o = new BuildingConfig
            {
                BuildUIID = 9000,
                UpgradeUIID = 9001,
                IDKey = 123,
                shelfs = new List<ushort> { 1234, 1235, 1236 },
                sheldRadius = 50f,
                repairTools = new List<ushort> { 73 },
                upgradeTools = new List<ushort> { 73 },
                structureItems = new List<BuildItem>
                {
                    new BuildItem
                    {
                        id = 1000,
                        buildLevel = EBuildLevel.basic,
                        Name = "Стена палочная",
                        Description = "Это же просто стенка, пиздец гавно",
                        damagePerTenMinute = 10,
                        costPer10minutes = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 100,
                                isAmountable = true,
                            }
                        },
                        repairPerUse = 10,
                        costPerFix = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 10,
                                isAmountable = true,
                            }
                        },
                        needs= new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 10,
                                isAmountable = true,
                            }
                        },
                        destroyMultipe = 0.6f
                    },
                    new BuildItem
                    {
                        id = 1001,
                        buildLevel = EBuildLevel.wood,
                        Name = "Стена деревянная",
                        Description = "Это стена уже получше. Есть ещё уровни stone, metal, mvk",
                        damagePerTenMinute = 10,
                        costPer10minutes = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 100,
                                isAmountable = true,
                            }
                        },
                        repairPerUse = 10,
                        costPerFix = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 10,
                                isAmountable = true,
                            }
                        },
                        needs= new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 10,
                                isAmountable = true,
                            }
                        },
                        destroyMultipe = 0.6f
                    }
                },
                barricadeItems = new List<BuildItem>
                {
                    new BuildItem
                    {
                        id = 1003,
                        buildLevel = EBuildLevel.basic,
                        Name = "Ящик",
                        Description = "Тут по сути список предметов, которые будут ломаться без шкафа. Надо указать стоимость починки, урон в 10 минут",
                        damagePerTenMinute = 10,
                        costPer10minutes = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 100,
                                isAmountable = true,
                            }
                        },
                        repairPerUse = 10,
                        costPerFix = new List<Need>
                        {
                            new Need
                            {
                                id = 3000,
                                count = 10,
                                isAmountable = true,
                            }
                        },
                        needs= new List<Need>()
                    }
                },
                buildClasses = new List<BuildClass>
                {
                    new BuildClass
                    {
                        Name = "Фундамент",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_foundament_button"
                    },
                    new BuildClass
                    {
                        Name = "Треугольный Фундамент",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_foundament_t_button"
                    },
                    new BuildClass
                    {
                        Name = "Пол",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_floor_button"
                    },
                    new BuildClass
                    {
                        Name = "ТПол",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_floor_t_button"
                    },
                    new BuildClass
                    {
                        Name = "Дырявый пол",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_hole_button"
                    },
                    new BuildClass
                    {
                        Name = "ТДырявый пол",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_hole_t_button"
                    },
                    new BuildClass
                    {
                        Name = "Лестница",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_ladder_button"
                    },
                    new BuildClass
                    {
                        Name = "Треугольная лестница",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_ladder_t_button"
                    },
                    new BuildClass
                    {
                        Name = "Спиральная лестница",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_ladder_s_button"
                    },
                    new BuildClass
                    {
                        Name = "L-Образная лестница",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_ladder_l_button"
                    },
                    new BuildClass
                    {
                        Name = "U образная лестница",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_ladder_u_button"
                    },
                    new BuildClass
                    {
                        Name = "Стена",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_wall_button"
                    },
                    new BuildClass
                    {
                        Name = "Пол стены",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_wall_half_button"
                    },
                    new BuildClass
                    {
                        Name = "Треть стены",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_wall_third_button"
                    },
                    new BuildClass
                    {
                        Name = "Дверной проём",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_door_button"
                    },
                    new BuildClass
                    {
                        Name = "Двойной проём",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_doubledoor_button"
                    },
                    new BuildClass
                    {
                        Name = "Оконный проём",
                        Description = "Описание",
                        buildabable = new List<ushort> { 0, 1, 2 },
                        UIButton = "build_window_button"
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Buildings.xml", stringWriter.ToString());
            return o;
        }
        public static LootConfig LoadLoot()
        {
            if (!File.Exists("Plugins/DRustSystem/Loots.xml"))
                return CreateLoots();
            return (LootConfig)new XmlSerializer(typeof(LootConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Loots.xml")));
        }

        public static void SaveLoots(LootConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(LootConfig));
            StringWriter stringWriter = new StringWriter();
            LootConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Loots.xml", stringWriter.ToString());
        }

        private static LootConfig CreateLoots()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(LootConfig));
            StringWriter stringWriter = new StringWriter();
            LootConfig o = new LootConfig
            {
                resources = new List<ResourceDamager>
                {
                    new ResourceDamager
                    {
                        resourceID = 1,
                        damages = new List<RDamage>
                        {
                            new RDamage
                            {
                                weapon = new List<ushort> {200,300},
                                damage = 20,
                                isResourcePerDamage = true,
                                resourcePerDamage = new List<RandomNeed>
                                {
                                    new RandomNeed
                                    {
                                        id = 40402,
                                        chance = 100,
                                        count = 200,
                                        isAmountable = true,
                                        isRandomAmount = true,
                                        maxAmount = 200,
                                        minAmount = 100
                                    }
                                },
                                resourcePerDestroy = new List<RandomNeed>
                                {
                                    new RandomNeed
                                    {
                                        id = 40402,
                                        chance = 100,
                                        count = 200,
                                        isAmountable = true,
                                        isRandomAmount = true,
                                        maxAmount = 200,
                                        minAmount = 100
                                    }
                                }
                            }
                        }
                    }
                },
                resourcesMultiple = new List<ResourceMultiple>
                {
                    new ResourceMultiple
                    {
                        weapon = 100,
                        multiple = 1.1f,
                        permission = "drust.resource.vip"
                    }
                },
                lootboxes = new List<LootBox>
                {
                    new LootBox
                    {
                        barricadeID = 1000,
                        isNeedKey = true,
                        keyID = 1234,
                        isDestroyKey = true,
                        isAmountableKey = true,
                        reloadTimer = 3600,
                        maxItems = 8,
                        minItems = 2,
                        items = new List<RandomNeed>
                        {
                            new RandomNeed
                            {
                                id = 40402,
                                chance = 100,
                                count = 200,
                                isAmountable = true,
                                isRandomAmount = true,
                                maxAmount = 200,
                                minAmount = 100
                            }
                        }
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Loots.xml", stringWriter.ToString());
            return o;
        }
        public static DoorConfig LoadDoors()
        {
            if (!File.Exists("Plugins/DRustSystem/Doors.xml"))
                return CreateDoors();
            return (DoorConfig)new XmlSerializer(typeof(DoorConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Doors.xml")));
        }

        public static void SaveDoors(DoorConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(DoorConfig));
            StringWriter stringWriter = new StringWriter();
            DoorConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Doors.xml", stringWriter.ToString());
        }

        private static DoorConfig CreateDoors()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(DoorConfig));
            StringWriter stringWriter = new StringWriter();
            DoorConfig o = new DoorConfig
            {
                doors = new List<DoorInfo>
                {
                    new DoorInfo
                    {
                        doorID = 1,
                        isDestroyKey = true,
                        isAmountableKey = true,
                        isNeedKey = true,
                        keyID = 1,
                        reloadTimer = 3000,
                    }
                },
                DoorBadEffect = 1000,
                DoorGoodEffect = 1001
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Doors.xml", stringWriter.ToString());
            return o;
        }

        public static AmmoConfig LoadAmmos()
        {
            if (!File.Exists("Plugins/DRustSystem/Ammo.xml"))
                return CreateAmmos();
            return (AmmoConfig)new XmlSerializer(typeof(AmmoConfig)).Deserialize((TextReader)new StringReader(File.ReadAllText("Plugins/DRustSystem/Ammo.xml")));
        }

        public static void SaveAmmos(AmmoConfig kit)
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(AmmoConfig));
            StringWriter stringWriter = new StringWriter();
            AmmoConfig lootBox = kit;
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)lootBox);
            File.WriteAllText("Plugins/DRustSystem/Ammo.xml", stringWriter.ToString());
        }

        private static AmmoConfig CreateAmmos()
        {
            XmlSerializer xmlSerializer = new XmlSerializer(typeof(AmmoConfig));
            StringWriter stringWriter = new StringWriter();
            AmmoConfig o = new AmmoConfig
            {
                UIID = 30012,
                UIKey = 30011,
                Weapons = new List<WeaponSetup>
                {
                    new WeaponSetup
                    {
                        weaponID = 363,
                        maxAmmo = 30,
                        ammoItems = new List<ushort>
                        {
                            1,2,3
                        }
                    }
                }
            };
            xmlSerializer.Serialize((TextWriter)stringWriter, (object)o);
            File.WriteAllText("Plugins/DRustSystem/Ammo.xml", stringWriter.ToString());
            return o;
        }
    }
}
