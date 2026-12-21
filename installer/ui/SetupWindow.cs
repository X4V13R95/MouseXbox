using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MouseXbox.Setup
{
    internal sealed class SetupSelection
    {
        public Language Language;
        public bool Desktop, Menu, Startup, Maintenance, Remove, Confirmed;
    }

    internal sealed class SetupWindow : Form
    {
        internal static readonly string AppPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs", "MouseXbox", "MouseXbox.exe");

        private readonly SetupSelection selection;
        private readonly Action ready;
        private readonly bool existing = File.Exists(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Startup), "MouseXbox.lnk"));
        private readonly ComboBox languages = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList, MaxDropDownItems = 12, IntegralHeight = false,
            DropDownHeight = 290
        };
        private readonly Label scope = new Label();
        private readonly Label languageLabel = new Label();
        private readonly Label shortcuts = new Label();
        private readonly CheckBox desktop = new CheckBox();
        private readonly CheckBox menu = new CheckBox();
        private readonly CheckBox startup = new CheckBox();
        private readonly CheckBox launch = new CheckBox();
        private readonly Button primary = new Button();
        private readonly Button cancel = new Button();
        private readonly Button remove = new Button();
        private readonly Label result = new Label { TextAlign = ContentAlignment.MiddleCenter };
        private readonly ProgressBar progress = new ProgressBar { Style = ProgressBarStyle.Marquee };
        private readonly float scale;
        private bool complete;

        public SetupWindow(SetupSelection selection, Action ready)
        {
            this.selection = selection;
            this.ready = ready;
            SuspendLayout();
            Text = "MouseXbox";
            Font = new Font("Segoe UI", 10);
            // Scale each bound once, including labels created before the MSI host shows the form.
            AutoScaleMode = AutoScaleMode.None;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            ForeColor = Color.FromArgb(22, 38, 53);
            using (var graphics = Graphics.FromHwnd(IntPtr.Zero)) scale = graphics.DpiX / 96f;
            ClientSize = new Size(Pixels(524), Pixels(427));
            languages.DropDownHeight = Pixels(290);
            using (var stream = typeof(SetupWindow).Assembly.GetManifestResourceStream("MouseXbox.ico"))
                Icon = new Icon(stream, new Size(64, 64));
            Place(new PictureBox { Image = Icon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom }, 25, 20, 56, 56);
            Place(new Label { Text = "MouseXbox", Font = new Font(Font.FontFamily, 17, FontStyle.Bold) },
                94, 15, 400, 36);
            scope.ForeColor = Color.FromArgb(65, 83, 96);
            Place(scope, 96, 52, 415, 30);
            Place(new Panel { BackColor = Color.Gainsboro }, 0, 94, 524, 1);
            languageLabel.TextAlign = ContentAlignment.MiddleLeft;
            Place(languageLabel, 28, 114, 160, 30);
            Place(languages, 195, 116, 299, 30);
            shortcuts.Font = new Font(Font, FontStyle.Bold);
            Place(shortcuts, 28, 172, 462, 26);
            Place(desktop, 30, 200, 465, 33);
            Place(menu, 30, 234, 465, 33);
            Place(startup, 30, 275, 465, 53);
            Place(result, 24, 155, 476, 80);
            result.Font = new Font(Font.FontFamily, 13, FontStyle.Bold);
            Place(progress, 70, 249, 384, 6);
            Place(launch, 36, 265, 455, 44);
            Place(new Panel { BackColor = Color.Gainsboro }, 0, 351, 524, 1);
            Place(primary, 199, 372, 145, 36);
            Place(cancel, 354, 372, 145, 36);
            Place(remove, 22, 372, 165, 36);
            primary.FlatStyle = FlatStyle.Flat;
            primary.FlatAppearance.BorderSize = 0;
            primary.BackColor = Color.FromArgb(0, 107, 81);
            primary.ForeColor = Color.White;
            primary.Click += delegate { if (complete) Close(); else Confirm(selection.Remove); };
            cancel.Click += delegate { Close(); };
            remove.Click += delegate { Confirm(true); };
            AcceptButton = primary;
            CancelButton = cancel;
            desktop.Checked = selection.Desktop;
            menu.Checked = selection.Menu;
            startup.Checked = selection.Startup;
            shortcuts.Visible = desktop.Visible = menu.Visible = startup.Visible = !selection.Maintenance;
            remove.Visible = selection.Maintenance && !selection.Remove;
            launch.Visible = progress.Visible = false;
            result.Visible = selection.Maintenance;
            languages.Items.AddRange(Language.All);
            languages.SelectedIndexChanged += delegate { Localize((Language)languages.SelectedItem); };
            languages.SelectedItem = selection.Language;
            ResumeLayout(true);
        }

        private int Pixels(int value) => (int)Math.Round(value * scale);

        private void Place(Control control, int x, int y, int width, int height)
        {
            control.SetBounds(Pixels(x), Pixels(y), Pixels(width), Pixels(height));
            Controls.Add(control);
        }

        private void Localize(Language language)
        {
            selection.Language = language;
            RightToLeft = language.IsRtl ? RightToLeft.Yes : RightToLeft.No;
            RightToLeftLayout = language.IsRtl;
            scope.Text = language.Account;
            languageLabel.Text = languages.AccessibleName = language.LanguageLabel;
            shortcuts.Text = language.Shortcuts;
            desktop.Text = language.Desktop;
            menu.Text = language.StartMenu;
            startup.Text = existing ? language.Replace : language.Startup;
            cancel.Text = language.Cancel;
            remove.Text = language.Remove;
            primary.Text = selection.Remove ? language.Remove : selection.Maintenance ? language.Repair : language.Install;
            launch.Text = language.Launch;
            result.Text = selection.Remove ? language.Remove + " MouseXbox" : language.Repair + " / " + language.Remove;
        }

        private void Confirm(bool uninstall)
        {
            if (selection.Confirmed) return;
            selection.Remove = uninstall;
            selection.Confirmed = true;
            selection.Desktop = desktop.Checked;
            selection.Menu = menu.Checked;
            selection.Startup = startup.Checked;
            languages.Visible = languageLabel.Visible = shortcuts.Visible = false;
            desktop.Visible = menu.Visible = startup.Visible = false;
            primary.Visible = remove.Visible = cancel.Visible = false;
            result.Text = (uninstall ? remove.Text : primary.Text) + "…";
            result.Visible = progress.Visible = true;
            UseWaitCursor = true;
            ready();
        }

        internal void Complete(bool success)
        {
            complete = true;
            UseWaitCursor = false;
            progress.Visible = false;
            result.Text = success ? selection.Language.Done : selection.Language.Failed;
            launch.Visible = success && !selection.Remove;
            primary.Text = selection.Language.Finish;
            primary.Left = cancel.Left;
            primary.Visible = true;
            primary.Focus();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (selection.Confirmed && !complete && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            if (!selection.Confirmed) ready();
            if (complete && launch.Visible && launch.Checked && File.Exists(AppPath))
                Process.Start(AppPath);
            base.OnFormClosed(e);
        }
    }
}
