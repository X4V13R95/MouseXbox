using System;
using System.Runtime.InteropServices;

namespace MouseXbox.Windows
{
    internal static class TouchKeyboard
    {
        [ComImport, Guid("4CE576FA-83DC-4F88-951C-9D0782B4E376")]
        private class UIHostNoLaunch { }

        [ComImport, Guid("37C994E7-432B-4834-A2F7-DCE1F13B834B")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface ITipInvocation
        {
            void Toggle(IntPtr window);
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetDesktopWindow();

        // Let Windows track visibility even if the user dismisses the keyboard manually.
        internal static bool TryToggle()
        {
            object host = null;
            try
            {
                host = new UIHostNoLaunch();
                ((ITipInvocation)host).Toggle(GetDesktopWindow());
                return true;
            }
            catch (COMException) { return false; }
            catch (InvalidCastException) { return false; }
            finally
            {
                if (host != null) Marshal.ReleaseComObject(host);
            }
        }
    }
}
