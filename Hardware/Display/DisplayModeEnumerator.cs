/*
  Display mode enumerator via Win32 EnumDisplaySettingsEx + EnumDisplayDevices.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace VMViewer.Hardware.Display {

  public struct DisplayMode : IEquatable<DisplayMode> {
    public int Width { get; set; }
    public int Height { get; set; }
    public int BitsPerPixel { get; set; }
    public int RefreshRate { get; set; }

    public bool Equals(DisplayMode other) {
      return Width == other.Width && Height == other.Height &&
             BitsPerPixel == other.BitsPerPixel && RefreshRate == other.RefreshRate;
    }

    public override bool Equals(object obj) {
      return obj is DisplayMode other && Equals(other);
    }

    public override int GetHashCode() {
      unchecked {
        int hash = 17;
        hash = hash * 31 + Width;
        hash = hash * 31 + Height;
        hash = hash * 31 + BitsPerPixel;
        hash = hash * 31 + RefreshRate;
        return hash;
      }
    }
  }

  public struct DisplayDeviceDescriptor {
    public string DeviceName { get; set; }
    public string DeviceString { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsAttachedToDesktop { get; set; }
    public DisplayMode CurrentMode { get; set; }
    public IList<DisplayMode> SupportedModes { get; set; }
  }

  public static class DisplayModeEnumerator {

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct DISPLAY_DEVICE {
      public int cb;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
      public string DeviceName;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
      public string DeviceString;
      public int StateFlags;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
      public string DeviceID;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
      public string DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct DEVMODE {
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
      public string dmDeviceName;
      public short dmSpecVersion;
      public short dmDriverVersion;
      public short dmSize;
      public short dmDriverExtra;
      public int dmFields;
      public int dmPositionX;
      public int dmPositionY;
      public int dmDisplayOrientation;
      public int dmDisplayFixedOutput;
      public short dmColor;
      public short dmDuplex;
      public short dmYResolution;
      public short dmTTOption;
      public short dmCollate;
      [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
      public string dmFormName;
      public short dmLogPixels;
      public int dmBitsPerPel;
      public int dmPelsWidth;
      public int dmPelsHeight;
      public int dmDisplayFlags;
      public int dmDisplayFrequency;
      public int dmICMMethod;
      public int dmICMIntent;
      public int dmMediaType;
      public int dmDitherType;
      public int dmReserved1;
      public int dmReserved2;
      public int dmPanningWidth;
      public int dmPanningHeight;
    }

    private const int ENUM_CURRENT_SETTINGS = -1;
    private const int DISPLAY_DEVICE_ATTACHED_TO_DESKTOP = 0x00000001;
    private const int DISPLAY_DEVICE_PRIMARY_DEVICE = 0x00000004;

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool EnumDisplayDevices(string lpDevice, uint iDevNum,
      ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    private static extern bool EnumDisplaySettings(string deviceName, int modeNum,
      ref DEVMODE devMode);

    public static IList<DisplayDeviceDescriptor> EnumerateDevices() {
      var result = new List<DisplayDeviceDescriptor>();

      try {
        DISPLAY_DEVICE adapter = new DISPLAY_DEVICE();
        adapter.cb = Marshal.SizeOf(adapter);

        for (uint i = 0; EnumDisplayDevices(null, i, ref adapter, 0); i++) {
          // Skip mirroring/pseudo adapters by checking real display monitors
          if ((adapter.StateFlags & DISPLAY_DEVICE_ATTACHED_TO_DESKTOP) == 0) {
            adapter.cb = Marshal.SizeOf(adapter);
            continue;
          }

          var descriptor = new DisplayDeviceDescriptor {
            DeviceName = adapter.DeviceName,
            DeviceString = adapter.DeviceString,
            IsPrimary = (adapter.StateFlags & DISPLAY_DEVICE_PRIMARY_DEVICE) != 0,
            IsAttachedToDesktop = true,
            CurrentMode = QueryCurrentMode(adapter.DeviceName),
            SupportedModes = QuerySupportedModes(adapter.DeviceName)
          };

          result.Add(descriptor);
          adapter.cb = Marshal.SizeOf(adapter);
        }
      } catch {
        // user32 unavailable (e.g. under tests/services). Return empty list.
      }

      return result;
    }

    private static DisplayMode QueryCurrentMode(string deviceName) {
      DEVMODE dm = new DEVMODE();
      dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));
      if (EnumDisplaySettings(deviceName, ENUM_CURRENT_SETTINGS, ref dm)) {
        return new DisplayMode {
          Width = dm.dmPelsWidth,
          Height = dm.dmPelsHeight,
          BitsPerPixel = dm.dmBitsPerPel,
          RefreshRate = dm.dmDisplayFrequency
        };
      }
      return default(DisplayMode);
    }

    private static IList<DisplayMode> QuerySupportedModes(string deviceName) {
      var modes = new HashSet<DisplayMode>();
      DEVMODE dm = new DEVMODE();
      dm.dmSize = (short)Marshal.SizeOf(typeof(DEVMODE));

      for (int i = 0; EnumDisplaySettings(deviceName, i, ref dm); i++) {
        modes.Add(new DisplayMode {
          Width = dm.dmPelsWidth,
          Height = dm.dmPelsHeight,
          BitsPerPixel = dm.dmBitsPerPel,
          RefreshRate = dm.dmDisplayFrequency
        });
      }

      var list = new List<DisplayMode>(modes);
      list.Sort((a, b) => {
        int c = b.Width.CompareTo(a.Width);
        if (c != 0) return c;
        c = b.Height.CompareTo(a.Height);
        if (c != 0) return c;
        c = b.BitsPerPixel.CompareTo(a.BitsPerPixel);
        if (c != 0) return c;
        return b.RefreshRate.CompareTo(a.RefreshRate);
      });
      return list;
    }
  }
}
