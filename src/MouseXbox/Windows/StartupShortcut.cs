using System;
using System.IO;
using System.Runtime.InteropServices;

namespace MouseXbox.Windows
{
    internal sealed class StartupShortcut
    {
        private readonly string path;
        private readonly string executable;

        public StartupShortcut(string folder, string executable)
        {
            if (string.IsNullOrEmpty(folder)) throw new DirectoryNotFoundException();
            path = Path.Combine(folder, "MouseXbox.lnk");
            this.executable = Path.GetFullPath(executable);
        }

        public bool Enabled => File.Exists(path) && AccessLink(false);

        public void SetEnabled(bool enable)
        {
            if (File.Exists(path))
            {
                // Never overwrite or remove another program's shortcut.
                if (!AccessLink(false)) throw new IOException("Shortcut points to a different executable.");
                if (!enable) File.Delete(path);
            }
            else if (enable)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AccessLink(true);
            }
        }

        private bool AccessLink(bool create)
        {
            dynamic shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
            try
            {
                dynamic link = shell.CreateShortcut(path);
                try
                {
                    if (create)
                    {
                        link.TargetPath = executable;
                        link.WorkingDirectory = Path.GetDirectoryName(executable);
                        link.Description = "MouseXbox - " + Language.Current().Startup;
                        link.IconLocation = executable + ",0";
                        link.Save();
                    }
                    return string.Equals((string)link.TargetPath, executable, StringComparison.OrdinalIgnoreCase);
                }
                finally { Marshal.ReleaseComObject((object)link); }
            }
            finally { Marshal.ReleaseComObject((object)shell); }
        }
    }
}
