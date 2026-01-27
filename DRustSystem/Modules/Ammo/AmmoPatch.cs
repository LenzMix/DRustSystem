using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem
{
    [HarmonyPatch(typeof(UseableGun))]
    static class GunReloadPatch
    {
        [HarmonyPrefix]
        [HarmonyPatch("ReceiveAttachMagazine")]
        static bool Prefix_ReceiveAttachMagazine(UseableGun __instance /*, остальные args не нужны*/)
        {
            var setup = Plugin.Instance.ammoModule.GetWeaponSetup(__instance);
            if (setup == null)
                return true; // оружие не в конфиге -> пусть ванила

            // Всегда перехватываем и делаем свою перезарядку под cap из конфига
            Plugin.Instance.ammoModule.HandleReloadForConfiguredWeapon(__instance, setup);
            return false; // блокируем ванильный attach
        }

        // Postfix больше не нужен. Если хочешь — оставь пустым для отладки.
    }

}
