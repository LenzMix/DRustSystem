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
    public class CmdDumpKids : IRocketCommand
    {
        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "dumpkids";
        public string Help => "Вывести всех детей объекта под прицелом с их Instance ID";
        public string Syntax => "/dumpkids [дистанция]";
        public List<string> Aliases => new List<string> { "kids", "tracekids" };
        public List<string> Permissions => new List<string> { "yourplugin.dumpkids" };

        public void Execute(IRocketPlayer caller, string[] args)
        {
            var up = (UnturnedPlayer)caller;
            float dist = 8f;
            if (args.Length > 0 && float.TryParse(args[0], out var d)) dist = Mathf.Clamp(d, 1f, 100f);

            var ray = new Ray(up.Player.look.aim.position, up.Player.look.aim.forward);

            int mask =
                RayMasks.BARRICADE |
                RayMasks.STRUCTURE |
                RayMasks.BLOCK_COLLISION |
                RayMasks.SMALL |
                RayMasks.LARGE |
                RayMasks.ITEM |
                RayMasks.GROUND |
                RayMasks.VEHICLE;

            if (!Physics.Raycast(ray, out var hit, dist, mask))
            {
                UnturnedChat.Say(caller, $"Ничего не найдено в пределах {dist}м.");
                return;
            }

            // Берём корень и пытаемся сопоставить с drop’ами
            Transform root = hit.transform.root;

            BarricadeDrop bdrop = BarricadeManager.FindBarricadeByRootTransform(root);
            StructureDrop sdrop = null;
            try
            {
                // В новых версиях есть аналогичный метод для структур
                sdrop = StructureManager.FindStructureByRootTransform(root);
            }
            catch { /* на старых версиях метода может не быть */ }

            // Собираем всех деток
            var all = root.GetComponentsInChildren<Transform>(true);

            string PathOf(Transform t)
            {
                if (t == root) return t.name;
                var stack = new List<string>();
                var cur = t;
                while (cur != null && cur != root) { stack.Add(cur.name); cur = cur.parent; }
                stack.Reverse();
                return $"{root.name}/{string.Join("/", stack)}";
            }

            Rocket.Core.Logging.Logger.Log("===== /dumpkids =====");
            Rocket.Core.Logging.Logger.Log($"Root: {root.name}  goID={root.gameObject.GetInstanceID()}  trID={root.GetInstanceID()}");
            if (bdrop != null)
                Rocket.Core.Logging.Logger.Log($"  BarricadeDrop.instanceID = {bdrop.instanceID}");
            if (sdrop != null)
                Rocket.Core.Logging.Logger.Log($"  StructureDrop.instanceID = {sdrop.instanceID}");

            for (int i = 0; i < all.Length; i++)
            {
                var t = all[i];
                string line =
                    $"{i:000} | {PathOf(t)} | goID={t.gameObject.GetInstanceID()} | trID={t.GetInstanceID()}";
                Rocket.Core.Logging.Logger.Log(line);
            }
            Rocket.Core.Logging.Logger.Log("===== end /dumpkids =====");

            UnturnedChat.Say(caller, $"Нашёл {all.Length} дочерних трансформ(ов). Смотри консоль сервера.");
        }
    }
}
