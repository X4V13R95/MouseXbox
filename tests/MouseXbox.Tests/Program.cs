using System;
using System.Collections.Generic;
using MouseXbox.Input;
using MouseXbox.Windows;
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
            TestShortcuts();
            TestStartMenu();
            TrayMenuTests.Run();
        }

        private static void TestStartMenu()
        {
            foreach (string host in new[] { "StartMenuExperienceHost", "SEARCHHOST", "SearchApp" })
                if (!StartMenuNavigation.IsShellHost(host)) throw new Exception("Missing shell host " + host);
            foreach (string other in new[] { "explorer", "GameBar", "SearchHostHelper", "MouseXbox" })
                if (StartMenuNavigation.IsShellHost(other)) throw new Exception("Unexpected host " + other);
            Check("restrict navigation filter to Start and Search", "");

            var pointerKeys = new HashSet<int> { 0xC3, 0xC4, 0xD3, 0xD4, 0xD5, 0xD6 };
            for (int vk = 0; vk <= 255; vk++)
                if (StartMenuNavigation.IsPointerKey(vk) != pointerKeys.Contains(vk))
                    throw new Exception($"Incorrect filtering of virtual key {vk:X2}");
            Check("allow keyboard arrows, D-pad and all other non-pointer keys", "");

            Pad.SetShortcut(L3 | X | A);
            Frame(0);
            Frame(A, 16, 24000, 24000);
            Frame(0, 60);
            Frame(B);
            Frame(0);
            Check("stick movement and single mouse clicks with a shared A shortcut", "up-right A+ A- B+ B-");
        }

        private static void TestShortcuts()
        {
            const int combo = L3 | X | A;
            var capture = new ShortcutCapture();
            capture.Read(A);
            if (capture.Read(0) != 0) throw new Exception("Opening click recorded");
            capture.Read(L3);
            capture.Read(L3 | X);
            capture.Read(combo);
            capture.Read(X | A);
            capture.Read(A);
            if (capture.Read(0) != combo || Shortcut.Describe(combo) != "L3 + X + A")
                throw new Exception("Incorrect capture");
            capture.Read(combo | B);
            capture.Read(combo);
            if (capture.Read(0) != 0) throw new Exception("Four buttons accepted");
            capture.Read(B);
            if (capture.Read(0) != B) throw new Exception("Retry failed");
            Check("capture, staggered release, overflow and retry", "");

            Pad.SetShortcut(combo);
            Frame(combo);
            Frame(0);
            Frame(L3);
            Frame(0);
            Frame(ViewMenu);
            Frame(ViewMenu, 900);
            Frame(0);
            Check("custom shortcut replaces defaults and ignores held keys", "");

            foreach (ushort first in new ushort[] { L3, X, A })
            foreach (ushort second in new ushort[] { L3, X, A })
            {
                if (first == second) continue;
                bool wasPaused = Pad.Paused;
                Frame(first);
                Frame((ushort)(first | second), 70);
                Frame(combo, 70);
                Frame(combo, 900);
                Frame(second);
                Frame(combo);
                Frame(0);
                Check($"three buttons in order {first:X}/{second:X}", wasPaused ? "resume" : "pause");
            }

            Frame(A);
            Frame(0, 60);
            Frame(X);
            Frame(0, 50);
            Frame(A);
            Frame(A, 300);
            Frame(A, 40);
            Frame(0);
            Check("standalone click, keyboard and drag", "A+ A- keyboard A+ A-");

            Frame(A);
            Pad.Disconnect();
            Frame(combo);
            Frame(0);
            Frame(L3);
            Frame(L3 | X);
            Frame(L3 | X, 500);
            Frame(combo);
            Frame(0);
            Check("discard pending click on disconnect and allow a held modifier", "pause");

            Pad.SetShortcut(A | X);
            Frame(0);
            Frame(A | X);
            Frame(0);
            Check("two-button shortcut while paused", "resume");
            Pad.SetShortcut(X);
            Frame(0);
            Frame(X);
            Frame(X);
            Frame(0);
            Check("single assigned button suppresses its original action", "pause");

            var triggers = new GamepadState { LeftTrigger = 160, RightTrigger = 255, Buttons = 256 };
            int triggerCombo = Shortcut.Read(triggers);
            if (!Shortcut.Valid(triggerCombo) || Shortcut.Count(triggerCombo) != 3 ||
                Shortcut.Valid(0) || Shortcut.Valid(0x0400) || Shortcut.Valid(3) || Shortcut.Valid(-1))
                throw new Exception("Invalid shortcut mask");
            Pad.SetShortcut(triggerCombo);
            Frame(0);
            Pad.Update(triggers, now += 20);
            Check("LT + RT + LB", "resume");
        }
    }
}
