using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using MouseXbox.Input;

namespace MouseXbox.Windows
{
    internal sealed class TrayMenu : ContextMenuStrip
    {
        private readonly ToolStripMenuItem startup = new ToolStripMenuItem();
        private readonly ToolStripMenuItem pause = new ToolStripMenuItem();
        private readonly Language language;
        private readonly StartupShortcut shortcut;
        private readonly Controller controller;
        private readonly Action<string> reportError;

        public TrayMenu(StartupShortcut shortcut, Controller controller, Language language, Action changeShortcut,
            Action exit, Action<string> reportError)
        {
            this.shortcut = shortcut;
            this.controller = controller;
            this.reportError = reportError;
            this.language = language;
            RightToLeft = language.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            startup.Text = language.Startup;
            pause.Text = language.Pause;
            startup.Click += delegate { SyncStartup(true); };
            pause.Click += delegate { controller.TogglePause(); };
            Items.Add(language.ChangeCombo, null, delegate { BeginInvoke(changeShortcut); });
            Items.Add(startup);
            Items.Add(pause);
            Items.Add(language.Exit, null, delegate { exit(); });
        }

        protected override void OnOpening(CancelEventArgs e)
        {
            RefreshItems();
            base.OnOpening(e);
        }

        internal void RefreshItems()
        {
            pause.Text = controller.Paused ? language.Resume : language.Pause;
            SyncStartup(false);
        }

        private void SyncStartup(bool change)
        {
            try
            {
                if (change) shortcut.SetEnabled(!startup.Checked);
                startup.Checked = shortcut.Enabled;
                startup.Enabled = true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                                       ex is COMException || ex is TypeLoadException)
            {
                if (!change) startup.Enabled = false;
                reportError(language.StartupError);
            }
        }
    }
}
