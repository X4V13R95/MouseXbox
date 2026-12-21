using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using WixToolset.Dtf.WindowsInstaller;

namespace MouseXbox.Setup
{
    public sealed class SetupUI : IEmbeddedUI
    {
        private SetupWindow window;
        private Thread thread;
        private bool failed;
        private bool uninstall;

        public bool Initialize(Session session, string resourcePath, ref InstallUIOptions level)
        {
            if (((int)level & 7) != (int)InstallUIOptions.Full) return false;
            bool installed = !string.IsNullOrEmpty(session["Installed"]);
            uninstall = session["REMOVE"] == "ALL";
            var selection = new SetupSelection
            {
                Language = string.IsNullOrEmpty(session["MOUSEXBOX_LANGUAGE"])
                    ? Language.Current() : Language.Find(session["MOUSEXBOX_LANGUAGE"]),
                Desktop = session["DESKTOP_SHORTCUT"] == "1",
                Menu = session["START_MENU_SHORTCUT"] != "0",
                Startup = session["START_WITH_WINDOWS"] == "1",
                Maintenance = installed || uninstall,
                Remove = uninstall
            };

            // Only Initialize may access the MSI session. Keep the form responsive on its own STA.
            using (var ready = new ManualResetEvent(false))
            {
                thread = new Thread(() =>
                {
                    Application.EnableVisualStyles();
                    using (window = new SetupWindow(selection, () => ready.Set()))
                        Application.Run(window);
                });
                thread.SetApartmentState(ApartmentState.STA);
                thread.Start();
                ready.WaitOne();
            }
            if (!selection.Confirmed)
            {
                thread.Join();
                throw new InstallCanceledException();
            }
            uninstall = selection.Remove;
            session["MOUSEXBOX_LANGUAGE"] = selection.Language.Code;
            if (uninstall) session["REMOVE"] = "ALL";
            else if (installed)
            {
                session["REINSTALL"] = "ALL";
                session["REINSTALLMODE"] = "omus";
            }
            else
            {
                session["DESKTOP_SHORTCUT"] = selection.Desktop ? "1" : "0";
                session["START_MENU_SHORTCUT"] = selection.Menu ? "1" : "0";
                session["START_WITH_WINDOWS"] = selection.Startup ? "1" : "0";
            }
            level = InstallUIOptions.Silent | InstallUIOptions.UacOnly;
            return true;
        }

        public MessageResult ProcessMessage(InstallMessage type, Record record, MessageButtons buttons,
            MessageIcon icon, MessageDefaultButton defaultButton)
        {
            if (type == InstallMessage.Error || type == InstallMessage.FatalExit ||
                type == InstallMessage.OutOfDiskSpace) failed = true;
            if (type == InstallMessage.FilesInUse || type == InstallMessage.RMFilesInUse)
                return MessageResult.Cancel;
            return MessageResult.None;
        }

        public void Shutdown()
        {
            if (window == null || window.IsDisposed) return;
            bool present = File.Exists(SetupWindow.AppPath);
            window.BeginInvoke(new Action(() => window.Complete(!failed && present != uninstall)));
            thread.Join();
        }
    }
}
