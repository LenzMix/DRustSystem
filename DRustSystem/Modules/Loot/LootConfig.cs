using DRustSystem.Modules.Craft;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Modules.Loot
{
    public class LootConfig // Сам конфиг
    {
        public List<ResourceDamager> resources; // Добываемые ресурсы
        public List<ResourceMultiple> resourcesMultiple; // Множители для донатеров

        public List<LootBox> lootboxes; // Коробки
    }

    public class LootBox // Открытие коробки
    {
        public ushort barricadeID; // ID коробки
        public float reloadTimer; // Таймер перезагрузки после первого открытия
        public bool isNeedKey; // Требуется ли ключ
        public ushort keyID; // ID ключа
        public bool isDestroyKey; // Уничтожать ли ключ
        public bool isAmountableKey; // Является ли ключ количественный
        public int minItems; // Минимальное количество предметов
        public int maxItems; // Максимальное количество предметов
        public List<RandomNeed> items; // Список возможных предметов
    }

    public class ResourceMultiple // Множитель ресурсов
    {
        public ushort weapon; // ID оружия
        public string permission; // Пермишн
        public float multiple; // Множитель
    }

    public class ResourceDamager // Настройка для конкретного ресурс объекта
    {
        public ushort resourceID; // ID Ресурса-объекта
        public List<RDamage> damages; // Дамаги разными предметами
    }

    public class RDamage // Дамаг ресурса определённым типом оружия для ResourceDamager
    {
        public List<ushort> weapon; // Все оружия
        public uint damage; // Наносимый урон
        public bool isResourcePerDamage; // Давать ли ресурс за один удар
        public List<RandomNeed> resourcePerDamage; // Количество ресурсов за удар
        public List<RandomNeed> resourcePerDestroy; // Количество ресурсов на последний удар
    }

    public class RandomNeed : Need // Надстройка над NEED (В ней изначально есть id, isAmountable, count)
    {
        public int chance; // Шанс выпадения выбранного предмета
        public bool isRandomAmount; // Рандомное ли количество
        public byte minAmount; // Минимальное количество
        public byte maxAmount; // Максимальное количество
    }
}
