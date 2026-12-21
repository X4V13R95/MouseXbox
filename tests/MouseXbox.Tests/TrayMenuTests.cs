using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using MouseXbox.Input;
using MouseXbox.Windows;

namespace MouseXbox.Tests
{
    internal static class TrayMenuTests
    {
        private static void Assert(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException(scenario);
            Console.WriteLine("PASS " + scenario);
        }

        public static void Run()
        {
            string folder = Path.Combine(Path.GetTempPath(), "MouseXbox-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "MouseXbox.lnk");
            try
            {
                var shortcut = new StartupShortcut(folder, Application.ExecutablePath);
                var controller = new Controller();
                Assert(Language.All.Length == 40 &&
                    Language.All.Select(x => x.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() == 40 &&
                    Language.All.Select(x => x.Name).Distinct().Count() == 40, "40 unique display languages");
                Assert(Language.Find("it-CH").Code == "it-IT" && Language.Find("fr-CA").Code == "fr-FR" &&
                    Language.Find("es-MX").Code == "es-ES" && Language.Find("pt-BR").Code == "pt-BR" &&
                    Language.Find("zh-Hant").Code == "zh-TW" && Language.Find("zh-MO").Code == "zh-HK" &&
                    Language.Find("zh-Hans-SG").Code == "zh-CN" && Language.Find("sq-AL").Code == "sq-SQ" &&
                    Language.Find("sr-Latn-RS").Code == "sr-Latn-CS" && Language.Find("xx").Code == "en-US",
                    "Windows display language matching and fallback");
                foreach (var language in Language.All)
                {
                    if (Language.Find(language.Code) != language || language.Waiting.Length + 17 > 63)
                        throw new InvalidOperationException(language.Code);
                    using (var translated = new TrayMenu(shortcut, controller, language, () => { }, () => { },
                        message => { throw new InvalidOperationException(message); }))
                    {
                        translated.RefreshItems();
                        if (translated.Items[0].Text != language.ChangeCombo || translated.Items[1].Text != language.Startup || translated.Items[2].Text != language.Pause ||
                            translated.Items[3].Text != language.Exit ||
                            (translated.RightToLeft == RightToLeft.Yes) != language.IsRtl)
                            throw new InvalidOperationException(language.Code);
                        controller.TogglePause();
                        translated.RefreshItems();
                        if (translated.Items[2].Text != language.Resume)
                            throw new InvalidOperationException(language.Code);
                        controller.TogglePause();
                    }
                }
                Console.WriteLine("PASS all localized tray menus");
                bool exited = false;
                bool requested = false;
                using (var menu = new TrayMenu(shortcut, controller, Language.Find("en-US"), () => requested = true, () => exited = true,
                    message => { throw new InvalidOperationException(message); }))
                {
                    menu.RefreshItems();
                    var startup = (ToolStripMenuItem)menu.Items[1];
                    Assert(menu.Items.Count == 4 && menu.Items[0].Text == Language.Find("en-US").ChangeCombo && startup.Text == "Start with Windows" &&
                           menu.Items[2].Text == "Pause" && menu.Items[3].Text == "Exit", "tray menu order");
                    var handle = menu.Handle;
                    menu.Items[0].PerformClick();
                    Application.DoEvents();
                    Assert(requested, "first menu item starts shortcut capture");
                    Assert(!startup.Checked, "startup unchecked without a shortcut");
                    startup.PerformClick();
                    Assert(startup.Checked && File.Exists(path) && shortcut.Enabled, "enable startup");
                    menu.Items[2].PerformClick();
                    menu.RefreshItems();
                    Assert(controller.Paused && menu.Items[2].Text == "Resume" && startup.Checked, "pause");
                    menu.Items[2].PerformClick();
                    menu.Items[3].PerformClick();
                    Assert(!controller.Paused && exited && shortcut.Enabled, "resume and exit preserve startup");
                    startup.PerformClick();
                    Assert(!startup.Checked && !File.Exists(path), "disable startup");
                    shortcut.SetEnabled(true);
                    menu.RefreshItems();
                    Assert(startup.Checked, "detect an existing shortcut");
                    var other = new StartupShortcut(folder, Path.Combine(folder, "Other.exe"));
                    try { other.SetEnabled(false); }
                    catch (IOException) { }
                    Assert(!other.Enabled && shortcut.Enabled, "preserve unrelated shortcuts");
                }
            }
            finally
            {
                File.Delete(path);
                Directory.Delete(folder);
            }
        }
    }
}
