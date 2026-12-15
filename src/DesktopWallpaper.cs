using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace JuleHygge
{
    static class DesktopWallpaper
    {
        const int Style = -16, ExtendedStyle = -20;
        const int Child = 0x40000000, Popup = unchecked((int)0x80000000);
        const int Layered = 0x80000, NoRedirectionBitmap = 0x200000;
        const int ToolWindow = 0x80, NoActivate = 0x08000000;
        const int PreviousWindow = 3;
        const uint KeepSizeAndPosition = 0x0001 | 0x0002, NoActivatePosition = 0x0010, ShowWindow = 0x0040;
        const uint PositionWithoutActivation = 0x10 | 0x20;

        delegate bool WindowCallback(IntPtr window, IntPtr data);
        [StructLayout(LayoutKind.Sequential)]
        struct NativePoint { public int X, Y; }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindow(string type, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string type, string title);
        [DllImport("user32.dll")] static extern bool EnumWindows(WindowCallback callback, IntPtr data);
        [DllImport("user32.dll")] static extern IntPtr SetParent(IntPtr window, IntPtr parent);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr window, int command);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] static extern IntPtr GetParent(IntPtr window);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] static extern int GetWindowLong(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] static extern int SetWindowLong(IntPtr window, int index, int value);
        [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr window, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] static extern IntPtr SendMessageTimeout(IntPtr window, uint message, IntPtr wParam, IntPtr lParam, uint flags, uint timeout, out IntPtr result);

        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr window, ref NativePoint point);

        // A slideshow transition can raise Explorer's wallpaper WorkerW above
        // the market without changing either its parent or its visibility flag.
        // Repair only the Z order so the animation and cached frames survive.
        internal static bool EnsureAttached(ChristmasMarket market)
        {
            if (market.IsDisposed || !market.IsHandleCreated) return false;
            IntPtr handle = market.Handle;
            IntPtr parent = GetParent(handle);
            if (parent == IntPtr.Zero || !IsWindowVisible(parent)) return false;

            IntPtr after = IntPtr.Zero;
            if (parent == FindWindow("Progman", null))
            {
                after = FindWindowEx(parent, IntPtr.Zero, "SHELLDLL_DefView", null);
                if (after == IntPtr.Zero) return false;
            }
            if (IsWindowVisible(handle) && GetWindow(handle, PreviousWindow) == after) return true;
            return SetWindowPos(handle, after, 0, 0, 0, 0,
                KeepSizeAndPosition | NoActivatePosition | ShowWindow);
        }

        internal static bool Attach(ChristmasMarket market)
        {
            IntPtr progman = FindWindow("Progman", null);
            if (progman == IntPtr.Zero) return false;

            IntPtr ignored;
            // Explorer creates a wallpaper layer when asked to prepare the desktop for composition.
            SendMessageTimeout(progman, 0x052C, new IntPtr(0xD), new IntPtr(1), 2, 1000, out ignored);

            IntPtr icons = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            bool raised = icons != IntPtr.Zero && (GetWindowLong(progman, ExtendedStyle) & NoRedirectionBitmap) != 0;
            IntPtr parent = IntPtr.Zero;
            // The raised desktop requires a layered child immediately below the icon view.
            if (raised) parent = progman;
            else
            {
                EnumWindows(delegate(IntPtr window, IntPtr data)
                {
                    if (FindWindowEx(window, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true;
                    IntPtr candidate = window;
                    do { candidate = FindWindowEx(IntPtr.Zero, candidate, "WorkerW", null); }
                    while (candidate != IntPtr.Zero && !IsWindowVisible(candidate));
                    parent = candidate;
                    return parent == IntPtr.Zero;
                }, IntPtr.Zero);
            }
            if (parent == IntPtr.Zero) return false;

            IntPtr handle = market.Handle;
            SetWindowLong(handle, Style, (GetWindowLong(handle, Style) & ~Popup) | Child);
            int extended = GetWindowLong(handle, ExtendedStyle) | ToolWindow | NoActivate;
            SetWindowLong(handle, ExtendedStyle, raised ? extended | Layered : extended);
            SetParent(handle, parent);
            if (GetParent(handle) != parent) return false;
            if (raised && !SetLayeredWindowAttributes(handle, 0, 255, 2)) return false;

            Rectangle screen = Screen.PrimaryScreen.Bounds;
            var origin = new NativePoint { X = screen.X, Y = screen.Y };
            if (!ScreenToClient(parent, ref origin)) return false;
            if (!SetWindowPos(handle, raised ? icons : IntPtr.Zero, origin.X, origin.Y, screen.Width, screen.Height, PositionWithoutActivation))
                return false;
            return true;
        }

    }
}
