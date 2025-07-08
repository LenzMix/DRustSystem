using System.Collections.Generic;

namespace DRustSystem.Modules.Locker
{
    public class LockerConfig
    {
        public ushort codeLockID;
        public ushort keyLockID;

        public ushort LockUIID;
        public short KeyLockUIID;

        public int damagePerWrongCode;

        public ushort WrongCodeEffectID;
        public ushort WrongKeyEffectID;
        public ushort GoodCodeEffectID;
        public ushort GoodKeyEffectID;
        public ushort HornEffectID;

        public List<LockUpdate> storageLockers;
        public List<LockUpdate> doorLockers;
    }

    public class LockUpdate
    {
        public string lockName;
        public List<LockItem> items;
    }

    public class LockItem
    {
        public ELockType lockType;
        public ushort itemID;
    }

    public enum ELockType {
        none,
        keylock,
        codelock
    }
}