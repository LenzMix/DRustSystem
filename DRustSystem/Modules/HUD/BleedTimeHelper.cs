using HarmonyLib;
using System.Reflection;
using SDG.Unturned;
using UnityEngine;

public static class BleedTimeHelper
{
    static readonly FieldInfo FI_lastBleeding = AccessTools.Field(typeof(PlayerLife), "lastBleeding");
    static readonly FieldInfo FI_lastBleed = AccessTools.Field(typeof(PlayerLife), "lastBleed");

    // Сколько секунд до авто-окончания кровотечения
    public static float GetBleedSecondsLeft(Player player)
    {
        var life = player.life;
        if (!life.isBleeding) return 0f;

        if (!Provider.modeConfigData.Players.Can_Stop_Bleeding)
            return float.PositiveInfinity; // авто-стоп выключен

        uint lastBleeding = (uint)FI_lastBleeding.GetValue(life);
        uint now = player.input.simulation;

        float regenTicks = Provider.modeConfigData.Players.Bleed_Regen_Ticks *
                           (1f - player.skills.mastery(1, 4) * 0.5f);

        float remainingTicks = Mathf.Max(0f, regenTicks - (now - lastBleeding));
        return remainingTicks * PlayerInput.RATE;
    }

    // Сколько секунд до следующего тика урона от кровотечения
    public static float GetSecondsToNextBleedTick(Player player)
    {
        var life = player.life;
        if (!life.isBleeding) return float.PositiveInfinity;

        uint lastBleed = (uint)FI_lastBleed.GetValue(life);
        uint now = player.input.simulation;

        float ticksLeft = Provider.modeConfigData.Players.Bleed_Damage_Ticks - (now - lastBleed);
        if (ticksLeft < 0f) ticksLeft = 0f;

        return ticksLeft * PlayerInput.RATE;
    }
}