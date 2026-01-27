using DRustSystem.Helpers;
using Rocket.API;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace DRustSystem
{
    public class CmdGoSleeper : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "gotosleeper";
        public string Help => "Телепорт к случайному слипперу (манекену)";
        public string Syntax => "/gotosleeper [фильтр_по_нику]";
        public List<string> Aliases => new List<string> { "gosleeper", "gts" };
        public List<string> Permissions => new List<string> { "yourplugin.gotosleeper" };

        public void Execute(IRocketPlayer caller, string[] args)
        {
            var up = (UnturnedPlayer)caller;

            var module = Plugin.Instance?.sleepingModule;
            if (module == null)
            {
                UnturnedChat.Say(caller, "Модуль слипперов не инициализирован.");
                return;
            }

            var sleepers = module.sleepers;
            if (sleepers == null || sleepers.Count == 0)
            {
                UnturnedChat.Say(caller, "Слипперы не найдены.");
                return;
            }

            // Необязательный фильтр по части ника: /gotosleeper vasya
            if (args.Length > 0)
            {
                string needle = string.Join(" ", args).Trim();
                sleepers = sleepers
                    .Where(s => !string.IsNullOrEmpty(s.playerName) &&
                                s.playerName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();

                if (sleepers.Count == 0)
                {
                    UnturnedChat.Say(caller, $"Слипперы с ником, содержащим \"{needle}\", не найдены.");
                    return;
                }
            }

            // Берём случайного
            int i = UnityEngine.Random.Range(0, sleepers.Count);
            var pick = sleepers[i];

            // Пробуем взять живой drop по instanceID
            Vector3 pos = pick.position; // запасной вариант
            BarricadeDrop drop = null;
            try
            {
                drop = RaycastHelper.GetBarricadeByInstanceID(pick.instanceID);
            }
            catch { /* совместимость */ }

            if (drop != null)
            {
                pos = drop.GetServersideData().point;
            }

            // Чуть поднять над землёй, чтобы не застрять в манекене
            pos.y += 2f;

            // Телепорт
            try
            {
                up.Teleport(pos, up.Rotation);
                UnturnedChat.Say(caller, $"Телепорт к слипперу: {pick.playerName} (inst {pick.instanceID}).");
            }
            catch (Exception e)
            {
                UnturnedChat.Say(caller, "Ошибка телепорта. Смотри консоль.");
                Rocket.Core.Logging.Logger.LogException(e);
            }
        }
    }
}
