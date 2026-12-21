using System;

namespace MouseXbox.Input
{
    internal sealed class Controller
    {
        internal const int A = 0x1000, B = 0x2000, X = 0x4000;
        internal const int L3 = 0x0040, R3 = 0x0080, ViewMenu = 0x0030;
        private const double DeadZone = 8000;
        private const int DesktopButtons = A | B | R3 | X;
        private const int ComboWindowMs = 180;
        private int down, armed, pending;
        private long pendingSince;
        private long last, chordStart = -1;
        private bool chordUsed, shortcutArmed;
        private double carryX, carryY;

        public bool Paused { get; private set; }
        public int ToggleButtons { get; private set; } = L3;
        public event Action PauseChanged;
        public event Action<int, int> Moved;
        public event Action<int, bool> ButtonChanged;
        public event Action KeyboardRequested;

        public void Update(GamepadState pad, long milliseconds)
        {
            double dt = Math.Min(0.04, (milliseconds - last) / 1000.0);
            last = milliseconds;
            int buttons = Shortcut.Read(pad);
            int held = buttons & ToggleButtons;
            if (held == 0) shortcutArmed = true;
            if (ToggleButtons == L3 && (buttons & ViewMenu) == ViewMenu)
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
            if (shortcutArmed && held == ToggleButtons)
            {
                shortcutArmed = false;
                TogglePause();
                return;
            }
            if (Paused) return;

            Move(pad.LeftX, pad.LeftY, dt);
            // Ignore buttons already held at connection or resume until they are released.
            armed |= DesktopButtons & ~buttons;
            int pressed = armed & buttons;
            if (!shortcutArmed) pressed &= ~ToggleButtons;
            Dispatch(pressed, (held & ~DesktopButtons) != 0, milliseconds);
        }

        public void SetShortcut(int buttons)
        {
            if (!Shortcut.Valid(buttons)) throw new ArgumentOutOfRangeException(nameof(buttons));
            Disconnect();
            ToggleButtons = buttons;
        }

        private void Dispatch(int pressed, bool modifierHeld, long now)
        {
            // Buffer only buttons shared with the shortcut. A quick standalone tap
            // is replayed on release; a longer press still permits dragging.
            int taps = pending & ~pressed;
            if (taps != 0) SetButtons(down | taps);
            pending &= pressed;
            int added = pressed & ToggleButtons & ~down & ~pending;
            if (added != 0)
            {
                pending |= added;
                pendingSince = now;
            }
            if (!modifierHeld && now - pendingSince >= ComboWindowMs) pending = 0;
            SetButtons(pressed & ~pending);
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
            armed = pending = 0;
            carryX = carryY = 0;
        }

        public void Disconnect()
        {
            Release();
            shortcutArmed = chordUsed = false;
            chordStart = -1;
        }

        public void TogglePause()
        {
            Release();
            shortcutArmed = false;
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
