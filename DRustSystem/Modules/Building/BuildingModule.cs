using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using Rocket.Core;
using Rocket.Core.Assets;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.NetTransport;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Numerics;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;
using static HarmonyLib.Code;
using static SDG.Provider.SteamGetInventoryResponse;

namespace DRustSystem.Modules.Building
{
    public class ShelfCounter
    {
        public uint instanceID;
        public List<ShelfPayLeave> pays;
    }

    public class ShelfPayLeave
    {
        public ushort itemID;
        public float amount;
    }

    public class BuildingModule
    {
        public BuildingConfig config = null;
        public Coroutine damageStructureCoroutine = null;
        public BuildingUIController UIController = null;
        
        public List<BarricadeDrop> newBarricades = new List<BarricadeDrop>();
        public List<StructureDrop> newStructures = new List<StructureDrop>();

        public List<ShelfCounter> shelfs;

        public BuildingModule()
        {
            config = XMLBaseStorage.LoadBuildings();
            newBarricades = new List<BarricadeDrop>();
            newStructures = new List<StructureDrop>();
            StructureDrop.OnSalvageRequested_Global += OnSalvage;
            StructureManager.onDamageStructureRequested += OnUseRepair;
            StructureManager.onDeployStructureRequested += OnStructureBuild;
            BarricadeManager.onDeployBarricadeRequested += OnBarricadeBuild;
            StructureManager.onDamageStructureRequested += OnDamageStructure;
            //PlayerAnimator.OnLeanChanged_Global += OnLean;
            UIController = new BuildingUIController();
            shelfs = new List<ShelfCounter>();

            EffectManager.onEffectButtonClicked += UIController.OnButton;
            damageStructureCoroutine = Plugin.Instance.StartCoroutine(DamageStructuresRutineNew());

            Rocket.Core.Logging.Logger.Log("Building Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            config = null;
            StructureDrop.OnSalvageRequested_Global -= OnSalvage;
            StructureManager.onDamageStructureRequested -= OnUseRepair;
            StructureManager.onDeployStructureRequested -= OnStructureBuild;
            BarricadeManager.onDeployBarricadeRequested -= OnBarricadeBuild;
            StructureManager.onDamageStructureRequested -= OnDamageStructure;
            //PlayerAnimator.OnLeanChanged_Global -= OnLean;
            Plugin.Instance.StopCoroutine(damageStructureCoroutine);
            EffectManager.onEffectButtonClicked -= UIController.OnButton;
            UIController = null;

            Rocket.Core.Logging.Logger.Log("Buildings Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnDamageStructure(CSteamID instigatorSteamID,
                                       Transform structureTransform,
                                       ref ushort pendingTotalDamage,
                                       ref bool shouldAllow,
                                       EDamageOrigin damageOrigin)
        {
            Console.WriteLine("OnDestroyFoundament - Start");
            var drop = StructureManager.FindStructureByRootTransform(structureTransform);
            if (drop == null) return;
            Console.WriteLine("OnDestroyFoundament - Instance: " + drop.instanceID);

            var data = drop.GetServersideData();
            // Убеждаемся, что после этого удара структура умрёт
            if (data.structure.health > pendingTotalDamage) return;
            Console.WriteLine("OnDestroyFoundament - Low Health");

            BarricadeClear(drop, structureTransform);
        }

        private void BarricadeClear(StructureDrop drop, Transform transform)
        {
            StructureData data = drop.GetServersideData();
            // Собираем все близкие баррикады (радиус можно подправить; берём чуть больше клетки)
            var search = new List<RegionCoordinate>();
            var pos = data.point;
            float radius = 24f; // 1–2 чанка обычно достаточно; подстрой под карту

            Regions.getRegionsInRadius(pos, radius + 0.5f, search);
            Console.WriteLine("BarricadeClear - Get regions");
            var nearby = new List<Transform>();
            BarricadeManager.getBarricadesInRadius(pos, radius, search, nearby);
            Console.WriteLine("BarricadeClear - Barricades get count: " + nearby.Count());

            // Удаляем только те, что висят на этой структуре
            foreach (var t in nearby)
            {
                Console.WriteLine("BarricadeClear - Barricade Find");
                // Быстрый фильтр: родитель/прародитель — та же структура
                if (t == null) continue;

                var bDrop = BarricadeManager.FindBarricadeByRootTransform(t);
                Console.WriteLine("BarricadeClear - Drop instance: " + bDrop.instanceID);
                var origin = bDrop.model.position + UnityEngine.Vector3.up * 0.25f;

                if (Physics.Raycast(origin,
                                    UnityEngine.Vector3.down,
                                    out var hit,
                                    5.0f,
                                    RayMasks.STRUCTURE)) // важно: слой STRUCTURE
                {
                    // Какая структура под баррикадой?
                    Console.WriteLine("BarricadeClear - Drop instance: " + bDrop.instanceID + " find structure");
                    var carrier = StructureManager.FindStructureByRootTransform(hit.transform);
                    if (carrier != null && carrier.instanceID == drop.instanceID)
                    {
                        // Если это контейнер — закрыть всем
                        if (bDrop.interactable is InteractableStorage)
                        {
                            foreach (var sp in Provider.clients)
                            {
                                var inv = sp.player.inventory;
                                if (inv.isStoring && inv.storage != null &&
                                    inv.storage.GetInstanceID() == bDrop.instanceID)
                                {
                                    inv.closeStorage();
                                }
                            }
                        }

                        // Безопасно разрушаем баррикаду
                        if (BarricadeManager.tryGetRegion(bDrop.model.transform, out byte bx, out byte by, out ushort plant, out BarricadeRegion bRegion))
                        {
                            if (Plugin.Instance.lockerModule.storages.Exists(x => x.drop.instanceID == bDrop.instanceID))
                            {
                                Console.WriteLine("BarricadeClear - It's codelocked");
                                Plugin.Instance.lockerModule.storages.RemoveAll(x => x.drop.instanceID == bDrop.instanceID);
                                Task.Run(() => Plugin.Instance.DatabaseStorage.SaveLockerAsync(bDrop.instanceID));
                            }
                            if (Plugin.Instance.deadPackModule.Packs.Exists(x => x.dropInstance == bDrop.instanceID))
                            {
                                Console.WriteLine("BarricadeClear - It's deadpack");
                                Plugin.Instance.deadPackModule.Packs.RemoveAll(x => x.dropInstance == bDrop.instanceID);
                            }
                            if (Plugin.Instance.sleepingModule.sleepers.Exists(x => x.instanceID == bDrop.instanceID))
                            {
                                Console.WriteLine("BarricadeClear - It's sleeper (Dont kill)");
                                continue;
                            }
                            if (Plugin.Instance.recycleModule.ovens.Exists(x => x.instanceID == bDrop.instanceID))
                            {
                                Console.WriteLine("BarricadeClear - It's oven");
                                Plugin.Instance.recycleModule.ovens.RemoveAll(x => x.instanceID == bDrop.instanceID);
                            }
                            if (Plugin.Instance.recycleModule.recycles.Exists(x => x.instanceID == bDrop.instanceID))
                            {
                                Console.WriteLine("BarricadeClear - It's recycle");
                                Plugin.Instance.recycleModule.recycles.RemoveAll(x => x.instanceID == bDrop.instanceID);
                            }
                            BarricadeManager.destroyBarricade(bDrop, bx, by, plant);
                        }
                    }
                }
            }
        }

        private void OnLean(PlayerAnimator animator)
        {
            if (animator.lean != -1) return;
            if (config.buildClasses.Exists(x => x.buildabable.Contains(animator.player.equipment.itemID)))
            {
                OpenBuildUI(animator.player);
                return;
            }
            if (config.upgradeTools.Contains(animator.player.equipment.itemID))
            {
                OpenUpdateUI(animator.player);
                return;
            }
        }

        public void OpenUpdateUI(Player player)
        {
            StructureDrop drop;
            StructureData data;
            Transform transform = RaycastHelper.GetStructureTransform(player, out data, out drop);
            if (drop == null) return;
            BuildComponent component = player.GetComponent<BuildComponent>();
            if (component.isUI) return;
            if (transform == null) return;
            if (data == null) return;
            if (!isAllowBuild(player, drop.GetServersideData().point))
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данная структура не является вашей!");
                return;
            }
            BuildClass buildClass = config.buildClasses.Find(x => x.buildabable.Contains(drop.asset.id));
            if (buildClass == null) return;
            List<BuildItem> items = config.structureItems.FindAll(x => buildClass.buildabable.Contains(x.id));
            BuildItem currentItem = items.Find(x => x.id == drop.asset.id);
            if (currentItem == null) return;
            int currentLevel = GetLevel(currentItem.buildLevel);
            EffectManager.sendUIEffect(config.UpgradeUIID, config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            for (int i = 1; i < 5; i++)
            {
                BuildItem item = items.Find(x => x.buildLevel == GetELevel(i));
                if (i <= currentLevel || item == null)
                    EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "upgrade_" + GetUpgradeButtonName(i) + "_button_rk", false);
                else
                    EffectManager.sendUIEffectVisibility(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "upgrade_" + GetUpgradeButtonName(i) + "_button_rk", true);
                if (item != null)
                    EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_inner_button_" + GetUpgradeButtonName(i) + "_cost", NeedHelper.GetNeedText(item.needs));
                else
                    EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_inner_button_" + GetUpgradeButtonName(i) + "_cost", "Неизвестный предмет");

            }
            component.isUI = true;
            component.transform = transform;
        }

        public void OpenShelfUI(Player player, InteractableStorage newStorage, BarricadeDrop drop)
        {
            ItemAsset asset = drop.asset;
            BuildComponent component = player.GetComponent<BuildComponent>();
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            if (asset == null) return;
            if (!config.shelfs.Contains(asset.id)) return; 
            
            var sc = shelfs.FirstOrDefault(s => s.instanceID == drop.instanceID);
            if (sc == null)
            {
                sc = new ShelfCounter { instanceID = drop.instanceID, pays = new List<ShelfPayLeave>() };
                shelfs.Add(sc);
            }

            var shelf = shelfs.Find(x => x.instanceID == drop.instanceID);
            component.isUI = true;
            component.transform = drop.model;
            EffectManager.sendUIEffect(Plugin.Instance.recycleModule.config.UIID, config.IDKey, conn, true);
            if (player.GetComponent<BuildComponent>().waitForClose != null) Plugin.Instance.StopCoroutine(player.GetComponent<BuildComponent>().waitForClose);
            player.GetComponent<BuildComponent>().storage = newStorage;
            player.GetComponent<BuildComponent>().waitForClose = Plugin.Instance.StartCoroutine(WaitForClose(player));
            UpdateShelfInfo( player, drop);
        }

        public IEnumerator WaitForClose(Player p)
        {
            ITransportConnection pc = Provider.findTransportConnection(p.channel.owner.playerID.steamID);
            var comp = p.GetComponent<BuildComponent>();
            var storage = comp.storage;

            float timeout = 1.0f; // сек
            while (!(p.inventory.isStoring && p.inventory.storage == storage) && timeout > 0f)
            {
                timeout -= Time.deltaTime;
                yield return null; // следующий кадр
            }
            if (!(p.inventory.isStoring && p.inventory.storage == storage))
            {
                // Не открылось — не трогаем эффект и выходим
                comp.waitForClose = null;
                yield break;
            }
            storage = comp.storage;

            // исходный снимок
            string last = SnapshotStorage(storage);

            while (p.inventory.isStoring && p.inventory.storage == storage)
            {
                // раз в четверть секунды достаточно
                yield return new WaitForSeconds(0.25f);

                string now = SnapshotStorage(storage);
                if (!string.Equals(last, now, StringComparison.Ordinal))
                {
                    last = now;

                    // достаём текущий BarricadeDrop по сохранённому transform'у
                    var drop = BarricadeManager.FindBarricadeByRootTransform(comp.transform);
                    if (drop != null)
                        UpdateShelfInfo(p, drop);
                }
            }

            comp.storage = null;
            comp.waitForClose = null;
            comp.isUI = false;
            EffectManager.askEffectClearByID(Plugin.Instance.recycleModule.config.UIID, pc);
            yield break;
        }

        private void UpdateShelfInfo(Player player, BarricadeDrop  drop)
        {
            List<Need> cost = GetCostByShelf(drop);
            string costText = NeedHelper.GetNeedText(cost);
            var conn = Provider.findTransportConnection(player.channel.owner.playerID.steamID);
            EffectManager.sendUIEffectVisibility(config.IDKey, conn, true, "shelf", true);
            ItemAsset asset = drop.asset;
            EffectManager.sendUIEffectText(config.IDKey, conn, true, "shelf_name", asset.itemName);
            EffectManager.sendUIEffectText(config.IDKey, conn, true, "shelf_info", "Для защиты территории на сутки требуется:\n" + costText);
            bool isProtected = isProtectedByResource(drop, out float hours);
            if (isProtected)
            {
                int d = Convert.ToInt32(hours / 24);
                int h = Convert.ToInt32(hours % 24);
                EffectManager.sendUIEffectText(config.IDKey, conn, true, "shelf_text", $"Дом защищён на:\n{d} дней {h} часов");
            }
            else
            {
                EffectManager.sendUIEffectText(config.IDKey, conn, true, "shelf_text", $"Дом гниёт");
            }
        }

        public bool isProtectedByResource(BarricadeDrop drop, out float hours)
        {
            hours = 0f;
            if (drop == null || !(drop.interactable is InteractableStorage storage))
                return false;

            var daily = GetCostByShelf(drop); // текущий расчёт потребностей
            var sc = shelfs.FirstOrDefault(s => s.instanceID == drop.instanceID);

            float minHours = float.MaxValue;

            foreach (var need in daily)
            {
                if (need.count <= 0) continue;

                // расход в час (вы используете daily/24)
                float rate = need.count / 24f;
                if (rate <= 0f) continue;

                // сколько реально лежит в шкафу
                int have = 0;
                foreach (var jar in storage.items.items)
                    if (jar.item.id == need.id)
                        have += need.isAmountable ? jar.item.amount : 1;

                // если по ЛЮБОМУ ресурсу ноль — защиты нет
                if (have <= 0)
                {
                    hours = 0f;
                    return false;
                }

                // дробный прогресс до следующего списания
                float frac = 0f;
                var pay = sc?.pays?.FirstOrDefault(p => p.itemID == need.id);
                if (pay != null) frac = Mathf.Clamp01(pay.amount - Mathf.Floor(pay.amount));

                // время = остаток до ближайшего списания + время на имеющиеся единицы
                float h = (1f - frac) / rate + have / rate;

                if (h < minHours) minHours = h;
            }

            hours = (minHours == float.MaxValue) ? 0f : minHours;
            return hours >= 1f;
        }



        /*public bool isProtectedByResource(BarricadeDrop drop, out float hours)
        {
            hours = 0f;

            // шкаф не валиден или это не контейнер
            if (drop == null || !(drop.interactable is InteractableStorage storage))
                return false;

            // 1) суточная сумма ресурсов для этого шкафа
            // если у тебя метод называется GetCost(...) — просто замени строку ниже
            List<Need> daily = GetCostByShelf(drop);

            // если ничего не требуется — бесконечная защита
            if (daily == null || daily.Count == 0 || daily.All(n => n.count <= 0))
            {
                hours = float.MaxValue; // условная «бесконечность»
                return true;
            }

            // 2) считаем доступные РЕСУРСЫ в самом шкафу
            //    (простая версия: суммируем amount по id; при желании можешь заменить на "штучно")
            var haveById = new Dictionary<ushort, int>();
            foreach (var jar in storage.items.items)
            {
                ushort id = jar.item.id;
                if (!haveById.ContainsKey(id)) haveById[id] = 0;
                haveById[id] += jar.item.amount;          // простая модель: «сколько всего единиц ресурса»
                                                          // если надо считать по штучно — используй: haveById[id] += 1;
            }

            // 3) переводим «за сутки» -> «за час» и ищем минимальное кол-во часов
            float minHours = float.MaxValue;
            foreach (var need in daily)
            {
                if (need.count <= 0) continue;

                float perHour = need.count / 24f;         // требование в час
                if (perHour <= 0f) continue;

                int have = haveById.TryGetValue(need.id, out var v) ? v : 0;
                if (have <= 0)
                {
                    hours = 0f;
                    return false;                         // нет ресурса даже на 1 час
                }

                float canHours = have / perHour;          // на сколько часов хватает именно этого ресурса

                if (canHours < 1f)
                {
                    hours = 0f;
                    return false;                         // меньше часа — не защищено
                }

                if (canHours < minHours)
                    minHours = canHours;
            }

            // если дошли сюда — хватает хотя бы на час; берём минимум по всем ресурсам
            hours = (minHours == float.MaxValue) ? float.MaxValue : minHours;
            return true;
        }*/

        public string GetUpgradeButtonName(int currentLevel)
        {
            if (currentLevel == 1) return "wood";
            if (currentLevel == 2) return "stone";
            if (currentLevel == 3) return "metal";
            if (currentLevel == 4) return "top";
            return "";
        }

        public int GetUpgradeButtonInt(string currentLevel)
        {
            if (currentLevel == "wood") return 1;
            if (currentLevel == "stone") return 2;
            if (currentLevel == "metal") return 3;
            if (currentLevel == "top") return 4;
            return 0;
        }

        public void OpenBuildUI(Player player)
        {
            if (!config.buildClasses.Exists(x => x.buildabable.Contains(player.equipment.itemID))) return;
            BuildComponent component = player.GetComponent<BuildComponent>();
            if (component.isUI) return;
            component.isUI = true;
            EffectManager.sendUIEffect(config.BuildUIID, config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true);
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            foreach (BuildClass buildClass in config.buildClasses)
            {
                BuildItem buildItem = config.structureItems.Find(x => buildClass.buildabable.Contains(x.id) && x.buildLevel == EBuildLevel.basic);
                EffectManager.sendUIEffectText(config.IDKey, Provider.findTransportConnection(player.channel.owner.playerID.steamID), true, "cirlce_inner_button_" + buildClass.UIButton + "_cost", buildItem == null ? "Недоступно" : NeedHelper.GetNeedText(buildItem.needs));
            }
            component.isUI = true;

        }

        private string SnapshotStorage(InteractableStorage storage)
        {
            if (storage == null || storage.items == null || storage.items.items == null)
                return string.Empty;

            // простая сигнатура: id#amount#quality;... — порядок не меняем
            var sb = new StringBuilder();
            foreach (var jar in storage.items.items)
            {
                var it = jar.item;
                sb.Append(it.id).Append('#')
                  .Append(it.amount).Append('#')
                  .Append(it.quality).Append(';');
            }
            return sb.ToString();
        }

        public void SelectBuildItem(Player player, string UIName)
        {
            Console.WriteLine("Select Build - Start");
            BuildClass buildClass = config.buildClasses.Find(x1 => x1.UIButton.Contains(UIName));
            if (buildClass == null)
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данный тип сейчас недоступен");
                return;
            }
            Console.WriteLine("Select Build - Find class");
            BuildItem item = config.structureItems.Find(x1 => buildClass.buildabable.Contains(x1.id) && x1.buildLevel == EBuildLevel.basic);
            if (item == null)
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данный тип сейчас недоступен");
                return;
            }
            Console.WriteLine("Select Build - Find item");
            byte amount = 1;
            byte quality = 100;
            ItemJar itemJar = player.inventory.getItem(player.equipment.equippedPage, player.inventory.getIndex(player.equipment.equippedPage, player.equipment.equipped_x, player.equipment.equipped_y));
            Console.WriteLine("Select Build - GetOld");
            amount = itemJar.item.amount;
            quality = itemJar.item.quality;
            byte page = player.equipment.equippedPage;
            byte x = player.equipment.equipped_x;
            byte y = player.equipment.equipped_y;
            byte rot = itemJar.rot;
            var inv = player.inventory;
            byte index = inv.getIndex(page, x, y);
            if (index == byte.MaxValue) return;
            ItemAsset asset = (ItemAsset)Assets.find(EAssetType.ITEM, item.id);
            if (asset == null)
            {
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Данный тип сейчас недоступен");
                return;
            }
            player.equipment.dequip();
            inv.items[page].removeItem(index);
            player.inventory.ReceiveItemRemove(page, x, y);
            player.inventory.tryAddItem(new SDG.Unturned.Item(item.id, amount, quality), x, y, page, rot);
            player.equipment.ServerEquip(page, x, y);
            player.equipment.ReceiveEquipRequest(page, x, y);
        }

