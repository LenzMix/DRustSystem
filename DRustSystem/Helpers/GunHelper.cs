using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DRustSystem.Helpers
{
    public static class GunHelper
    {
        public enum Firemode : byte { Safety = 0, Semi = 1, Auto = 2, Burst = 3 }

        public struct GunMeta
        {
            public ushort Sight, Tactical, Grip, Barrel, Magazine;
            public byte AmmoInMag;
            public Firemode Mode;
            public bool TacticalOn;
            public byte SightDur, TacticalDur, GripDur, BarrelDur, MagDur;
        }

        public static bool TryParseGunMeta(byte[] state, out GunMeta m)
        {
            m = default;
            if (state == null || state.Length < 18) return false;

            m.Sight = ToUShort(state[0], state[1]);
            m.Tactical = ToUShort(state[2], state[3]);
            m.Grip = ToUShort(state[4], state[5]);
            m.Barrel = ToUShort(state[6], state[7]);
            m.Magazine = ToUShort(state[8], state[9]);

            m.AmmoInMag = state[10];
            m.Mode = (Firemode)state[11];
            m.TacticalOn = state[12] == 1;

            m.SightDur = state[13];
            m.TacticalDur = state[14];
            m.GripDur = state[15];
            m.BarrelDur = state[16];
            m.MagDur = state[17];
            return true;
        }

        private static ushort ToUShort(byte lo, byte hi) => (ushort)(lo | (hi << 8));
    }
}
