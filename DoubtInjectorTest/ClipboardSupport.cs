using System.Runtime.InteropServices;

namespace DoubtInjectorTest
{
    internal static class ClipboardSupport
    {
        const uint CF_TEXT = 1;        // ANSI text
        const uint CF_UNICODETEXT = 13; // Unicode text (better!)

        [DllImport("user32.dll")]
        static extern bool OpenClipboard(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool EmptyClipboard();

        [DllImport("user32.dll")]
        static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

        [DllImport("user32.dll")]
        static extern bool CloseClipboard();

        [DllImport("kernel32.dll")]
        static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

        const uint GMEM_MOVEABLE = 0x0002;
        const uint GMEM_ZEROINIT = 0x0040;

        public static void SetClipboardText(string text)
        {
            OpenClipboard(IntPtr.Zero); // NULL = current window
            EmptyClipboard();

            var hGlobal = GlobalAlloc(GMEM_MOVEABLE | GMEM_ZEROINIT,
                                     (UIntPtr)((text.Length + 1) * 2));

            // Marshal string to global memory
            var target = Marshal.StringToHGlobalUni(text);

            SetClipboardData(CF_UNICODETEXT, target);
            CloseClipboard();
        }
    }
}
