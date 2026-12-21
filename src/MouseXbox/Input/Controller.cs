using System;

namespace MouseXbox.Input
{
    internal sealed class Controller
    {
        internal const int A = 0x1000, B = 0x2000, X = 0x4000;
        internal const int L3 = 0x0040, R3 = 0x0080, ViewMenu = 0x0030;
        private const double DeadZone = 8000;
        private int down, armed;
        private long last, chordStart = -1;
        private bool chordUsed, l3Armed;
        private double carryX, carryY;

        public bool Paused { get; private set; }
        public event Action PauseChanged;
        public event Action<int, int> Moved;
        public event Action<int, bool> ButtonChanged;
        public event Action KeyboardRequested;

        public void Update(GamepadState pad, long milliseconds)
        {
            double dt = Math.Min(0.04, (milliseconds - last) / 1000.0);
            last = milliseconds;
            bool l3Pressed = (pad.Buttons & L3) != 0;
            bool toggleWithL3 = l3Pressed && l3Armed;
            l3Armed = !l3Pressed;
            if ((pad.Buttons & ViewMenu) == ViewMenu)
            {
                Release();
                if (chordStart < 0) chordStart = milliseconds;
                if (!chordUsed && milliseconds - chordStart >= 700)
                {
                    chordUsed = true;
                    TogglePause();
                }
                return;
            }
            chordStart = -1;
            chordUsed = false;
            if (toggleWithL3) TogglePause();
            if (Paused) return;

            Move(pad.LeftX, pad.LeftY, dt);
            // Ignore buttons already held at connection or resume until they are released.
            armed |= (A | B | R3 | X) & ~pad.Buttons;
            SetButtons(armed & pad.Buttons);
        }

        private void SetButtons(int pressed)
        {
            int changed = down ^ pressed;
            down = pressed;
            if ((changed & A) != 0) ButtonChanged?.Invoke(A, (pressed & A) != 0);
            if ((changed & B) != 0) ButtonChanged?.Invoke(B, (pressed & B) != 0);
            if ((changed & R3) != 0) ButtonChanged?.Invoke(R3, (pressed & R3) != 0);
            if ((changed & pressed & X) != 0) KeyboardRequested?.Invoke();
        }

        private void Release()
        {
            SetButtons(0);
            armed = 0;
            carryX = carryY = 0;
        }

        public void Disconnect()
        {
            Release();
            l3Armed = chordUsed = false;
            chordStart = -1;
        }

        public void TogglePause()
        {
            Release();
            Paused = !Paused;
            PauseChanged?.Invoke();
        }

        private void Move(double x, double y, double dt)
        {
            double radius = Math.Sqrt(x * x + y * y);
            if (radius <= DeadZone) { carryX = carryY = 0; return; }
            double strength = Math.Min(1, (radius - DeadZone) / (32767 - DeadZone));
            double distance = dt * (80 * strength + 1350 * strength * strength);
            carryX += x / radius * distance;
            carryY -= y / radius * distance;
            int dx = (int)carryX, dy = (int)carryY;
            carryX -= dx;
            carryY -= dy;
            if (dx != 0 || dy != 0) Moved?.Invoke(dx, dy);
        }
    }
}
