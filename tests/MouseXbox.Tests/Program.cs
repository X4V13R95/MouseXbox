using System;
using System.Collections.Generic;
using MouseXbox.Input;
using static MouseXbox.Input.Controller;

namespace MouseXbox.Tests
{
    internal static class Program
    {
        private static readonly Controller Pad = new Controller();
        private static readonly List<string> Events = new List<string>();
        private static long now;

        private static void Frame(ushort buttons, int elapsed = 16, short x = 0, short y = 0)
        {
            now += elapsed;
            Pad.Update(new GamepadState { Buttons = buttons, LeftX = x, LeftY = y }, now);
        }

        private static void Check(string scenario, string expected)
        {
            var actual = string.Join(" ", Events);
            if (actual != expected)
                throw new InvalidOperationException($"{scenario}: expected [{expected}], got [{actual}]");
            Console.WriteLine("PASS " + scenario);
            Events.Clear();
        }

        [STAThread]
        private static void Main()
        {
            Pad.ButtonChanged += (button, down) =>
                Events.Add((button == A ? "A" : button == B ? "B" : "Win") + (down ? "+" : "-"));
            Pad.KeyboardRequested += () => Events.Add("keyboard");
            Pad.PauseChanged += () => Events.Add(Pad.Paused ? "pause" : "resume");
            Pad.Moved += (x, y) => Events.Add(x > 0 && y < 0 ? "up-right" : "other");

            Frame(A | B | X | L3 | R3);
            Frame(0);
            Check("held buttons at startup", "");

            Frame(X);
            for (int i = 0; i < 100; i++) Frame(X);
            Frame(0);
            Frame(X);
            Frame(0);
            Check("one keyboard toggle per X press", "keyboard keyboard");

            Frame(A);
            Frame(A);
            Frame(0);
            Frame(A);
            Frame(0);
            Check("two clicks with a held first press", "A+ A- A+ A-");

            Frame(A | B | R3);
            Frame(L3 | A | B | R3);
            Frame(L3);
            Frame(0);
            Frame(A | B | R3 | X, 16, 30000, 30000);
            Frame(L3 | A | B | R3 | X);
            Frame(0);
            Check("pause releases controls and ignores held buttons", "A+ B+ Win+ A- B- Win- pause resume");

            Frame(ViewMenu);
            Frame(ViewMenu, 699);
            Check("short chord", "");
            Frame(ViewMenu, 1);
            Frame(ViewMenu, 1000);
            Frame(0);
            Frame(L3);
            Frame(0);
            Check("long chord and L3", "pause resume");

            Frame(A | R3);
            Pad.Disconnect();
            Frame(A | R3 | X | L3);
            Frame(0);
            Check("disconnect and reconnect", "A+ Win+ A- Win-");

            Frame(0, 16, 4000, 4000);
            Frame(0, 16, 24000, 24000);
            Check("dead zone and axis direction", "up-right");
            TrayMenuTests.Run();
        }
    }
}
