using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace AntigravityAura
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
    }

    public static class Win32Interop
    {
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const uint SWP_NOSIZE = 0x0001;
        public const uint SWP_NOMOVE = 0x0002;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public static readonly IntPtr HWND_TOP = new IntPtr(0);
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public static readonly IntPtr HWND_NOTOPMOST = new IntPtr(-2);

        public const uint GW_HWNDPREV = 3;
        public const int DWMWA_EXTENDED_FRAME_BOUNDS = 9;

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(
            IntPtr hWnd, IntPtr hWndInsertAfter,
            int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out RECT pvAttribute, int cbAttribute);

        public static long GetWindowLongPtr(IntPtr hWnd, int nIndex)
        {
            if (IntPtr.Size == 8)
                return GetWindowLongPtr64(hWnd, nIndex).ToInt64();
            return GetWindowLong32(hWnd, nIndex);
        }

        public static void SetWindowLongPtr(IntPtr hWnd, int nIndex, long newValue)
        {
            if (IntPtr.Size == 8)
                SetWindowLongPtr64(hWnd, nIndex, new IntPtr(newValue));
            else
                SetWindowLong32(hWnd, nIndex, (int)newValue);
        }

        public static void SetClickThrough(IntPtr hWnd, bool clickThrough)
        {
            if (hWnd == IntPtr.Zero) return;
            long exStyle = GetWindowLongPtr(hWnd, GWL_EXSTYLE);
            exStyle |= WS_EX_TOOLWINDOW | WS_EX_LAYERED;
            if (clickThrough)
            {
                exStyle |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE;
            }
            else
            {
                exStyle &= ~WS_EX_TRANSPARENT;
                exStyle &= ~WS_EX_NOACTIVATE;
            }
            SetWindowLongPtr(hWnd, GWL_EXSTYLE, exStyle);
        }

        public static bool GetExactWindowRect(IntPtr hWnd, out RECT rect)
        {
            if (DwmGetWindowAttribute(hWnd, DWMWA_EXTENDED_FRAME_BOUNDS, out rect, Marshal.SizeOf(typeof(RECT))) == 0)
            {
                if (rect.Width > 0 && rect.Height > 0)
                    return true;
            }
            return GetWindowRect(hWnd, out rect);
        }

        public static string GetWindowTitle(IntPtr hWnd)
        {
            int len = GetWindowTextLength(hWnd);
            if (len <= 0) return string.Empty;
            var sb = new StringBuilder(len + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        /// <summary>
        /// Finds the best matching Antigravity main window on the desktop.
        /// Ignores our own process windows.
        /// </summary>
        public static IntPtr FindAntigravityWindow(uint selfPid)
        {
            IntPtr bestMatch = IntPtr.Zero;
            int bestArea = 0;

            EnumWindows((hWnd, lParam) =>
            {
                if (!IsWindowVisible(hWnd)) return true;

                uint pid;
                GetWindowThreadProcessId(hWnd, out pid);
                if (pid == selfPid) return true;

                string title = GetWindowTitle(hWnd);
                string procName = string.Empty;
                try
                {
                    using (var p = Process.GetProcessById((int)pid))
                    {
                        procName = p.ProcessName ?? string.Empty;
                    }
                }
                catch { }

                bool matchesTitle = title.IndexOf("Antigravity", StringComparison.OrdinalIgnoreCase) >= 0;
                bool matchesProc = procName.IndexOf("antigravity", StringComparison.OrdinalIgnoreCase) >= 0;

                // Avoid matching Explorer folders or browser tabs named Antigravity unless no actual app is found
                bool isExplorer = procName.Equals("explorer", StringComparison.OrdinalIgnoreCase);

                if ((matchesProc || (matchesTitle && !isExplorer)))
                {
                    RECT r;
                    if (GetExactWindowRect(hWnd, out r))
                    {
                        int area = r.Width * r.Height;
                        if (r.Width >= 320 && r.Height >= 240 && area > bestArea)
                        {
                            bestArea = area;
                            bestMatch = hWnd;
                        }
                    }
                }
                return true;
            }, IntPtr.Zero);

            return bestMatch;
        }

        /// <summary>
        /// Places overlayHwnd immediately above targetHwnd in the Z-order,
        /// so windows in front of targetHwnd naturally cover the overlay too!
        /// </summary>
        public static void PlaceDirectlyAbove(IntPtr overlayHwnd, IntPtr targetHwnd)
        {
            if (overlayHwnd == IntPtr.Zero || targetHwnd == IntPtr.Zero) return;

            IntPtr prevHwnd = GetWindow(targetHwnd, GW_HWNDPREV);
            if (prevHwnd == overlayHwnd)
            {
                // Already directly above targetHwnd
                return;
            }

            if (prevHwnd == IntPtr.Zero)
            {
                SetWindowPos(overlayHwnd, HWND_TOP, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            }
            else
            {
                SetWindowPos(overlayHwnd, prevHwnd, 0, 0, 0, 0,
                    SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
            }
        }
    }
}
