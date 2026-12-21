using System.Runtime.InteropServices;

namespace MouseXbox.Input
{
    [StructLayout(LayoutKind.Sequential)]
    internal struct GamepadState
    {
        public uint Packet;
        public ushort Buttons;
        public byte LeftTrigger, RightTrigger;
        public short LeftX, LeftY, RightX, RightY;
    }

    internal sealed class Gamepad
    {
        private int slot = -1;

        [DllImport("xinput1_4.dll")]
        private static extern uint XInputGetState(int index, out GamepadState state);

        public bool Read(out GamepadState state)
        {
            if (slot >= 0)
            {
                if (XInputGetState(slot, out state) == 0) return true;
                slot = -1;
                return false;
            }

            for (int i = 0; i < 4; i++)
            {
                if (XInputGetState(i, out state) != 0) continue;
                slot = i;
                return true;
            }
            state = default;
            return false;
        }
    }
}
