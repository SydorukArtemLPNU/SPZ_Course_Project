/*
  Reads raw EDID bytes from the Windows registry and performs a full VESA
  E-EDID 1.4 parse. Captures everything WMI does not expose: digital vs.
  analog input, digital interface type (HDMI / DisplayPort / DVI / LVDS),
  gamma factor, supported features, color chromaticity, monitor name and
  serial strings, and the EDID frequency range (min/max horizontal kHz,
  min/max vertical Hz, max pixel clock MHz).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using Microsoft.Win32;

namespace VMViewer.Hardware.Display {

  public enum DigitalInterface {
    Unknown,
    Undefined,
    Dvi,
    HdmiA,
    HdmiB,
    Mddi,
    DisplayPort
  }

  public class EdidDescriptor {
    public byte[] Raw { get; set; }
    public string ManufacturerCode { get; set; }
    public string ManufacturerName { get; set; }
    public ushort ProductCode { get; set; }
    public uint SerialNumber { get; set; }
    public int ManufactureWeek { get; set; }
    public int ManufactureYear { get; set; }
    public string EdidVersion { get; set; }
    public bool IsDigital { get; set; }
    public DigitalInterface DigitalInterfaceType { get; set; }
    public int ColorBitDepth { get; set; }
    public int MaxHorizontalCm { get; set; }
    public int MaxVerticalCm { get; set; }
    public double Gamma { get; set; }
    public bool DpmsStandby { get; set; }
    public bool DpmsSuspend { get; set; }
    public bool DpmsActiveOff { get; set; }
    public bool SupportsSrgb { get; set; }
    public bool PreferredTimingIncluded { get; set; }
    public string MonitorName { get; set; }
    public string MonitorSerialString { get; set; }
    public string AsciiData { get; set; }
    public int MinHorizontalKhz { get; set; }
    public int MaxHorizontalKhz { get; set; }
    public int MinVerticalHz { get; set; }
    public int MaxVerticalHz { get; set; }
    public int MaxPixelClockMhz { get; set; }
    public double ChromaticityRedX { get; set; }
    public double ChromaticityRedY { get; set; }
    public double ChromaticityGreenX { get; set; }
    public double ChromaticityGreenY { get; set; }
    public double ChromaticityBlueX { get; set; }
    public double ChromaticityBlueY { get; set; }
    public double ChromaticityWhiteX { get; set; }
    public double ChromaticityWhiteY { get; set; }
    public int NumberOfExtensions { get; set; }
    public bool ChecksumValid { get; set; }
    public IList<EstablishedTiming> EstablishedTimings { get; set; }
    public IList<StandardTiming> StandardTimings { get; set; }
    public DetailedTiming PreferredTiming { get; set; }

    public EdidDescriptor() {
      EstablishedTimings = new List<EstablishedTiming>();
      StandardTimings = new List<StandardTiming>();
    }
  }

  public struct EstablishedTiming {
    public int Width;
    public int Height;
    public int RefreshRate;
    public override string ToString() {
      return string.Format(CultureInfo.InvariantCulture,
        "{0}×{1}@{2}Hz", Width, Height, RefreshRate);
    }
  }

  public struct StandardTiming {
    public int Width;
    public int Height;
    public int RefreshRate;
    public override string ToString() {
      return string.Format(CultureInfo.InvariantCulture,
        "{0}×{1}@{2}Hz", Width, Height, RefreshRate);
    }
  }

  public struct DetailedTiming {
    public int PixelClockKhz;
    public int HorizontalActive;
    public int VerticalActive;
    public int RefreshRateHz;
    public override string ToString() {
      return string.Format(CultureInfo.InvariantCulture,
        "{0}×{1}@{2}Hz (pclk {3} MHz)",
        HorizontalActive, VerticalActive, RefreshRateHz,
        PixelClockKhz / 1000);
    }
  }

  public static class EdidReader {

    private const string DisplayKey =
      @"SYSTEM\CurrentControlSet\Enum\DISPLAY";

    public static IList<EdidDescriptor> ReadAll() {
      var result = new List<EdidDescriptor>();
      try {
        using (var root = Registry.LocalMachine.OpenSubKey(DisplayKey)) {
          if (root == null) return result;
          foreach (string mfgPlusProd in root.GetSubKeyNames()) {
            using (var mfgKey = root.OpenSubKey(mfgPlusProd)) {
              if (mfgKey == null) continue;
              foreach (string uid in mfgKey.GetSubKeyNames()) {
                using (var instance = mfgKey.OpenSubKey(uid)) {
                  if (instance == null) continue;
                  using (var devParams = instance.OpenSubKey("Device Parameters")) {
                    if (devParams == null) continue;
                    byte[] raw = devParams.GetValue("EDID") as byte[];
                    if (raw == null || raw.Length < 128) continue;
                    EdidDescriptor d = Parse(raw);
                    if (d != null) result.Add(d);
                  }
                }
              }
            }
          }
        }
      } catch {
        // Registry access may fail; return what we have.
      }
      return result;
    }

    public static EdidDescriptor Parse(byte[] raw) {
      if (raw == null || raw.Length < 128) return null;

      // Validate fixed EDID header: 00 FF FF FF FF FF FF 00.
      if (raw[0] != 0x00 || raw[7] != 0x00) return null;
      for (int i = 1; i <= 6; i++) {
        if (raw[i] != 0xFF) return null;
      }

      var d = new EdidDescriptor { Raw = raw };

      // Manufacturer code: 3 letters packed in 5 bits each (bytes 8-9).
      int mfg = (raw[8] << 8) | raw[9];
      char c1 = (char)(((mfg >> 10) & 0x1F) + 'A' - 1);
      char c2 = (char)(((mfg >>  5) & 0x1F) + 'A' - 1);
      char c3 = (char)(((mfg >>  0) & 0x1F) + 'A' - 1);
      d.ManufacturerCode = new string(new[] { c1, c2, c3 });
      d.ManufacturerName =
        PnpVendorLookup.Resolve(d.ManufacturerCode) ?? d.ManufacturerCode;

      d.ProductCode = (ushort)(raw[10] | (raw[11] << 8));
      d.SerialNumber = (uint)(raw[12] | (raw[13] << 8)
        | (raw[14] << 16) | (raw[15] << 24));

      d.ManufactureWeek = raw[16];
      d.ManufactureYear = raw[17] + 1990;
      d.EdidVersion = raw[18].ToString(CultureInfo.InvariantCulture) + "."
        + raw[19].ToString(CultureInfo.InvariantCulture);

      // Video input definition (byte 20).
      byte vid = raw[20];
      d.IsDigital = (vid & 0x80) != 0;
      if (d.IsDigital) {
        // EDID 1.4: bits 6-4 = color bit depth, bits 3-0 = interface.
        int depth = (vid >> 4) & 0x07;
        switch (depth) {
          case 1: d.ColorBitDepth = 6; break;
          case 2: d.ColorBitDepth = 8; break;
          case 3: d.ColorBitDepth = 10; break;
          case 4: d.ColorBitDepth = 12; break;
          case 5: d.ColorBitDepth = 14; break;
          case 6: d.ColorBitDepth = 16; break;
          default: d.ColorBitDepth = 0; break;
        }
        int iface = vid & 0x0F;
        switch (iface) {
          case 0: d.DigitalInterfaceType = DigitalInterface.Undefined; break;
          case 1: d.DigitalInterfaceType = DigitalInterface.Dvi; break;
          case 2: d.DigitalInterfaceType = DigitalInterface.HdmiA; break;
          case 3: d.DigitalInterfaceType = DigitalInterface.HdmiB; break;
          case 4: d.DigitalInterfaceType = DigitalInterface.Mddi; break;
          case 5: d.DigitalInterfaceType = DigitalInterface.DisplayPort; break;
          default: d.DigitalInterfaceType = DigitalInterface.Unknown; break;
        }
      } else {
        d.DigitalInterfaceType = DigitalInterface.Unknown;
        d.ColorBitDepth = 0;
      }

      d.MaxHorizontalCm = raw[21];
      d.MaxVerticalCm = raw[22];

      d.Gamma = raw[23] == 0xFF
        ? 0.0
        : (raw[23] + 100) / 100.0;

      byte features = raw[24];
      d.DpmsStandby = (features & 0x80) != 0;
      d.DpmsSuspend = (features & 0x40) != 0;
      d.DpmsActiveOff = (features & 0x20) != 0;
      d.SupportsSrgb = (features & 0x04) != 0;
      d.PreferredTimingIncluded = (features & 0x02) != 0;

      // Color characteristics (bytes 25-34).
      d.ChromaticityRedX   = DecodeChroma(raw[27], raw[25], 0xC0, 6);
      d.ChromaticityRedY   = DecodeChroma(raw[28], raw[25], 0x30, 4);
      d.ChromaticityGreenX = DecodeChroma(raw[29], raw[25], 0x0C, 2);
      d.ChromaticityGreenY = DecodeChroma(raw[30], raw[25], 0x03, 0);
      d.ChromaticityBlueX  = DecodeChroma(raw[31], raw[26], 0xC0, 6);
      d.ChromaticityBlueY  = DecodeChroma(raw[32], raw[26], 0x30, 4);
      d.ChromaticityWhiteX = DecodeChroma(raw[33], raw[26], 0x0C, 2);
      d.ChromaticityWhiteY = DecodeChroma(raw[34], raw[26], 0x03, 0);

      // Established timings 1 / 2 (bytes 35-36).
      byte e1 = raw[35], e2 = raw[36];
      AddEstablished(d, e1, 0x80, 720, 400, 70);
      AddEstablished(d, e1, 0x40, 720, 400, 88);
      AddEstablished(d, e1, 0x20, 640, 480, 60);
      AddEstablished(d, e1, 0x10, 640, 480, 67);
      AddEstablished(d, e1, 0x08, 640, 480, 72);
      AddEstablished(d, e1, 0x04, 640, 480, 75);
      AddEstablished(d, e1, 0x02, 800, 600, 56);
      AddEstablished(d, e1, 0x01, 800, 600, 60);
      AddEstablished(d, e2, 0x80, 800, 600, 72);
      AddEstablished(d, e2, 0x40, 800, 600, 75);
      AddEstablished(d, e2, 0x20, 832, 624, 75);
      AddEstablished(d, e2, 0x10, 1024, 768, 87);
      AddEstablished(d, e2, 0x08, 1024, 768, 60);
      AddEstablished(d, e2, 0x04, 1024, 768, 70);
      AddEstablished(d, e2, 0x02, 1024, 768, 75);
      AddEstablished(d, e2, 0x01, 1280, 1024, 75);

      // Standard timing identifiers (bytes 38-53, 8 × 2 bytes).
      for (int i = 0; i < 8; i++) {
        byte b1 = raw[38 + i * 2];
        byte b2 = raw[39 + i * 2];
        if (b1 == 0x01 && b2 == 0x01) continue;
        int width = (b1 + 31) * 8;
        int ratioBits = (b2 >> 6) & 0x03;
        int refresh = (b2 & 0x3F) + 60;
        int height;
        switch (ratioBits) {
          case 0: height = width * 10 / 16; break;
          case 1: height = width * 3 / 4; break;
          case 2: height = width * 4 / 5; break;
          case 3: height = width * 9 / 16; break;
          default: height = 0; break;
        }
        d.StandardTimings.Add(new StandardTiming {
          Width = width, Height = height, RefreshRate = refresh
        });
      }

      // 4 × 18-byte descriptors (bytes 54-125).
      for (int i = 0; i < 4; i++) {
        int off = 54 + i * 18;
        if (raw[off] == 0 && raw[off + 1] == 0) {
          // Monitor descriptor block.
          byte tag = raw[off + 3];
          switch (tag) {
            case 0xFC:
              d.MonitorName = ReadAscii(raw, off + 5, 13);
              break;
            case 0xFF:
              d.MonitorSerialString = ReadAscii(raw, off + 5, 13);
              break;
            case 0xFE:
              d.AsciiData = ReadAscii(raw, off + 5, 13);
              break;
            case 0xFD:
              d.MinVerticalHz      = raw[off + 5];
              d.MaxVerticalHz      = raw[off + 6];
              d.MinHorizontalKhz   = raw[off + 7];
              d.MaxHorizontalKhz   = raw[off + 8];
              d.MaxPixelClockMhz   = raw[off + 9] * 10;
              break;
          }
        } else if (i == 0 && d.PreferredTimingIncluded) {
          // First descriptor on EDID 1.4 = preferred detailed timing.
          d.PreferredTiming = DecodeDetailedTiming(raw, off);
        }
      }

      d.NumberOfExtensions = raw[126];

      int sum = 0;
      for (int i = 0; i < 128; i++) sum += raw[i];
      d.ChecksumValid = (sum & 0xFF) == 0;

      return d;
    }

    private static double DecodeChroma(byte high, byte low2, byte mask, int shift) {
      int high8 = high & 0xFF;
      int low2bits = (low2 & mask) >> shift;
      int combined = (high8 << 2) | low2bits;
      return combined / 1024.0;
    }

    private static void AddEstablished(EdidDescriptor d, byte bits, byte mask,
      int w, int h, int hz) {
      if ((bits & mask) != 0) {
        d.EstablishedTimings.Add(new EstablishedTiming {
          Width = w, Height = h, RefreshRate = hz
        });
      }
    }

    private static string ReadAscii(byte[] raw, int offset, int length) {
      var sb = new System.Text.StringBuilder(length);
      for (int i = 0; i < length; i++) {
        byte b = raw[offset + i];
        if (b == 0x0A) break;
        if (b >= 0x20 && b <= 0x7E) sb.Append((char)b);
      }
      return sb.ToString().TrimEnd();
    }

    private static DetailedTiming DecodeDetailedTiming(byte[] raw, int off) {
      int pclk = (raw[off] | (raw[off + 1] << 8)) * 10; // kHz
      int hActive = raw[off + 2] | ((raw[off + 4] & 0xF0) << 4);
      int hBlank  = raw[off + 3] | ((raw[off + 4] & 0x0F) << 8);
      int vActive = raw[off + 5] | ((raw[off + 7] & 0xF0) << 4);
      int vBlank  = raw[off + 6] | ((raw[off + 7] & 0x0F) << 8);
      int totalH = hActive + hBlank;
      int totalV = vActive + vBlank;
      int hz = 0;
      if (totalH > 0 && totalV > 0) {
        hz = (int)Math.Round(((double)pclk * 1000.0) / (totalH * totalV));
      }
      return new DetailedTiming {
        PixelClockKhz = pclk,
        HorizontalActive = hActive,
        VerticalActive = vActive,
        RefreshRateHz = hz
      };
    }

    public static string DescribeInterface(EdidDescriptor d) {
      if (d == null) return null;
      if (!d.IsDigital) return "VGA (analog)";
      switch (d.DigitalInterfaceType) {
        case DigitalInterface.Dvi:         return "DVI";
        case DigitalInterface.HdmiA:       return "HDMI-A";
        case DigitalInterface.HdmiB:       return "HDMI-B";
        case DigitalInterface.Mddi:        return "MDDI";
        case DigitalInterface.DisplayPort: return "DisplayPort";
        case DigitalInterface.Undefined:   return "Digital (undefined)";
        default:                           return "Digital (unknown)";
      }
    }
  }
}
