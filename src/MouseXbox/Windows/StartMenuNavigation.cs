using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace MouseXbox.Windows
{
    // XInput reads don't consume the gamepad virtual keys Windows sends to Start.
    // Install the filter only while the shell surface owns the foreground.
    internal sealed class StartMenuNavigation : IDisposable
    {
        private const int KeyboardLowLevel = 13;
        private const int GamepadA = 0xC3, GamepadB = 0xC4;
        private const int LeftStickUp = 0xD3, LeftStickLeft = 0xD6;
        private delegate IntPtr KeyboardProc(int code, IntPtr message, IntPtr data);
        private readonly KeyboardProc callback;
        private IntPtr foreground, hook;

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SetWindowsHookEx(int type, KeyboardProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr handle);
        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr handle, int code, IntPtr message, IntPtr data);

        public StartMenuNavigation() { callback = Filter; }

        public void Update(bool active)
        {
            IntPtr window = active ? GetForegroundWindow() : IntPtr.Zero;
            if (window == foreground) return;
            RemoveHook();
            foreground = window;
            if (window == IntPtr.Zero || GetWindowThreadProcessId(window, out int pid) == 0) return;

            try
            {
                using (var process = Process.GetProcessById(pid))
                    if (!IsShellHost(process.ProcessName)) return;
            }
            catch (ArgumentException) { return; } // The window closed during the lookup.
            catch (InvalidOperationException) { return; }
            catch (Win32Exception) { return; }

            hook = SetWindowsHookEx(KeyboardLowLevel, callback, GetModuleHandle(null), 0);
        }

        internal static bool IsShellHost(string name) =>
            string.Equals(name, "StartMenuExperienceHost", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "SearchHost", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(name, "SearchApp", StringComparison.OrdinalIgnoreCase);

        internal static bool IsPointerKey(int key) =>
            (key >= LeftStickUp && key <= LeftStickLeft) || key == GamepadA || key == GamepadB;

        private IntPtr Filter(int code, IntPtr message, IntPtr data)
        {
            // Only inspect vkCode. Mouse clicks and physical keyboard arrows are unrelated.
            if (code == 0 && IsPointerKey(Marshal.ReadInt32(data)) && GetForegroundWindow() == foreground)
                return new IntPtr(1);
            return CallNextHookEx(hook, code, message, data);
        }

        private void RemoveHook()
        {
            if (hook == IntPtr.Zero) return;
            UnhookWindowsHookEx(hook);
            hook = IntPtr.Zero;
        }

        public void Dispose() => RemoveHook();
    }
}
