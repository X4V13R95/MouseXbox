using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using MouseXbox.Input;
using MouseXbox.Windows;

namespace MouseXbox
{
    internal static class Program
    {
        private static readonly string StatusPath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "MouseXbox.status.txt");
        private static readonly Gamepad Gamepad = new Gamepad();
        private static readonly Controller Controller = new Controller();
        private static readonly Stopwatch Clock = Stopwatch.StartNew();
        private static readonly Language Text = Language.Current();
        private static NotifyIcon tray;
        private static Icon activeIcon, pausedIcon;
        private static bool connected;

        [STAThread]
        private static void Main()
        {
            using (var mutex = new Mutex(true, @"Local\MouseXbox_7a29b3", out bool first))
            {
                if (!first) return;
                DesktopInput.SetProcessDPIAware();
                Application.EnableVisualStyles();
                var shortcut = new StartupShortcut(Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    Application.ExecutablePath);
                using (activeIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                using (var stream = typeof(Program).Assembly.GetManifestResourceStream("Pause.ico"))
                using (pausedIcon = new Icon(stream, SystemInformation.SmallIconSize))
                using (tray = new NotifyIcon())
                using (var menu = new TrayMenu(shortcut, Controller, Text, Application.Exit,
                    message => tray.ShowBalloonTip(3000, "MouseXbox", message, ToolTipIcon.Warning)))
                using (var timer = new System.Windows.Forms.Timer())
                {
                    Controller.Moved += DesktopInput.Move;
                    Controller.ButtonChanged += DesktopInput.SetButton;
                    Controller.KeyboardRequested += ToggleKeyboard;
                    Controller.PauseChanged += OnPauseChanged;
                    tray.ContextMenuStrip = menu;
                    tray.DoubleClick += delegate { Controller.TogglePause(); };
                    UpdateStatus();
                    tray.Visible = true;
                    timer.Interval = 500;
                    timer.Tick += Tick;
                    timer.Start();
                    try { Application.Run(); }
                    finally
                    {
                        timer.Stop();
                        Controller.Disconnect();
                        tray.Visible = false;
                        try { File.Delete(StatusPath); }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                }
            }
        }

        private static void Tick(object sender, EventArgs args)
        {
            bool available = Gamepad.Read(out GamepadState state);
            if (connected != available)
            {
                connected = available;
                if (!connected) Controller.Disconnect();
                ((System.Windows.Forms.Timer)sender).Interval = connected ? 10 : 500;
                UpdateStatus();
            }
            if (connected) Controller.Update(state, Clock.ElapsedMilliseconds);
        }

        private static void ToggleKeyboard()
        {
            if (!TouchKeyboard.TryToggle())
                tray.ShowBalloonTip(3000, "MouseXbox", Text.KeyboardError, ToolTipIcon.Warning);
        }

        private static void OnPauseChanged()
        {
            UpdateStatus();
            tray.ShowBalloonTip(1200, "MouseXbox", Controller.Paused ? Text.Paused : Text.Active, ToolTipIcon.Info);
        }

        private static void UpdateStatus()
        {
            string label = Controller.Paused ? Text.Paused : connected ? Text.Active : Text.Waiting;
            tray.Text = "MouseXbox - " + label + " (L3)";
            tray.Icon = Controller.Paused ? pausedIcon : activeIcon;
            try { File.WriteAllText(StatusPath, label + Environment.NewLine); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
