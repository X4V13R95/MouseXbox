using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MouseXbox.Input;

namespace MouseXbox.Windows
{
    internal static class DesktopInput
    {
        private const uint LeftDown = 0x02, LeftUp = 0x04, RightDown = 0x08, RightUp = 0x10;
        private const uint ExtendedKey = 1, KeyUp = 2;

        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] private static extern bool GetCursorPos(out Point point);
        [DllImport("user32.dll")] private static extern bool SetCursorPos(int x, int y);
        [DllImport("user32.dll")] private static extern void mouse_event(uint flags, int x, int y, uint data, UIntPtr extra);
        [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, UIntPtr extra);

        public static void Move(int dx, int dy)
        {
            if (GetCursorPos(out Point p)) SetCursorPos(p.X + dx, p.Y + dy);
        }

        public static void SetButton(int button, bool pressed)
        {
            switch (button)
            {
                case Controller.A:
                    mouse_event(pressed ? LeftDown : LeftUp, 0, 0, 0, UIntPtr.Zero);
                    break;
                case Controller.B:
                    mouse_event(pressed ? RightDown : RightUp, 0, 0, 0, UIntPtr.Zero);
                    break;
                case Controller.R3:
                    keybd_event((byte)Keys.LWin, 0x5B, pressed ? ExtendedKey : ExtendedKey | KeyUp, UIntPtr.Zero);
                    break;
            }
        }
    }
}
