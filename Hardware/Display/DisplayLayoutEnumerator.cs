/*
  Multi-monitor topology probe via EnumDisplayMonitors + GetMonitorInfoEx.
  Returns, for every physical monitor attached to the desktop, its position
  inside the virtual desktop coordinate space, its bounds and work area,
  primary-monitor flag, and the corresponding \\.\DISPLAYn device name.
  Mirrors what AIDA64 calls the "Desktop topology" section.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VMViewer.Hardware.Display {

  public class MonitorLayoutInfo {
    public string DeviceName { get; set; }
    public int Left { get; set; }
    public int Top { get; set; }
    public int Right { get; set; }
    public int Bottom { get; set; }
    public int WorkLeft { get; set; }
    public int WorkTop { get; set; }
    public int WorkRight { get; set; }
    public int WorkBottom { get; set; }
    public bool IsPrimary { get; set; }
    public int Width { get { return Right - Left; } }
    public int Height { get { return Bottom - Top; } }
  }

  public static class DisplayLayoutEnumerator {

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT {
      public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct MONITORINFOEX {
      public int cbSize;
      public RECT rcMonitor;
      public RECT rcWork;
      public uint dwFlags;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
      public string szDevice;
    }

    private const uint MONITORINFOF_PRIMARY = 1;

    [DllImport("user32.dll")]
    private static extern bool EnumDisplayMonitors(IntPtr hdc, IntPtr lprcClip,
      MonitorEnumDelegate lpfnEnum, IntPtr dwData);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFOEX info);

    private delegate bool MonitorEnumDelegate(IntPtr hMonitor, IntPtr hdc,
      ref RECT lprcMonitor, IntPtr dwData);

    public static IList<MonitorLayoutInfo> Enumerate() {
      var list = new List<MonitorLayoutInfo>();
      try {
        MonitorEnumDelegate cb = (IntPtr hMon, IntPtr hdc, ref RECT rc, IntPtr data) => {
          MONITORINFOEX info = new MONITORINFOEX();
          info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
          if (GetMonitorInfo(hMon, ref info)) {
            list.Add(new MonitorLayoutInfo {
              DeviceName = info.szDevice,
              Left = info.rcMonitor.Left,
              Top = info.rcMonitor.Top,
              Right = info.rcMonitor.Right,
              Bottom = info.rcMonitor.Bottom,
              WorkLeft = info.rcWork.Left,
              WorkTop = info.rcWork.Top,
              WorkRight = info.rcWork.Right,
              WorkBottom = info.rcWork.Bottom,
              IsPrimary = (info.dwFlags & MONITORINFOF_PRIMARY) != 0
            });
          }
          return true;
        };
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, cb, IntPtr.Zero);
      } catch {
        // user32 missing on non-Windows host — return empty.
      }
      return list;
    }
  }
}