        public void CloseUI(Player player)
        {
            EffectManager.askEffectClearByID(config.BuildUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID));
            EffectManager.askEffectClearByID(config.UpgradeUIID, Provider.findTransportConnection(player.channel.owner.playerID.steamID));
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            player.GetComponent<BuildComponent>().isUI = false;
            player.GetComponent<BuildComponent>().transform = null;
        }

        private void OnBarricadeBuild(Barricade barricade, ItemBarricadeAsset asset, Transform hit, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            UnityEngine.Vector3 pos = point;
            Console.WriteLine("POS: " + pos.ToString());
            var player = PlayerTool.getPlayer(new CSteamID(owner));
            if (!player) return;
            if (!isAllowBuild(player, pos))
            {
                shouldAllow = false;
                if (Plugin.Instance.hudModule != null) Plugin.Instance.hudModule.SendMessage(player, "Нельзя поставить структуру на вражеской территории");
                return;
            }
            // Доп. проверка только для шкафов: запрет на пересечение зон
            if (config.shelfs.Contains(asset.id))
            {
                var enemyShelf = UnautorizedShelfNearest(player, pos, config.sheldRadius * 2f);
                if (enemyShelf != null && !isAllowBuild(player, pos))
                {
                    shouldAllow = false;
                    Plugin.Instance.hudModule?.SendMessage(player, "Территория нового шкафа пересекается с чужой");
                    return;
                }
                var origin = point + UnityEngine.Vector3.up * 0.25f;
                if (!Physics.Raycast(origin,
                                        UnityEngine.Vector3.down,
                                        out _,
                                        2.0f,
                                        RayMasks.STRUCTURE))
                {
                    shouldAllow = false;
                    Plugin.Instance.hudModule?.SendMessage(player, "Шкаф можно поставить только на фундамент или структуру");
                    return;
                }
            }
        }

        private void OnStructureBuild(Structure structure, ItemStructureAsset asset, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            UnityEngine.Vector3 pos = point;
            var player = PlayerTool.getPlayer(new CSteamID(owner));
            if (!player) return;

            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(asset.id));
            if (classBuild == null) return;

            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == asset.id);
            if (currentItem == null) return;

            shouldAllow = false; // не даём игре сама удалить предмет

            // Проверка территории
            if (!isAllowBuild(player, pos))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Нельзя поставить структуру на вражеской территории");
                ReturnItemToHand();
                return;
            }

            // Проверка уровня
            if (currentItem.buildLevel != EBuildLevel.basic)
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Неизвестная структура. [E] - Выбрать структуру");
                ReturnItemToHand();
                return;
            }

            // Проверка ресурсов
            List<Need> needsForRepair = currentItem.needs;
            if (!NeedHelper.isNeedsExists(player, needsForRepair) || !NeedHelper.RemoveNeeds(player, needsForRepair))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Недостаточно ресурсов");
                ReturnItemToHand();
                return;
            }

            // Попытка поставить структуру
            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.Euler(-90f, angle_y, 0f);
            if (!StructureManager.dropReplicatedStructure(structure, point, rotation, owner, group))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Не удалось выставить структуру");
                ReturnItemToHand();
                return;
            }

            ReturnItemToHand();

            // Универсальный возврат предмета в руку
            void ReturnItemToHand()
            {
                byte page = player.equipment.equippedPage;
                byte x = player.equipment.equipped_x;
                byte y = player.equipment.equipped_y;

                byte index = player.inventory.getIndex(page, x, y);
                ItemJar jar = index >= 0 ? player.inventory.getItem(page, index) : null;

                if (jar == null)
                {
                    // fallback: поиск предмета в инвентаре по ID
                    for (byte p = 0; p < PlayerInventory.PAGES; p++)
                    {
                        foreach (ItemJar searchJar in player.inventory.items[p].items)
                        {
                            if (searchJar.item.GetAsset().id == asset.id)
                            {
                                jar = searchJar;
                                page = p;
                                x = searchJar.x;
                                y = searchJar.y;
                                break;
                            }
                        }
                        if (jar != null) break;
                    }
                }

                if (jar == null) return; // предмета в инвентаре нет — ничего не делаем

                player.equipment.dequip();
                player.equipment.ServerEquip(page, x, y);
                player.equipment.ReceiveEquipRequest(page, x, y);
                player.equipment.equip(page, x, y);
            }
        }

        /*private void OnStructureBuild(Structure structure, ItemStructureAsset asset, ref UnityEngine.Vector3 point, ref float angle_x, ref float angle_y, ref float angle_z, ref ulong owner, ref ulong group, ref bool shouldAllow)
        {
            UnityEngine.Vector3 pos = point;
            var player = PlayerTool.getPlayer(new CSteamID(owner));
            if (!player) return;
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(asset.id));
            if (classBuild == null) return;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == asset.id);
            if (currentItem == null) return;
            shouldAllow = false;
            if (!isAllowBuild(player, pos))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Нельзя поставить структуру на вражеской территории");
                GetItemBack();
                return;
            }
            if (currentItem.buildLevel != EBuildLevel.basic)
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Неизвестная структура. [E] - Выбрать структуру");
                GetItemBack();
                return;
            }
            List<Need> needsForRepair = currentItem.needs;
            if (!NeedHelper.isNeedsExists(player, needsForRepair) || !NeedHelper.RemoveNeeds(player, needsForRepair))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Недостаточно ресурсов");
                GetItemBack();
                return;
            }
            UnityEngine.Quaternion rotation = UnityEngine.Quaternion.Euler(-90f, angle_y, 0f);
            if (!StructureManager.dropReplicatedStructure(structure, point, rotation, owner, group))
            {
                Plugin.Instance.hudModule?.SendMessage(player, "Не удалось выставить структуру");
                GetItemBack();
                return;
            }
            GetItemBack();

            void GetItemBack()
            {
                for (byte page = 0; page < PlayerInventory.PAGES; page++)
                {
                    var pageItems = player.inventory.items[page];
                    for (byte i = 0; i < pageItems.getItemCount(); i++)
                    {
                        ItemJar jar = pageItems.getItem(i);
                        if (jar != null && jar.item.GetAsset().id == asset.id)
                        {
                            player.equipment.dequip();
                            player.equipment.ServerEquip(page, jar.x, jar.y);
                            player.equipment.ReceiveEquipRequest(page, jar.x, jar.y);
                            player.equipment.equip(page, jar.x, jar.y);
                            //return;
                        }
                    }
                }
            }
        }*/



        private void OnUseRepair(CSteamID instigatorSteamID, Transform structureTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            var player = PlayerTool.getPlayer(instigatorSteamID);
            if (!player) return;
            if (!config.repairTools.Contains(player.equipment.itemID)) return;
            shouldAllow = false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            BuildItem item = config.structureItems.Find(x => x.id == drop.asset.id);
            if (item == null) return;
            List<Need> needsForRepair = item.costPerFix;
            if (!NeedHelper.isNeedsExists(player, needsForRepair)) return;
            if (!NeedHelper.RemoveNeeds(player, needsForRepair)) return;
            drop.GetServersideData().structure.askRepair(Convert.ToUInt16(item.repairPerUse));
        }

       public bool TryUpgrade(Player player, Transform structureTransform, EBuildLevel elevel)
        {
            if (!config.upgradeTools.Contains(player.equipment.itemID)) return false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            if (drop == null) return false;
            if (!isAllowBuild(player, drop.GetServersideData().point)) return false;
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(drop.asset.id));
            if (classBuild == null) return false;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == drop.asset.id);
            if (currentItem == null) return false;
            BuildItem targetItem = config.structureItems.Find(x1 => x1.buildLevel == elevel && classBuild.buildabable.Contains(x1.id));
            if (targetItem == null) return false;
            int currentLevel = GetLevel(currentItem.buildLevel);
            int targetLevel = GetLevel(elevel);
            if (currentLevel >= targetLevel) return false;

            List<Need> needsForRepair = targetItem.needs;
            if (!NeedHelper.isNeedsExists(player, needsForRepair)) return false;
            if (!NeedHelper.RemoveNeeds(player, needsForRepair)) return false;

            byte x, y;
            StructureRegion region;
            if (!StructureManager.tryGetRegion(structureTransform, out x, out y, out region)) return false;

            StructureData data = drop.GetServersideData();
            UnityEngine.Vector3 point = data.point;
            UnityEngine.Quaternion rotation = data.rotation;

            if (!StructureManager.dropReplicatedStructure(new Structure(Assets.find(EAssetType.ITEM, targetItem.id) as ItemStructureAsset, (Assets.find(EAssetType.ITEM, targetItem.id) as ItemStructureAsset).health), point, rotation, player.channel.owner.playerID.steamID.m_SteamID, player.quests.groupID.m_SteamID)) return false;

            StructureManager.destroyStructure(drop, x, y, new UnityEngine.Vector3(0, 0, 0));

            return true;
        }

        public bool TryDestroy(Player player, Transform structureTransform)
        {
            if (!config.upgradeTools.Contains(player.equipment.itemID)) return false;
            StructureDrop drop = StructureManager.FindStructureByRootTransform(structureTransform);
            if (drop == null) return false;
            if (!isAllowBuild(player, drop.GetServersideData().point)) return false;
            BuildClass classBuild = config.buildClasses.Find(x1 => x1.buildabable.Contains(drop.asset.id));
            if (classBuild == null) return false;
            BuildItem currentItem = config.structureItems.Find(x1 => x1.id == drop.asset.id);
            if (currentItem == null) return false;
            List<Need> needs = currentItem.needs;
            NeedHelper.GiveNeeds(drop.GetServersideData().point, needs, currentItem.destroyMultipe);

            byte x, y;
            StructureRegion region;
            if (!StructureManager.tryGetRegion(structureTransform, out x, out y, out region)) return false;

            BarricadeClear(drop, structureTransform);

            StructureManager.destroyStructure(drop, x, y, new UnityEngine.Vector3(0, 0, 0));

            return true;
        }

        /*public bool isAutorizedShelfNear(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                if (Plugin.Instance.lockerModule == null)
                {
                    BarricadeData data = drop.GetServersideData();
                    if (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID) return true;
                }
                else
                    if (Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))) return true;
            }
            return false;
        }

        public bool isUnautorizedShelfNear(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                if (Plugin.Instance.lockerModule == null)
                {
                    BarricadeData data = drop.GetServersideData();
                    if (data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID) return true;
                }
                else
                    if (Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID))) return true;
            }
            return false;
        }

        public BarricadeDrop AutorizedShelfNearest(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(player.transform.position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID))
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            Console.WriteLine("Unautorized: " + (nearestDrop == null ? "Nothing" : nearestDistance.ToString()));
            return nearestDrop;
        }

        public BarricadeDrop UnautorizedShelfNearest(Player player, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            BarricadeManager.getBarricadesInRadius(player.transform.position, radius, search, transforms);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform transform in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(transform);
                if (drop == null) continue;
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(player.transform.position, drop.GetServersideData().point);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID)
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.itemID == drop.asset.id && x.pos == drop.GetServersideData().point && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                {
                    nearestDistance = distance;
                    nearestDrop = drop;
                }
            }
            Console.WriteLine("Unautorized: " + (nearestDrop == null ? "Nothing" : nearestDistance.ToString()));
            return nearestDrop;
        }*/

        public BarricadeDrop AutorizedShelfNearest(Player player, UnityEngine.Vector3 position, float radius)
        {
            List<BarricadeDrop> drops = GetBarricadesInRadius(position, radius);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            Console.WriteLine("Autorized - Count: " + drops.Count());
            foreach (BarricadeDrop drop in drops)
            {
                Console.WriteLine("Autorized - Drop Get");
                if (drop == null) continue;
                Console.WriteLine("Autorized - ItemID: " + drop.asset.id);
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                    BarricadeData data = drop.GetServersideData();
                float distance = UnityEngine.Vector3.Distance(position, data.point);
                Console.WriteLine("Autorized - Distance: " + distance);
                if (Plugin.Instance.lockerModule == null)
                {
                    if (nearestDistance > distance && (data.owner == player.channel.owner.playerID.steamID.m_SteamID || data.group == player.quests.groupID.m_SteamID))
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                {
                    Console.WriteLine("Autorized - Locker mode active: " + data.point.ToString());
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.drop == drop && x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                    {
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
            }
            if (nearestDrop != null) Console.WriteLine("Autorized find: " + nearestDrop.instanceID + " | Distance: " + nearestDistance);
            else Console.WriteLine("Autorized not found");
            return nearestDrop;
        }

        public BarricadeDrop UnautorizedShelfNearest(Player player, UnityEngine.Vector3 position, float radius)
        {
            List<BarricadeDrop> drops = GetBarricadesInRadius(position, radius);
            BarricadeDrop nearestDrop = null;
            float nearestDistance = float.MaxValue;
            Console.WriteLine("Unautorized - Count: " + drops.Count());
            foreach (BarricadeDrop drop in drops)
            {
                Console.WriteLine("Unautorized - Drop Get");
                if (drop == null) continue;
                Console.WriteLine("Unautorized - ItemID: " + drop.asset.id);
                if (!config.shelfs.Contains(drop.asset.id)) continue;
                BarricadeData data = drop.GetServersideData();
                Console.WriteLine("Data POS: " + data.point.ToString());
                Console.WriteLine("Drop HIT: " + drop.model.position.ToString());
                float distance = UnityEngine.Vector3.Distance(position, data.point);
                Console.WriteLine("Unautorized - Distance: " + distance);
                if (Plugin.Instance.lockerModule == null)
                {
                    Console.WriteLine("Unautorized - Locker mode offline");
                    if (nearestDistance > distance && data.owner != player.channel.owner.playerID.steamID.m_SteamID && data.group != player.quests.groupID.m_SteamID)
                    {
                        Console.WriteLine("Unautorized - Find");
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
                else
                {
                    Console.WriteLine("Unautorized - Locker mode active: " + data.point.ToString());
                    if (nearestDistance > distance && Plugin.Instance.lockerModule.storages.Exists(x => x.drop == drop && !x.players.Contains(player.channel.owner.playerID.steamID.m_SteamID)))
                    {
                        Console.WriteLine("Unautorized - Find");
                        nearestDistance = distance;
                        nearestDrop = drop;
                    }
                }
            }
            if (nearestDrop != null) Console.WriteLine("Unautorized find: " + nearestDrop.instanceID + " | Distance: " + nearestDistance);
            else Console.WriteLine("Unautorized not found");
            return nearestDrop;
        }
        public bool isAllowBuild(Player player, UnityEngine.Vector3 position)
        {
            // ближайший чужой шкаф к ТОЧКЕ постройки
            Console.WriteLine("isAllow POS: " + position.ToString());
            BarricadeDrop enemyDrop = UnautorizedShelfNearest(player, position, config.sheldRadius);
            if (enemyDrop == null) return true;

            // ближайший свой шкаф к ТОЧКЕ постройки
            BarricadeDrop allowDrop = AutorizedShelfNearest(player, position, config.sheldRadius);
            if (allowDrop == null) return false;

            // сравниваем расстояния от точки постройки, а не от игрока
            float enemyDist2 = (enemyDrop.GetServersideData().point - position).sqrMagnitude;
            float allowDist2 = (allowDrop.GetServersideData().point - position).sqrMagnitude;

            // строить можно только если свой шкаф ближе к точке, чем чужой
            if (allowDist2 < enemyDist2) Console.WriteLine("Build allowed");
            else Console.WriteLine("Build disallowed");
            return allowDist2 < enemyDist2;
        }

        public int GetLevel(EBuildLevel elevel)
        {
            if (elevel == EBuildLevel.mvk) return 4;
            if (elevel == EBuildLevel.metal) return 3;
            if (elevel == EBuildLevel.stone) return 2;
            if (elevel == EBuildLevel.wood) return 1;
            return 0;
        }

        public EBuildLevel GetELevel(int level)
        {
            if (level == 4) return EBuildLevel.mvk;
            if (level == 3) return EBuildLevel.metal;
            if (level == 2) return EBuildLevel.stone;
            if (level == 1) return EBuildLevel.wood;
            return 0;
        }

        private void OnSalvage(StructureDrop structure, SteamPlayer instigatorClient, ref bool shouldAllow)
        {
            UnturnedPlayer UP = UnturnedPlayer.FromSteamPlayer(instigatorClient);
            if (!UP.GetComponent<PlayerComponent>().isAdminMode) shouldAllow = false;
        }

        public List<BarricadeDrop> GetBarricadesInRadius(UnityEngine.Vector3 point, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(point, radius + 0.5f, search);
            BarricadeManager.getBarricadesInRadius(point, radius, search, transforms);
            List<BarricadeDrop> drops = new List<BarricadeDrop>();

            foreach (Transform t in transforms)
            {
                BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(t);
                if (drop == null) continue;
                //if (!config.barricadeItems.Exists(x => x.id == drop.asset.id)) continue;
                drops.Add(drop);
            }

            return drops;
        }

        public List<StructureDrop> GetStructuresInRadius(UnityEngine.Vector3 point, float radius)
        {
            List<Transform> transforms = new List<Transform>();
            List<RegionCoordinate> search = new List<RegionCoordinate>();
            Regions.getRegionsInRadius(point, radius + 0.5f, search);
            StructureManager.getStructuresInRadius(point, radius, search, transforms);
            List<StructureDrop> drops = new List<StructureDrop>();

            foreach (Transform t in transforms)
            {
                StructureDrop drop = StructureManager.FindStructureByRootTransform(t);
                if (drop == null) continue;
                if (!config.structureItems.Exists(x => x.id == drop.asset.id)) continue;
                drops.Add(drop);
            }

            return drops;
        }

        public List<BarricadeDrop> GetShelfs()
        {
            List<BarricadeDrop> drops = new List<BarricadeDrop>();
            foreach (BarricadeRegion region in BarricadeManager.regions)
            {
                List<BarricadeDrop> regionDrops = region.drops.FindAll(x => config.shelfs.Contains(x.asset.id));
                drops.AddRange(regionDrops);
            }
            return drops;
        }

        public List<Need> GetCostByShelf(BarricadeDrop dropt)
        {
            List<Need> needs = new List<Need>();
            List<BarricadeDrop> barricadeDrops = GetBarricadesInRadius(dropt.GetServersideData().point, config.sheldRadius);
            List<StructureDrop> structureDrops = GetStructuresInRadius(dropt.GetServersideData().point, config.sheldRadius);
            foreach (BarricadeDrop barricadeDrop in barricadeDrops)
            {
                BuildItem item = config.barricadeItems.Find(x => x.id == barricadeDrop.asset.id);
                if (item == null) continue;
                foreach (var need in item.costPer10minutes)
                {
                    var already = needs.Find(x => x.id == need.id);
                    if (already == null)
                        needs.Add(new Need { id = need.id, count = need.count, isAmountable = need.isAmountable}); // ← копия
                    else
                        already.count += need.count;
                }
            }
            foreach (StructureDrop structureDrop in structureDrops)
            {
                BuildItem item = config.structureItems.Find(x => x.id == structureDrop.asset.id);
                if (item == null) continue;
                foreach (var need in item.costPer10minutes)
                {
                    var already = needs.Find(x => x.id == need.id);
                    if (already == null)
                        needs.Add(new Need { id = need.id, count = need.count, isAmountable = need.isAmountable }); // ← копия
                    else
                        already.count += need.count;
                }
            }
            Console.WriteLine("Get Cost [dropt " + dropt.instanceID + "] - Barricades: " + barricadeDrops.Count());
            Console.WriteLine("Get Cost [dropt " + dropt.instanceID + "] - Structures: " + structureDrops.Count());
            Console.WriteLine("Get Cost [dropt " + dropt.instanceID + "] - Needs: ");
            foreach (Need need in needs)
                Console.WriteLine("Get Cost [dropt " + dropt.instanceID + "]    - Item: " + need.id + "  Count: " + need.count);
            return needs;
        }

        public bool isShelfWork(BarricadeDrop drop)
        {
            if (!(drop.interactable is InteractableStorage)) return false;
            InteractableStorage storage = drop.interactable as InteractableStorage;
            List<Need> needs = GetCostByShelf(drop);
            foreach (Need need in needs)
                need.count = (int)Math.Ceiling(need.count / 24f);
            needs.RemoveAll(n => n.count <= 0);
            return needs.Count == 0 || NeedHelper.isNeedsExists(storage, needs);
        }


        public IEnumerator DamageStructuresRutineNew()
        {
            while (true)
            {
                yield return new WaitForSeconds(1800f);
                try
                {
                    Console.WriteLine("Upkeeper - Start");
                    TickUpkeepAndDecay();
                }
                catch (Exception e)
                {
                    Rocket.Core.Logging.Logger.Log($"[Upkeep] Tick error: {e}");
                } // 1 час
                yield return new WaitForSeconds(1800f);
            }
        }

        internal void TickUpkeepAndDecay()
        {
            // 1) Выбираем шкафы, которые МОГУТ заплатить
            var shelvesReady = GetShelfs().Where(isShelfWork).ToList();
            Console.WriteLine("Upkeeper - Shelfs ready: " + shelvesReady.Count());

            // 2) Пытаемся снять плату ТОЛЬКО с них; оставляем только те, с кого списание реально прошло
            var shelvesPaid = new List<BarricadeDrop>();
            foreach (var shelf in shelvesReady)
            {
                if (shelf.interactable is InteractableStorage storage)
                {
                    var needs = GetCostByShelf(shelf);
                    var shelfCounter = shelfs.FirstOrDefault(s => s.instanceID == shelf.instanceID);
                    if (shelfCounter == null)
                    {
                        shelfCounter = new ShelfCounter { instanceID = shelf.instanceID, pays = new List<ShelfPayLeave>() };
                        shelfs.Add(shelfCounter);
                    }

                    foreach (var need in needs)
                    {
                        // D — суточная потребность по этому ресурсу
                        float rate = need.count / 24f; // сколько должно списываться В СРЕДНЕМ за час

                        var pay = shelfCounter.pays.FirstOrDefault(p => p.itemID == need.id);
                        if (pay == null)
                        {
                            pay = new ShelfPayLeave { itemID = need.id, amount = 0f }; // amount — дробный остаток
                            shelfCounter.pays.Add(pay);
                        }

                        // Копим по чуть-чуть
                        pay.amount += rate;

                        // Берём целую часть к списанию в этот тик
                        int take = (int)Math.Floor(pay.amount);
                        pay.amount -= take;

                        // Сейчас RemoveNeeds снимет ровно 'take'
                        need.count = take;
                    }

                    // теперь список `needs` содержит только целые требования за этот час
                    if (NeedHelper.RemoveNeeds(storage, needs))
                    {
                        shelvesPaid.Add(shelf);
                        Console.WriteLine($"Upkeeper - Shelf paid InstanceID: {shelf.instanceID}");
                    }
                    else
                    {
                        Console.WriteLine($"Upkeeper - Shelf not paid InstanceID: {shelf.instanceID}");
                    }

                    foreach (var sp in Provider.clients)
                    {
                        if (!sp.player.inventory.isStoring) continue;
                        if (sp.player.inventory.storage != storage) continue;
                        UpdateShelfInfo(sp.player, shelf);
                    }
                }
            }

            // 3) Строим множества «защищённых» объектов по ТЕМ шкафам, которые реально заплатили
            var protectedStructures = new HashSet<uint>();
            var protectedBarricades = new HashSet<uint>();
            foreach (var shelf in shelvesPaid)
            {
                var pos = shelf.GetServersideData().point;
                float r = config.sheldRadius;

                foreach (var sd in GetStructuresInRadius(pos, r))
                    protectedStructures.Add(sd.instanceID);

                foreach (var bd in GetBarricadesInRadius(pos, r))
                    protectedBarricades.Add(bd.instanceID);
            }
            Console.WriteLine("Upkeeper - Structures protected: " + protectedStructures.Count());
            Console.WriteLine("Upkeeper - Barricades protected: " + protectedBarricades.Count());

            // 4) Дамажим только тех, кто не защищён
            var toDamageStructures = new List<StructureDrop>();
            foreach (var region in StructureManager.regions)
            {
                toDamageStructures.AddRange(
                    region.drops.FindAll(x =>
                        config.structureItems.Exists(y => y.id == x.asset.id) &&
                        !protectedStructures.Contains(x.instanceID) &&
                        !newStructures.Exists(n => n == x))
                );
            }

            var toDamageBarricades = new List<BarricadeDrop>();
            foreach (var region in BarricadeManager.regions)
            {
                toDamageBarricades.AddRange(
                    region.drops.FindAll(x =>
                        config.barricadeItems.Exists(y => y.id == x.asset.id) &&
                        !protectedBarricades.Contains(x.instanceID) &&
                        !newBarricades.Exists(n => n == x))
                );
            }

            // 5) Применяем урон (как у тебя)
            foreach (var b in toDamageBarricades)
            {
                var item = config.barricadeItems.Find(z => z.id == b.asset.id);
                Console.WriteLine("Upkeeper - Damage barricade: " + b.instanceID + "  (" + b.GetServersideData().barricade.health + " - " + item.damagePerTenMinute + ")");
                b.GetServersideData().barricade.askDamage(Convert.ToUInt16(item.damagePerTenMinute));
                if (b.GetServersideData().barricade.health <= 0)
                {
                    Transform t = b.model.transform;
                    Console.WriteLine("Upkeeper - Destroy barricade: " + b.instanceID);
                    BarricadeManager.tryGetRegion(t, out byte x, out byte y, out ushort plant, out BarricadeRegion region);
                    BarricadeManager.destroyBarricade(b, x, y, plant);
                }
            }

            foreach (var s in toDamageStructures)
            {
                var item = config.structureItems.Find(z => z.id == s.asset.id);
                Console.WriteLine("Upkeeper - Damage structure: " + s.instanceID + "  (" + s.GetServersideData().structure.health + " - " + item.damagePerTenMinute + ")");
                s.GetServersideData().structure.askDamage(Convert.ToUInt16(item.damagePerTenMinute));
                if (s.GetServersideData().structure.health <= 0)
                {
                    Transform t = s.model.transform;
                    Console.WriteLine("Upkeeper - Destroy barricade: " + s.instanceID);
                    BarricadeClear(s, s.model.transform);
                    StructureManager.tryGetRegion(t, out byte x, out byte y, out StructureRegion region);
                    StructureManager.destroyStructure(s, x, y, new UnityEngine.Vector3());
                }
            }

            // 6) Очистка списков новых построек
            newBarricades.Clear();
            newStructures.Clear();
        }
    }
}
