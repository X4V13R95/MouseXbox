using System;
using System.Drawing;
using System.IO;
using System.Security;
using System.Windows.Forms;
using Microsoft.Win32;
using MouseXbox.Input;
using Shortcut = MouseXbox.Input.Shortcut;

namespace MouseXbox.Windows
{
    internal sealed class ShortcutDialog : Form
    {
        private readonly Language language;
        private readonly Label heading = new Label();
        private readonly Label keys = new Label();
        private ShortcutCapture capture = new ShortcutCapture();
        private readonly Timer timeout = new Timer { Interval = 20000 };

        public int Result { get; private set; }

        public ShortcutDialog(Language language, int current, Icon icon)
        {
            this.language = language;
            Text = "MouseXbox";
            Icon = icon;
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = MaximizeBox = false;
            TopMost = true;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(22, 38, 53);
            Font = new Font("Segoe UI", 10);
            RightToLeft = language.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = language.IsRtl;
            AutoScaleMode = AutoScaleMode.None;
            float scale;
            using (var graphics = Graphics.FromHwnd(IntPtr.Zero)) scale = graphics.DpiX / 96f;
            ClientSize = new Size((int)(416 * scale), (int)(256 * scale));
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
                Padding = new Padding((int)(14 * scale)) };
            foreach (int height in new[] { 29, 28, 19, 24 })
                layout.RowStyles.Add(new RowStyle(SizeType.Percent, height));
            heading.Text = language.PressCombo;
            heading.Font = new Font(Font.FontFamily, 13, FontStyle.Bold);
            keys.Font = new Font(Font.FontFamily, 16, FontStyle.Bold);
            keys.RightToLeft = RightToLeft.No;
            keys.Text = "1 – 3";
            keys.ForeColor = Color.FromArgb(0, 107, 81);
            var previous = new Label { Text = language.Pause + " / " + language.Resume + "   ·   " +
                Shortcut.Describe(current), ForeColor = Color.FromArgb(65, 83, 96) };
            foreach (var label in new[] { heading, keys, previous })
            {
                label.Dock = DockStyle.Fill;
                label.TextAlign = ContentAlignment.MiddleCenter;
                layout.Controls.Add(label);
            }
            var cancel = new Button { Text = language.Cancel, DialogResult = DialogResult.Cancel,
                Size = new Size((int)(160 * scale), (int)(34 * scale)), Anchor = AnchorStyles.None };
            CancelButton = cancel;
            layout.Controls.Add(cancel);
            Controls.Add(layout);
            timeout.Tick += delegate { DialogResult = DialogResult.Cancel; Close(); };
            timeout.Start();
        }

        public void Read(bool connected, GamepadState state)
        {
            if (!connected)
            {
                capture = new ShortcutCapture();
                heading.Text = language.Waiting;
                keys.Text = "1 – 3";
                return;
            }
            heading.Text = language.PressCombo;
            Result = capture.Read(Shortcut.Read(state));
            if (Result != 0)
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }
            keys.Text = capture.Invalid || capture.Candidate == 0 ? "1 – 3" : Shortcut.Describe(capture.Candidate);
            keys.ForeColor = capture.Invalid ? Color.Firebrick : Color.FromArgb(0, 107, 81);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) timeout.Dispose();
            base.Dispose(disposing);
        }
    }

    internal static class ShortcutSettings
    {
        private const string Path = @"HKEY_CURRENT_USER\Software\MouseXbox";
        private const string Name = "ToggleButtons";

        public static int Load()
        {
            try
            {
                object raw = Registry.GetValue(Path, Name, null);
                if (raw is int value && Shortcut.Valid(value)) return value;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException) { }
            return Controller.L3;
        }

        public static bool Save(int buttons)
        {
            if (!Shortcut.Valid(buttons)) return false;
            try
            {
                Registry.SetValue(Path, Name, buttons, RegistryValueKind.DWord);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is SecurityException)
            {
                return false;
            }
        }
    }
}
