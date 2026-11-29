// Helpers for taking the Store screenshots on one screen of a real desktop: the wallpaper of that screen alone
// (IDesktopWallpaper), the desktop icons hidden and shown again, windows moved off the screen and back, and the
// screen's picture. Nothing here changes which screen is the main one.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

public static class Desk
{
    [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDesktopWallpaper
    {
        void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID, [MarshalAs(UnmanagedType.LPWStr)] string wallpaper);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string monitorID);
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint monitorIndex);
        uint GetMonitorDevicePathCount();
        void GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string monitorID, out RECT displayRect);
        void SetBackgroundColor(uint color);
        uint GetBackgroundColor();
        void SetPosition(int position);
        int GetPosition();
        void SetSlideshow(IShellItemArray items);
        IShellItemArray GetSlideshow();
        void SetSlideshowOptions(int options, uint slideshowTick);
        void GetSlideshowOptions(out int options, out uint slideshowTick);
        void AdvanceSlideshow([MarshalAs(UnmanagedType.LPWStr)] string monitorID, int direction);
        int GetStatus();
        void Enable(bool enable);
    }
    [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] class DesktopWallpaperClass { }

    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
    public delegate bool Proc(IntPtr h, IntPtr p);
    [DllImport("user32.dll")] static extern bool EnumWindows(Proc p, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetProcessDpiAwarenessContext(IntPtr v);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
    [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);

    static string Class(IntPtr h) { var sb = new StringBuilder(200); GetClassName(h, sb, 200); return sb.ToString(); }
    public static string Title(IntPtr h) { var sb = new StringBuilder(300); GetWindowText(h, sb, 300); return sb.ToString(); }

    // ---- wallpaper, one screen at a time
    // The id of the screen whose rectangle starts at (x, y), and what the wallpaper set-up is (for putting it back).
    public static string MonitorAt(int x, int y)
    {
        var dw = (IDesktopWallpaper)new DesktopWallpaperClass();
        uint n = dw.GetMonitorDevicePathCount();
        for (uint i = 0; i < n; i++)
        {
            string id = dw.GetMonitorDevicePathAt(i);
            RECT r;
            try { dw.GetMonitorRECT(id, out r); } catch { continue; }
            if (r.L == x && r.T == y) return id;
        }
        return null;
    }
    public static string GetWallpaper(string monitor) { return ((IDesktopWallpaper)new DesktopWallpaperClass()).GetWallpaper(monitor); }
    public static void SetWallpaper(string monitor, string file) { ((IDesktopWallpaper)new DesktopWallpaperClass()).SetWallpaper(monitor, file); }
    public static int Position() { return ((IDesktopWallpaper)new DesktopWallpaperClass()).GetPosition(); }

    // ---- the slideshow, if the wallpaper is one: its folders and options, read so it can be set up again
    [ComImport, Guid("b63ea76d-1f85-456f-a19c-48159efa858b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemArray
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppvOut);
        void GetPropertyStore(int flags, ref Guid riid, out IntPtr ppv);
        void GetPropertyDescriptionList(IntPtr keyType, ref Guid riid, out IntPtr ppv);
        void GetAttributes(int attribFlags, uint sfgaoMask, out uint psfgaoAttribs);
        void GetCount(out uint count);
        void GetItemAt(uint index, out IShellItem item);
        void EnumItems(out IntPtr ppenumShellItems);
    }
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        void BindToHandler(IntPtr pbc, ref Guid bhid, ref Guid riid, out IntPtr ppv);
        void GetParent(out IShellItem ppsi);
        void GetDisplayName(uint sigdnName, [MarshalAs(UnmanagedType.LPWStr)] out string name);
        void GetAttributes(uint sfgaoMask, out uint psfgaoAttribs);
        void Compare(IShellItem psi, uint hint, out int piOrder);
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
    static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, out IShellItem item);
    [DllImport("shell32.dll", PreserveSig = false)]
    static extern void SHCreateShellItemArrayFromShellItem(IShellItem item, ref Guid riid, out IShellItemArray array);

    public static string[] SlideshowFolders()
    {
        var list = new List<string>();
        try
        {
            var items = ((IDesktopWallpaper)new DesktopWallpaperClass()).GetSlideshow();
            uint n; items.GetCount(out n);
            for (uint i = 0; i < n; i++)
            {
                IShellItem it; items.GetItemAt(i, out it);
                string path; it.GetDisplayName(0x80058000, out path);   // SIGDN_FILESYSPATH
                list.Add(path);
            }
        }
        catch { }
        return list.ToArray();
    }
    public static string SlideshowOptions()
    {
        int options; uint tick;
        ((IDesktopWallpaper)new DesktopWallpaperClass()).GetSlideshowOptions(out options, out tick);
        return options + "," + tick;
    }
    // Sets the slideshow up again from one folder and the options read before.
    public static void RestoreSlideshow(string folder, int options, uint tick)
    {
        var dw = (IDesktopWallpaper)new DesktopWallpaperClass();
        Guid itemId = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), arrayId = new Guid("b63ea76d-1f85-456f-a19c-48159efa858b");
        IShellItem item; SHCreateItemFromParsingName(folder, IntPtr.Zero, ref itemId, out item);
        IShellItemArray array; SHCreateShellItemArrayFromShellItem(item, ref arrayId, out array);
        dw.SetSlideshow(array);
        dw.SetSlideshowOptions(options, tick);
    }
    public static int SlideshowStatus() { try { return ((IDesktopWallpaper)new DesktopWallpaperClass()).GetStatus(); } catch { return -1; } }

    // ---- the desktop icons: the list view that holds them, hidden and shown (nothing is changed in Explorer's settings)
    static IntPtr IconList()
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, p) =>
        {
            string c = Class(h);
            if (c != "Progman" && c != "WorkerW") return true;
            IntPtr view = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (view == IntPtr.Zero) return true;
            found = FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
            return found == IntPtr.Zero;
        }, IntPtr.Zero);
        return found;
    }
    public static bool IconsShown() { IntPtr l = IconList(); return l != IntPtr.Zero && IsWindowVisible(l); }
    public static bool ShowIcons(bool show) { IntPtr l = IconList(); if (l == IntPtr.Zero) return false; ShowWindow(l, show ? 8 : 0); return true; }   // SW_SHOWNA / SW_HIDE

    // ---- other programs' windows on a screen: moved to another screen by `dx`, and back by the same list
    public sealed class Moved { public IntPtr Handle; public int X, Y; public string Program; }

    public static List<Moved> MoveAway(int left, int top, int right, int bottom, int dx, uint[] keepPids)
    {
        var moved = new List<Moved>();
        EnumWindows((h, p) =>
        {
            if (!IsWindowVisible(h) || IsIconic(h)) return true;
            int cloaked = 0; DwmGetWindowAttribute(h, 14, out cloaked, 4);
            if (cloaked != 0) return true;
            if ((GetWindowLong(h, -20) & 0x80) != 0) return true;          // tool windows: taskbars, overlays
            string c = Class(h);
            if (c == "Progman" || c == "WorkerW" || c.StartsWith("Shell_")) return true;
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (Array.IndexOf(keepPids, pid) >= 0) return true;
            RECT r; GetWindowRect(h, out r);
            if (r.R - r.L < 60 || r.B - r.T < 30) return true;
            int cx = (r.L + r.R) / 2, cy = (r.T + r.B) / 2;
            // (at least 40 pixels of it on the screen: a maximized window on the next screen reaches 8 pixels in)
            bool touches = Math.Min(r.R, right) - Math.Max(r.L, left) >= 40 && Math.Min(r.B, bottom) - Math.Max(r.T, top) >= 40;
            if (!touches) return true;
            string name = "";
            try { name = System.Diagnostics.Process.GetProcessById((int)pid).ProcessName; } catch { }
            moved.Add(new Moved { Handle = h, X = r.L, Y = r.T, Program = name });
            SetWindowPos(h, IntPtr.Zero, r.L + dx, r.T, 0, 0, 0x0001 | 0x0004 | 0x0010);   // NOSIZE, NOZORDER, NOACTIVATE
            return true;
        }, IntPtr.Zero);
        return moved;
    }
    public static void MoveTo(long handle, int x, int y) { SetWindowPos((IntPtr)handle, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0004 | 0x0010); }
    public static void MoveBack(List<Moved> moved)
    {
        foreach (var m in moved) SetWindowPos(m.Handle, IntPtr.Zero, m.X, m.Y, 0, 0, 0x0001 | 0x0004 | 0x0010);
    }

    // ---- a real Windows Terminal window for the pictures: which ones there are (to find the new one), its size,
    // and closing it again
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

    public static List<IntPtr> WindowsOfClass(string cls)
    {
        var all = new List<IntPtr>();
        EnumWindows((h, p) => { if (IsWindowVisible(h) && Class(h) == cls) all.Add(h); return true; }, IntPtr.Zero);
        return all;
    }
    public static int[] RectOf(IntPtr h) { RECT r; GetWindowRect(h, out r); return new[] { r.L, r.T, r.R - r.L, r.B - r.T }; }
    public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }   // WM_CLOSE

    // A window put at a place on the screen without taking the focus (above the other windows, not topmost).
    public static void Place(IntPtr h, int x, int y)
    {
        SetWindowPos(h, IntPtr.Zero, x, y, 0, 0, 0x0001 | 0x0010);   // NOSIZE, NOACTIVATE (z-order: top)
    }

    // The settings window of the app (its title ends in ": <Settings>" after the app's name).
    public static IntPtr FindByProcess(uint pid, string titlePart)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((h, p) =>
        {
            uint owner; GetWindowThreadProcessId(h, out owner);
            if (owner == pid && IsWindowVisible(h) && Title(h).Contains(titlePart)) { found = h; return false; }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    // ---- the screen's picture
    public static void Capture(int x, int y, int w, int h, string file)
    {
        using (var bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb))
        {
            using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(x, y, 0, 0, new Size(w, h), CopyPixelOperation.SourceCopy);
            bmp.Save(file, ImageFormat.Png);
        }
    }
}
