using System;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Drawing;
using System.Text;
using System.Diagnostics;

namespace SlideTimer {
    // Office's public COM interface contracts, declared here to avoid requiring PIAs.
    [ComVisible(true), ComImport, Guid("B65AD801-ABAF-11D0-BB8B-00A0C90F2744"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IOfficeAddIn {
        [DispId(1)] void OnConnection([In, MarshalAs(UnmanagedType.IDispatch)] object application, int connectMode, [In, MarshalAs(UnmanagedType.IDispatch)] object addIn, [In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType=VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(2)] void OnDisconnection(int disconnectMode, [In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType=VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(3)] void OnAddInsUpdate([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType=VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(4)] void OnStartupComplete([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType=VarEnum.VT_VARIANT)] ref Array custom);
        [DispId(5)] void OnBeginShutdown([In, MarshalAs(UnmanagedType.SafeArray, SafeArraySubType=VarEnum.VT_VARIANT)] ref Array custom);
    }
    [ComVisible(true), ComImport, Guid("000C0396-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsDual)]
    public interface IRibbonExtensibility {
        [DispId(1)]
        [return: MarshalAs(UnmanagedType.BStr)]
        string GetCustomUI([In, MarshalAs(UnmanagedType.BStr)] string ribbonID);
    }
    [ComVisible(true), Guid("F01891EA-4006-4C82-A5CF-930D5C74E83E"), InterfaceType(ComInterfaceType.InterfaceIsIDispatch)]
    public interface IRibbonCallbacks {
        [DispId(1)] void Configure([MarshalAs(UnmanagedType.IDispatch)] object control);
        [DispId(2)] void StartShow([MarshalAs(UnmanagedType.IDispatch)] object control);
        [DispId(3)] void Clear([MarshalAs(UnmanagedType.IDispatch)] object control);
        [DispId(5)] [return: MarshalAs(UnmanagedType.IDispatch)] object TimerImage([MarshalAs(UnmanagedType.IDispatch)] object control);
        [DispId(4)] void About([MarshalAs(UnmanagedType.IDispatch)] object control);
    }
    internal static class Native {
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int X,Y; }
        internal delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
        [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll")] static extern bool EnumChildWindows(IntPtr hwnd, EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr hwnd, StringBuilder b, int cap);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr hwnd);
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr hwnd, ref POINT point);
        [DllImport("user32.dll")] internal static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
        internal static readonly uint CurrentPid = (uint)Process.GetCurrentProcess().Id;
        internal static bool IsOfficeForeground() { uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid); return pid == CurrentPid; }
        internal static Rectangle ClientBounds(IntPtr hwnd) {
            RECT r; POINT p = new POINT();
            if (hwnd == IntPtr.Zero || !IsWindowVisible(hwnd) || IsIconic(hwnd) || !GetClientRect(hwnd,out r) || !ClientToScreen(hwnd, ref p)) return Rectangle.Empty;
            return new Rectangle(p.X,p.Y,r.Right-r.Left,r.Bottom-r.Top);
        }
        internal static IntPtr FindShowWindow() {
            // ScreenClass is the audience slideshow canvas on desktop PowerPoint.
            // Do not use arbitrary desktop windows as a fallback.
            IntPtr best = IntPtr.Zero; long area = 0;
            EnumProc candidate = delegate(IntPtr h, IntPtr unused) {
                uint pid; GetWindowThreadProcessId(h, out pid); if (pid != CurrentPid || !IsWindowVisible(h)) return true;
                StringBuilder b = new StringBuilder(128); GetClassName(h,b,b.Capacity);
                if (!String.Equals(b.ToString(),"screenClass",StringComparison.OrdinalIgnoreCase)) return true;
                Rectangle r = ClientBounds(h); long a = (long)r.Width*r.Height;
                if (a > area) { area = a; best = h; } return true;
            };
            EnumWindows(delegate(IntPtr h, IntPtr unused) {
                uint pid; GetWindowThreadProcessId(h,out pid); if(pid != CurrentPid || !IsWindowVisible(h)) return true;
                candidate(h,IntPtr.Zero); EnumChildWindows(h,candidate,IntPtr.Zero); return true;
            },IntPtr.Zero);
            return best;
        }
        internal static Rectangle FitSlide(Rectangle r, double aspect) {
            if (r.Width < 1 || r.Height < 1 || aspect <= 0) return Rectangle.Empty;
            int w = r.Width, h = r.Height;
            if (w/(double)h > aspect) w = (int)Math.Round(h*aspect); else h = (int)Math.Round(w/aspect);
            return new Rectangle(r.X+(r.Width-w)/2,r.Y+(r.Height-h)/2,w,h);
        }
    }
}

