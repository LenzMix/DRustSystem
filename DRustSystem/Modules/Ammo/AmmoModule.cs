using DRustSystem.Component;
using DRustSystem.Helpers;
using DRustSystem.Modules.Craft; // для Need
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace DRustSystem
{
    public class AmmoModule
    {
        public AmmoConfig config;

        // --- Трекинг «какой тип сейчас в стволе» (по игроку и оружию) ---
        // Ключ: (SteamID64, weaponID) -> itemID типа патрона в магазине
        //private readonly Dictionary<(ulong, ushort), ushort> _loadedType = new Dictionary<(ulong, ushort), ushort>();

        // --- Пул «ожидаем выбора» для UI-колеса ---
        // Кнопки 0..7 -> itemID, + ссылка на оружие/сетап
        private sealed class PendingReload
        {
            public UseableGun Gun;
            public WeaponSetup Setup;
            public List<ushort> TypesInOrder = new List<ushort>(); // индекс кнопки -> ammoId
        }
        //private readonly Dictionary<ulong, PendingReload> _pending = new Dictionary<ulong, PendingReload>();

        public AmmoModule()
        {
            config = XMLBaseStorage.LoadAmmos();
            EffectManager.onEffectButtonClicked += AmmoUI.OnButton;
            UnturnedPlayerEvents.OnPlayerDeath += OnDeath;
        }

        private void OnDeath(UnturnedPlayer player, EDeathCause cause, ELimb limb, CSteamID murderer)
        {
            var comp = player.GetComponent<AmmoComponent>();
            if (comp.isUI) { CloseReload(player.Player); return; }
        }

        public void UnloadModule()
        {
            EffectManager.onEffectButtonClicked -= AmmoUI.OnButton;
            UnturnedPlayerEvents.OnPlayerDeath -= OnDeath;
        }

        // ---------------------- ВХОДЫ ИЗ ПАТЧА ----------------------

        /// <summary>
        /// Вернуть WeaponSetup для оружия (или null, если не сконфигурено).
        /// </summary>
        public WeaponSetup GetWeaponSetup(UseableGun gun)
        {
            var id = gun?.equippedGunAsset?.id ?? (ushort)0;
            return config?.Weapons?.FirstOrDefault(w => w.weaponID == id);
        }

        /// <summary>
        /// Harmony Prefix(ReceiveAttachMagazine): полностью обрабатываем перезарядку для оружия из конфига.
        /// Вызывается из патча. Ванилу блокируем.
        /// </summary>
        public void HandleReloadForConfiguredWeapon(UseableGun gun, WeaponSetup setup)
        {
            var player = gun.player;
            if (player == null) return;

            // Считаем текущий и лимит
            byte current = SafeGetCurrentMagazine(player);
            byte cap = setup?.maxAmmo > 0 ? setup.maxAmmo : (byte)Mathf.Clamp(gun?.equippedGunAsset?.ammoMax ?? 0, 0, 250);

            // Какие типы из конфига вообще есть у игрока?
            var availableTypes = ListAvailableAmmoTypes(player, setup);
            if (availableTypes.Count == 0)
                return; // нечем заряжать

            if (availableTypes.Count >= 2)
            {
                // Открываем круг: выбор типа
                OpenWheelUI(player, setup, availableTypes);
                return;
            }

            // Один тип — делаем стационарную дозарядку
            var chosenId = availableTypes[0];
            ApplyChosenAmmo(player, gun, setup, chosenId);
        }

        // ---------------------- UI callbacks ----------------------

        /// <summary>
        /// Нажали на сектор круга (AmmoUI.OnButton → сюда).
        /// </summary>
        internal void ReloadWeapon(Player player, int selectIndex)
        {
            var steam = player.channel.owner.playerID.steamID.m_SteamID;
            var comp = player.GetComponent<AmmoComponent>();

            if (!comp.isUI) { CloseReload(player); return; }

            if (selectIndex < 0 || selectIndex >= comp.capsules.Count()) { CloseReload(player); return; }

            ushort chosenAmmoId = comp.capsules[selectIndex].id;

            WeaponSetup weaponSetup = config.Weapons.Find(x => x.weaponID == player.equipment.itemID && x.ammoItems.Contains(chosenAmmoId));

            if (weaponSetup == null || !(player.equipment.useable is UseableGun)) { CloseReload(player); return; }
            CloseReload(player);

            ApplyChosenAmmo(player, (UseableGun)player.equipment.useable, weaponSetup, chosenAmmoId);
        }

        internal void CloseReload(Player player)
        {
            var steam = player.channel.owner.playerID.steamID;
            var comp = player.GetComponent<AmmoComponent>();

            comp.isUI = false;
            comp.capsules = new List<AmmoCapsule>();

            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, false);
            EffectManager.askEffectClearByID(config.UIID, player.channel.owner.transportConnection);
        }

        // ---------------------- CORE LOGIC ----------------------

        /// <summary>
        /// Список допустимых типов из конфига, которые реально есть у игрока (по возрастанию itemID).
        /// </summary>
        public List<ushort> ListAvailableAmmoTypes(Player player, WeaponSetup setup)
        {
            var res = new List<ushort>();
            if (setup?.ammoItems == null || setup.ammoItems.Count == 0) return res;

            foreach (var id in setup.ammoItems.Distinct())
            {
                if (GetTotalCount(player, id) > 0)
                    res.Add(id);
            }

            // Можно сортировать по «сколько есть», чтобы большие были первыми (приятнее UX)
            //res = res.OrderByDescending(id => GetTotalCount(player, id)).ToList();
            return res;
        }

        /// <summary>
        /// Реальная перезарядка выбранным типом: возврат старого типа (если меняется), дозарядка до капа, анимация.
        /// </summary>
        public void ApplyChosenAmmo(Player player, UseableGun gun, WeaponSetup setup, ushort chosenAmmoId)
        {
            if (player == null || gun == null || setup == null) return;

            var weaponId = gun.equippedGunAsset.id;

            // Текущее состояние
            byte current = SafeGetCurrentMagazine(player);
            byte cap = setup.maxAmmo > 0 ? setup.maxAmmo : (byte)250;
            if (current > cap) current = cap; // страховка

            var prevType = GetLoadedType(player, weaponId);

            int have = GetTotalCount(player, chosenAmmoId);
            if (have <= 0) return;

            // 2) Дозарядка выбранным типом
            if (prevType.HasValue && prevType.Value == chosenAmmoId)
            {
                int needToMaxAdd = cap - current;
                int allowAdd = Math.Min(needToMaxAdd, have);
                int setAmmo = Math.Min(cap, current + allowAdd);
                var Needs = new List<Need> {
                new Need 
                { 
                    id = chosenAmmoId, 
                    count = allowAdd, 
                    isAmountable = true }
                };
                if (!NeedHelper.RemoveNeeds(player, Needs))
                    return;
                SafeSetCurrentMagazine(player, Convert.ToByte(setAmmo), chosenAmmoId);
                bool rechamber1 = (current == 0);
                TryPlayReload(gun, rechamber1);
                return;
            }

            // 1) Возврат оставшихся патронов, если тип меняется
            if (current > 0)
            {
                RefundAmmo(player, prevType.Value, current);
                current = 0;
            }

            int toTake = Math.Min(have, cap);

            // списать из инвентаря
            var takeNeeds = new List<Need> {
                new Need { id = chosenAmmoId, count = toTake, isAmountable = true }
            };
            if (!NeedHelper.RemoveNeeds(player, takeNeeds))
                return;

            // применить к магазину

            SafeSetCurrentMagazine(player, Convert.ToByte(toTake), chosenAmmoId);

            // 3) анимация/звук
            bool rechamber = (current == 0);
            TryPlayReload(gun, rechamber);
        }

        // ---------------------- UI helpers ----------------------

        private void OpenWheelUI(Player player, WeaponSetup setup, List<ushort> types)
        {
            var steam = player.channel.owner.playerID.steamID;

            // Порядок типов для кнопок (до 8 сегментов)

            var comp = player.GetComponent<AmmoComponent>();

            // Показать эффект
            player.setPluginWidgetFlag(EPluginWidgetFlags.Modal, true);
            EffectManager.sendUIEffect(config.UIID, config.UIKey, player.channel.owner.transportConnection, true);

            int i = 0;

            List<AmmoCapsule> capsule = new List<AmmoCapsule>();

            foreach (ushort ammoID in types)
            {
                var asset = (ItemAsset)Assets.find(EAssetType.ITEM, ammoID);
                if (asset == null) continue;
                int count = GetTotalCount(player, ammoID);
                if (count <= 0) continue;


                string countKey = $"cirlce_ammo_{i}_segment_ammo";
                string nameKey = $"cirlce_ammo_{i}_main_name";
                string imgKey = $"cirlce_ammo_{i}_segment_image";
                string imgKey2 = $"cirlce_ammo_{i}_main_image";
                string descr = $"cirlce_ammo_{i}_main_text";
                string imagelnk = IconHelper.GetIcon(ammoID, Plugin.Instance.Configuration.Instance.LinkImageLoader);

                EffectManager.sendUIEffectVisibility(config.UIKey, player.channel.owner.transportConnection, true, $"cirlce_ammo_{i}_button_rt", true);
                EffectManager.sendUIEffectText(config.UIKey, player.channel.owner.transportConnection, true, countKey, count.ToString());
                EffectManager.sendUIEffectText(config.UIKey, player.channel.owner.transportConnection, true, nameKey, asset.itemName);
                EffectManager.sendUIEffectText(config.UIKey, player.channel.owner.transportConnection, true, descr, asset.itemDescription);
                EffectManager.sendUIEffectImageURL(config.UIKey, player.channel.owner.transportConnection, true, imgKey, imagelnk);
                EffectManager.sendUIEffectImageURL(config.UIKey, player.channel.owner.transportConnection, true, imgKey2, imagelnk);

                capsule.Add(new AmmoCapsule
                {
                    id = ammoID,
                    pos = i,
                    count = count,
                });
                i++;
            }

            player.GetComponent<AmmoComponent>().capsules = capsule;
            player.GetComponent<AmmoComponent>().isUI = true;
        }

        // ---------------------- Low-level helpers ----------------------

        private byte SafeGetCurrentMagazine(Player player)
        {
            if (!(player.equipment.useable is UseableGun gun)) return 0;
            if (!GunHelper.TryParseGunMeta(player.equipment.state, out GunHelper.GunMeta meta)) return 0;
            return meta.AmmoInMag;
        }

        private void SafeSetCurrentMagazine(Player player, byte value, ushort type)
        {
            try
            {
                player.equipment.state[8] = (byte)(type & 0xFF);      // low byte
                player.equipment.state[9] = (byte)((type >> 8) & 0xFF); // high byte
                player.equipment.state[10] = value;
                player.equipment.updateState();         // локально
                player.equipment.sendUpdateState();     // рассылка
            }
            catch { /* no-op */ }
        }

        private void TryPlayReload(UseableGun gun, bool rechamber)
        {
            try { gun.ServerPlayReload(rechamber); } catch { /* no-op */ }
        }

        private ushort? GetLoadedType(Player p, ushort weaponId)
        {
            var key = (p.channel.owner.playerID.steamID.m_SteamID, weaponId);
            if (!(p.equipment.useable is UseableGun gun)) return null;
            if (!GunHelper.TryParseGunMeta(p.equipment.state, out GunHelper.GunMeta meta)) return null;
            return meta.Magazine;
        }

        private void RefundAmmo(Player player, ushort ammoId, int count)
        {
            var needs = new List<Need> {
                new Need { id = ammoId, count = count, isAmountable = true }
            };
            NeedHelper.GiveNeeds(player, needs, 1f);
        }

        /// <summary>
        /// Сколько всего единиц itemId у игрока, учитывая amountable и штучные.
        /// </summary>
        private int GetTotalCount(Player player, ushort itemId)
        {
            int total = 0;
            for (byte page = 0; page < 7; page++)
            {
                var list = player.inventory.items[page].items;
                for (int i = 0; i < list.Count; i++)
                {
                    var jar = list[i];
                    if (jar.item.id != itemId) continue;

                    // если предмет amountable — суммируем amount, иначе считаем штуками
                    var asset = Assets.find(EAssetType.ITEM, itemId) as ItemAsset;
                    if (asset != null && asset.MaxAmount > 1)
                        total += jar.item.amount;
                    else
                        total += 1;
                }
            }
            return total;
        }
    }
}
