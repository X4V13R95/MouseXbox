using System;
using System.Collections.Generic;
using System.Linq;

namespace MouseXbox.Input
{
    internal static class Shortcut
    {
        private const int LT = 1 << 16, RT = 1 << 17;
        private const int Supported = 0xF3FF | LT | RT;
        private static readonly Dictionary<int, string> Names = new Dictionary<int, string>
        {
            { Controller.L3, "L3" }, { Controller.R3, "R3" }, { 256, "LB" }, { 512, "RB" },
            { LT, "LT" }, { RT, "RT" }, { 32, "View" }, { 16, "Menu" },
            { 1, "↑" }, { 2, "↓" }, { 4, "←" }, { 8, "→" },
            { Controller.X, "X" }, { 0x8000, "Y" }, { Controller.A, "A" }, { Controller.B, "B" }
        };

        public static int Read(GamepadState state) => (state.Buttons & Supported)
            | (state.LeftTrigger >= 128 ? LT : 0) | (state.RightTrigger >= 128 ? RT : 0);

        public static string Describe(int mask) =>
            string.Join(" + ", Names.Where(pair => (mask & pair.Key) != 0).Select(pair => pair.Value));

        public static int Count(int mask)
        {
            int count = 0;
            for (; mask != 0; mask &= mask - 1) count++;
            return count;
        }

        public static bool Valid(int mask) => mask > 0 && (mask & ~Supported) == 0 &&
            Count(mask) <= 3 && (mask & 3) != 3 && (mask & 12) != 12;
    }

    internal sealed class ShortcutCapture
    {
        private bool ready;
        public int Candidate { get; private set; }
        public bool Invalid { get; private set; }

        // Ignore the click that opened the tray item. Save the largest simultaneous
        // set on release, so staggered releases never turn a chord into a single key.
        public int Read(int held)
        {
            if (held == 0)
            {
                ready = true;
                int result = Invalid ? 0 : Candidate;
                Candidate = 0;
                Invalid = false;
                return result;
            }
            if (!ready) return 0;
            if (!Shortcut.Valid(held)) Invalid = true;
            if (Shortcut.Count(held) >= Shortcut.Count(Candidate)) Candidate = held;
            return 0;
        }
    }
}
