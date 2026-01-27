using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Door
{
    public class DoorConfig
    {
        public List<DoorInfo> doors; // Список дверей
        public ushort DoorGoodEffect; // Эффект срабатывания ключа
        public ushort DoorBadEffect; // Эффект неподходящего ключа или неудачной попытки открыть дверь
    }

    public class DoorInfo
    {
        public ushort doorID; // ID Двери
        public float reloadTimer; // Таймер перезагрузки после первого открытия
        public bool isNeedKey; // Требуется ли ключ
        public ushort keyID; // ID ключа
        public bool isDestroyKey; // Уничтожать ли ключ
        public bool isAmountableKey; // Является ли ключ количественный
    }
}
