using DRustSystem.Component;
using DRustSystem.Modules.Sleeper;
using HarmonyLib;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DRustSystem.Helpers.InventoryHelper;

namespace DRustSystem
{
    // Данный патч добавляет блокировку прыжков

    [HarmonyPatch(typeof(PlayerMovement))]
    [HarmonyPatch(nameof(PlayerMovement.simulate), new Type[] {
        typeof(uint), typeof(int), typeof(int), typeof(int),
        typeof(float), typeof(float), typeof(bool), typeof(bool), typeof(float)
    })]
    public static class simulatePlayerMovementPatch
    {
        [HarmonyPrefix]
        public static void Prefix(
            PlayerMovement __instance,
            uint simulation, int recov, int input_x, int input_y,
            float look_x, float look_y, bool inputJump, bool inputSprint, float deltaTime)
        {
            //Console.WriteLine("PlayerMovement.simulate Prefix Patch work");
            var comp = __instance.player.GetComponent<PlayerComponent>();
            var now = DateTime.UtcNow;

            __instance.player.life.serverModifyStamina(100);

            bool groundedNow = __instance.isGrounded;
            bool inSwim = __instance.player.stance.stance == EPlayerStance.SWIM;

            // 1) Старт "ожидания" КД в момент начала прыжка (на земле)
            //    (не трогаем мультипликатор, прыжок проходит как обычно)
            if (groundedNow && inputJump && !comp.jumpCooldownPending && now >= comp.jumpCooldownUntil)
            {
                comp.jumpCooldownPending = true;
            }

            // 2) Детект приземления: было в воздухе -> стало на земле
            if (!comp.wasGrounded && groundedNow && comp.jumpCooldownPending)
            {
                comp.jumpCooldownPending = false;
                comp.jumpCooldownUntil = now.AddSeconds(2);

                // Запускаем "блок прыжка" на 4 сек (кроме воды, если нужно не ломать всплытие)
                if (!inSwim)
                    SetJumpMul(__instance, 0f);
            }

            // 3) Поддержка активного КД
            if (now < comp.jumpCooldownUntil)
            {
                if (!inSwim) SetJumpMul(__instance, 0f);
            }
            else
            {
                // КД закончился — вернём обычный прыжок
                SetJumpMul(__instance, 1f);
            }

            // обновляем «прошлое» состояние
            comp.wasGrounded = groundedNow;
        }

        private static void SetJumpMul(PlayerMovement mv, float target)
        {
            // меняем только при необходимости — меньше сетевого шума
            if (Math.Abs(mv.pluginJumpMultiplier - target) > 0.0001f)
                mv.sendPluginJumpMultiplier(target); // сервер расшарит владельцу
        }
    }
}
