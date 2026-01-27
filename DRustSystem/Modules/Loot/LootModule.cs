using DRustSystem.Helpers;
using DRustSystem.Modules.Craft;
using DRustSystem.Modules.Kits;
using Rocket.API;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem.Modules.Loot
{
    public class LootModule
    {
        public LootConfig config = null;
        public List<BoxRespawn>  _boxCooldowns = new List<BoxRespawn>();
        private readonly System.Random _rng = new System.Random();
        private Coroutine _cooldownWatcher;

        public class BoxRespawn
        {
            public DateTime _time = DateTime.MinValue; // Время спавна
            public float pos_x, pos_y, pos_z;
            public Quaternion rotation;
            public ushort boxID;
            public uint lastInstance;
            public InteractableStorage storage;
            public Coroutine destroyer;
        }

        public LootModule()
        {
            config = XMLBaseStorage.LoadLoot();
            ResourceManager.onDamageResourceRequested += OnDamageResource;
            //BarricadeManager.onOpenStorageRequested += OnOpenStorage;
            BarricadeManager.onDamageBarricadeRequested += OnDamageLootBox;
            _cooldownWatcher = Plugin.Instance.StartCoroutine(LootboxCooldownWatcher());


            Rocket.Core.Logging.Logger.Log("Loot Subsystem loaded", ConsoleColor.Blue);
        }

        public void OnDestroy()
        {
            ResourceManager.onDamageResourceRequested -= OnDamageResource;
            //BarricadeManager.onOpenStorageRequested -= OnOpenStorage;
            BarricadeManager.onDamageBarricadeRequested -= OnDamageLootBox;
            if (_cooldownWatcher != null) Plugin.Instance.StopCoroutine(_cooldownWatcher);

            Rocket.Core.Logging.Logger.Log("Loot Subsystem unloaded", ConsoleColor.Blue);
        }

        private void OnDamageLootBox(CSteamID instigatorSteamID, Transform barricadeTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            BarricadeDrop drop = BarricadeManager.FindBarricadeByRootTransform(barricadeTransform);
            if (drop == null) return;

            if (config.lootboxes.Exists(x => x.barricadeID == drop.asset.id))
            {
                shouldAllow = false;
                return;
            }
        }

        // ------------------------------
        //           RESOURCES
        // ------------------------------

        private void OnDamageResource(CSteamID instigatorSteamID, Transform objectTransform, ref ushort pendingTotalDamage, ref bool shouldAllow, EDamageOrigin damageOrigin)
        {
            try
            {
                pendingTotalDamage = 0;
                HandleResourceHit(instigatorSteamID, objectTransform, ref shouldAllow, out ushort pendingTotalDamage2, true /*isTree*/);
                pendingTotalDamage = pendingTotalDamage2;
            }
            catch (Exception e)
            {
                Console.WriteLine($"[Loot] OnDamageTree error: {e}");
            }
        }

        private void HandleResourceHit(CSteamID instigatorSteamID, Transform objectTransform, ref bool shouldAllow, out ushort pendingTotalDamage, bool v)
        {
            pendingTotalDamage = 0;
            var player = PlayerTool.getPlayer(instigatorSteamID);
            if (!player) return;

            // Берём ID ресурс-объекта
            ResourceSpawnpoint spawn;
            if (!ResourceManager.tryGetRegion(objectTransform, out byte x, out byte y, out ushort index)) return;
            spawn = ResourceManager.getResourceSpawnpoint(x, y, index);

            var asset = spawn?.asset;
            if (asset == null) return;

            ushort resourceId = asset.id;

            // Матчимся к конфигу
            var cfg = config?.resources?.FirstOrDefault(r => r.resourceID == resourceId);
            if (cfg == null) return;

            // ID оружия, которым нанесён удар
            ushort weaponId = player.equipment?.asset?.id ?? 0;

            // Специфика для ресурса: ищем профиль урона для оружия
            var dmgProfile = cfg.damages?.FirstOrDefault(d => d.weapon != null && d.weapon.Contains(weaponId));
            if (dmgProfile == null) return;

            // Множитель по пермишенам/оружию
            float mult = GetMultiple(player, weaponId);

            // Если удар добивающий — выдаём финальный лут
            // Для деревьев/ресурсов по-разному тип урона (uint/ushort), приводим к int:
            pendingTotalDamage = Convert.ToUInt16(dmgProfile.damage);
            int incoming = Convert.ToInt32(pendingTotalDamage);
            int hpLeft = Convert.ToInt32(spawn.health);

            if (incoming >= hpLeft)
            {
                var fin = RollRandomNeeds(dmgProfile.resourcePerDestroy, mult);
                NeedHelper.GiveNeeds(player, fin, 1);
            }
            else
            {
                if (dmgProfile.isResourcePerDamage)
                {
                    var rolled = RollRandomNeeds(dmgProfile.resourcePerDamage, mult);
                    NeedHelper.GiveNeeds(player, rolled, 1);
                }
            }

            // Игра сама обработает урон (оставляем shouldAllow = true)
            shouldAllow = true;
        }

        private float GetMultiple(Player player, ushort weaponId)
        {
            if (config?.resourcesMultiple == null || config.resourcesMultiple.Count == 0)
                return 1f;

            float best = 1f;
            var up = UnturnedPlayer.FromPlayer(player);

            foreach (var m in config.resourcesMultiple)
            {
                if (m.weapon != weaponId) continue;
                if (!string.IsNullOrEmpty(m.permission))
                {
                    if (!up.HasPermission(m.permission)) continue;
                }
                if (m.multiple > best) best = m.multiple;
            }
            return Mathf.Max(0.01f, best);
        }

        private List<Need> RollRandomNeeds(List<RandomNeed> list, float multiple)
        {
            var result = new List<Need>();
            if (list == null || list.Count == 0) return result;

            System.Random _rng = new System.Random();

            foreach (var rn in list)
            {
                if (rn == null) continue;

                // шанс
                int chance = Mathf.Clamp(rn.chance, 0, 100);
                if (chance <= 0) continue;
                if (_rng.Next(0, 100) >= chance) continue;

                // количество
                int baseAmount = rn.isRandomAmount
                    ? _rng.Next(Mathf.Min(rn.minAmount, rn.maxAmount), Mathf.Max(rn.minAmount, rn.maxAmount) + 1)
                    : rn.count;

                // множитель
                int finalAmount = Mathf.Max(0, Mathf.FloorToInt(baseAmount * multiple));

                if (finalAmount <= 0) continue;

                // аккуратно мерджим одинаковые ID (удобно для стакаемых)
                var same = result.FirstOrDefault(x => x.id == rn.id && x.isAmountable == rn.isAmountable);
                if (same == null)
                {
                    result.Add(new Need
                    {
                        id = rn.id,
                        isAmountable = rn.isAmountable,
                        count = finalAmount
                    });
                }
                else
                {
                    checked
                    {
                        same.count += finalAmount;
                    }
                }
            }

            return result;
        }

        // ------------------------------
        //            LOOT BOX
        // ------------------------------

        public bool OnOpenStorage(CSteamID instigator, InteractableStorage storage)
        {
            try
            {
                var drop = BarricadeManager.FindBarricadeByRootTransform(storage.transform);
                if (drop == null) { return true; }

                var lb = config?.lootboxes?.FirstOrDefault(b => b.barricadeID == drop.asset.id);
                if (lb == null) { return true; }

                var player = PlayerTool.getPlayer(instigator);
                if (!player) { return false; }

                // Ящик сейчас на КД?
                bool onCooldown = _boxCooldowns.Exists(x => x.lastInstance == drop.instanceID && DateTime.UtcNow < x._time);

                if (!onCooldown)
                {
                    // Требуется ключ только В МОМЕНТ РЕСПАВНА
                    if (lb.isNeedKey && !TryConsumeKey(UnturnedPlayer.FromPlayer(player), lb))
                    {
                        return false;
                    }

                    // Роллим новый лут и КЛАДЁМ в контейнер
                    storage.items.clear();
                    var stacks = RollBoxStacks(lb); // отдаёт список Item для укладки

                    foreach (var it in stacks)
                    {
                        // кладём внутрь, при переполнении — дропаем возле ящика
                        if (!storage.items.tryAddItem(it, true))
                            ItemManager.dropItem(it, storage.transform.position, true, true, true);
                    }

                    var data = drop.GetServersideData();

                    // ставим КД только если задан
                    if (lb.reloadTimer > 0)
                        _boxCooldowns.Add(new BoxRespawn
                        {
                            boxID = drop.asset.id,
                            rotation = data.rotation,
                            pos_x = data.point.x,
                            pos_y = data.point.y,
                            pos_z = data.point.z,
                            destroyer = null,
                            lastInstance = drop.instanceID,
                            storage = drop.interactable as InteractableStorage,
                            _time = DateTime.UtcNow.AddSeconds(lb.reloadTimer)
                        });
                }

                // В любом случае теперь пусть игрок откроет ящик и увидит содержимое
                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine($"[Loot] OnOpenStorage error: {e}");
                return true;
            }
        }

        private void CloseAllViewers(uint instanceID)
        {
            foreach (var sp in Provider.clients)
            {
                var inv = sp.player.inventory;
                if (inv.isStoring && inv.storage != null && inv.storage.GetInstanceID() == instanceID)
                    inv.closeStorage();
            }
        }
        private IEnumerator LootboxCooldownWatcher()
        {
            while (true)
            {
                foreach (var kv in _boxCooldowns)
                {
                    if (kv.lastInstance != uint.MaxValue && kv.storage.items.getItemCount() <= 0)
                    {
                        CloseAllViewers(kv.lastInstance);
                        var drop = RaycastHelper.GetBarricadeByInstanceID(kv.lastInstance);
                        if (drop == null) continue;
                        if (!BarricadeManager.tryGetRegion(drop.model, out byte x, out byte y, out ushort plant, out BarricadeRegion region)) continue;
                        BarricadeManager.destroyBarricade(drop, x, y, plant);
                        kv.lastInstance = uint.MaxValue;
                        kv.storage = null;
                    }
                    if (DateTime.UtcNow >= kv._time)
                    {
                        try
                        {
                            // КД закончился — закрываем всем, чтобы для нового лута пришлось открыть заново
                            if (kv.lastInstance != uint.MaxValue)
                            {
                                CloseAllViewers(kv.lastInstance);
                                var drop = RaycastHelper.GetBarricadeByInstanceID(kv.lastInstance);
                                if (drop == null) continue;
                                if (!BarricadeManager.tryGetRegion(drop.model, out byte x, out byte y, out ushort plant, out BarricadeRegion region)) continue;
                                BarricadeManager.destroyBarricade(drop, x, y, plant);
                                kv.lastInstance = uint.MaxValue;
                                kv.storage = null;
                            }
                            ItemBarricadeAsset asset = (ItemBarricadeAsset)Assets.find(EAssetType.ITEM, kv.boxID);
                            if (asset == null)
                            {
                                continue;
                            }
                            BarricadeManager.dropNonPlantedBarricade(new Barricade(asset), new Vector3(kv.pos_x, kv.pos_y, kv.pos_z), kv.rotation, 0, 0);
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine($"[Loot] Cooldown watcher error: {e}");
                        }
                    }
                }
                _boxCooldowns.RemoveAll(x => DateTime.UtcNow >= x._time);
                yield return new WaitForSeconds(1.0f);
            }
        }
        // ====== генерация предметов ДЛЯ КОНТЕЙНЕРА ======
        // формируем список готовых Item (каждый элемент — отдельный стак)
        private List<SDG.Unturned.Item> RollBoxStacks(LootBox lb)
        {
            var result = new List<SDG.Unturned.Item>();
            if (lb.items == null || lb.items.Count == 0) return result;

            int min = lb.minItems;
            int max = lb.maxItems;
            int want = _rng.Next(min, max + 1);

            // кандидаты (прошли по шансу). Каждый кандидат — один «тип» стека.
            var candidates = new List<RandomNeed>();
            foreach (var rn in lb.items)
            {
                if (rn == null) continue;
                int chance = Mathf.Clamp(rn.chance, 0, 100);
                if (chance <= 0) continue;
                if (_rng.Next(0, 100) >= chance) continue;
                candidates.Add(rn);
            }

            // если кандидатов меньше, чем хотим — берём все
            if (candidates.Count > want)
            {
                // случайно выберем нужное число кандидатов
                for (int i = 0; i < want; i++)
                {
                    int pick = _rng.Next(0, candidates.Count);
                    result.AddRange(BuildStacksFromRandomNeed(candidates[pick]));
                    candidates.RemoveAt(pick);
                }
                return result;
            }
            else
            {
                foreach (var rn in candidates)
                    result.AddRange(BuildStacksFromRandomNeed(rn));
                return result;
            }
        }

        // из одной RandomNeed строим ОДИН стак для amountable или count штук для нестакаемых
        private IEnumerable<SDG.Unturned.Item> BuildStacksFromRandomNeed(RandomNeed rn)
        {
            var items = new List<SDG.Unturned.Item>();
            var asset = Assets.find(EAssetType.ITEM, rn.id) as ItemAsset;
            if (asset == null) return items;

            if (rn.isAmountable)
            {
                int amount = rn.isRandomAmount
                    ? _rng.Next(Mathf.Min(rn.minAmount, rn.maxAmount), Mathf.Max(rn.minAmount, rn.maxAmount) + 1)
                    : rn.count;

                amount = Mathf.Clamp(amount, 1, asset.MaxAmountAsByte > 0 ? asset.MaxAmountAsByte : (byte)1);

                items.Add(new SDG.Unturned.Item(rn.id, (byte)amount, 100, asset.getState()));
            }
            else
            {
                int count = rn.isRandomAmount
                    ? _rng.Next(Mathf.Min(rn.minAmount, rn.maxAmount), Mathf.Max(rn.minAmount, rn.maxAmount) + 1)
                    : rn.count;

                count = Math.Max(1, count);

                for (int i = 0; i < count; i++)
                    items.Add(new SDG.Unturned.Item(rn.id, 1, 100, asset.getState()));
            }

            return items;
        }

        private bool TryConsumeKey(UnturnedPlayer up, LootBox lb)
        {
            if (!lb.isNeedKey) return true;

            // считаем суммарное количество ключей (для amountable/не amountable)
            int total = 0;
            var slots = new List<(byte page, ItemJar jar)>();

            for (byte p = 0; p < PlayerInventory.PAGES; p++)
            {
                foreach (var jar in up.Player.inventory.items[p].items)
                {
                    if (jar.item.id != lb.keyID) continue;
                    slots.Add((p, jar));
                    total += lb.isAmountableKey ? jar.item.amount : 1;
                }
            }

            if (total <= 0) return false;

            if (!lb.isDestroyKey) return true;

            // Сжигаем 1 "единицу" ключа
            int need = 1;
            foreach (var (page, jar) in slots)
            {
                var index = up.Player.inventory.items[page].getIndex(jar.x, jar.y);
                if (index < 0) continue;

                if (lb.isAmountableKey)
                {
                    if (jar.item.amount > need)
                    {
                        jar.item.amount -= (byte)need;
                        up.Player.inventory.updateAmount(page,index,jar.item.amount);
                        up.Player.inventory.ReceiveUpdateAmount(page, index, jar.item.amount);
                        up.Player.inventory.sendUpdateAmount(page, jar.x, jar.y, jar.item.amount);
                        need = 0;
                    }
                    else
                    {
                        need -= jar.item.amount;
                        up.Player.inventory.removeItem(page, index);
                        up.Player.inventory.ReceiveItemRemove(page, jar.x, jar.y);
                    }
                }
                else
                {
                    // нестакаемый — просто удаляем предмет
                    up.Player.inventory.removeItem(page, index);
                    up.Player.inventory.ReceiveItemRemove(page, jar.x, jar.y);
                    need = 0;
                }

                if (need <= 0) break;
            }

            return true;
        }


    }
}
