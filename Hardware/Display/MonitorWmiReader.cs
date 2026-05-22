/*
  Reads monitor descriptors from root\wmi (WmiMonitorID,
  WmiMonitorBasicDisplayParams, WmiMonitorListedSupportedSourceModes).
  Returns a list of MonitorDescriptor with EDID identity, physical size,
  current refresh rate and supported display modes.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Text;

namespace VMViewer.Hardware.Display {

  public class MonitorSupportedMode {
    public int Width { get; set; }
    public int Height { get; set; }
    public int RefreshRate { get; set; }

    public override string ToString() {
      return string.Format(CultureInfo.InvariantCulture,
        "{0}x{1} @ {2} Hz", Width, Height, RefreshRate);
    }
  }

  public class MonitorDescriptor {
    public string InstanceName { get; set; }
    public string DisplayName { get; set; }
    public string ManufacturerCode { get; set; }
    public string ManufacturerName { get; set; }
    public string SerialNumber { get; set; }
    public string ProductCodeId { get; set; }
    public int? YearOfManufacture { get; set; }
    public int? WeekOfManufacture { get; set; }
    public float? MaxHorizontalCm { get; set; }
    public float? MaxVerticalCm { get; set; }
    public int? PreferredWidth { get; set; }
    public int? PreferredHeight { get; set; }
    public int? CurrentRefreshRate { get; set; }
    // Enriched data sourced from raw EDID and WmiMonitorConnectionParams.
    public EdidDescriptor Edid { get; set; }
    public string ConnectionTechnology { get; set; }
    public bool? IsActive { get; set; }
    public List<MonitorSupportedMode> SupportedModes { get; set; }
      = new List<MonitorSupportedMode>();

    public float? DiagonalInches {
      get {
        if (!MaxHorizontalCm.HasValue || !MaxVerticalCm.HasValue) return null;
        double h = MaxHorizontalCm.Value;
        double v = MaxVerticalCm.Value;
        double diagCm = Math.Sqrt(h * h + v * v);
        return (float)(diagCm / 2.54);
      }
    }
  }

  internal static class MonitorWmiReader {

    public static IEnumerable<MonitorDescriptor> ReadMonitors() {
      var byInstance = new Dictionary<string, MonitorDescriptor>(
        StringComparer.OrdinalIgnoreCase);

      try {
        ManagementScope scope = new ManagementScope(@"\\.\root\wmi");
        scope.Connect();

        // WmiMonitorID — identity (EDID).
        foreach (ManagementObject mo in new ManagementObjectSearcher(scope,
          new ObjectQuery("SELECT InstanceName,ManufacturerName,UserFriendlyName," +
            "SerialNumberID,ProductCodeID,YearOfManufacture,WeekOfManufacture " +
            "FROM WmiMonitorID")).Get()) {

          string instance = mo["InstanceName"] as string;
          if (string.IsNullOrWhiteSpace(instance)) continue;

          string mfgCode = DecodeUshortString(mo["ManufacturerName"] as ushort[]) ?? "Unknown";
          var descriptor = new MonitorDescriptor {
            InstanceName = instance,
            DisplayName = DecodeUshortString(mo["UserFriendlyName"] as ushort[]) ?? "Monitor",
            ManufacturerCode = mfgCode,
            ManufacturerName = PnpVendorLookup.Resolve(mfgCode) ?? mfgCode,
            SerialNumber = DecodeUshortString(mo["SerialNumberID"] as ushort[]) ?? "N/A",
            ProductCodeId = DecodeUshortString(mo["ProductCodeID"] as ushort[]),
            YearOfManufacture = ToNullableInt(mo["YearOfManufacture"]),
            WeekOfManufacture = ToNullableInt(mo["WeekOfManufacture"])
          };

          byInstance[instance] = descriptor;
        }

        // WmiMonitorConnectionParams — physical connection technology
        // (HDMI / DisplayPort / DVI / eDP / LVDS / Miracast / etc.).
        try {
          foreach (ManagementObject mo in new ManagementObjectSearcher(scope,
            new ObjectQuery("SELECT InstanceName,VideoOutputTechnology,Active " +
              "FROM WmiMonitorConnectionParams")).Get()) {
            string instance = mo["InstanceName"] as string;
            MonitorDescriptor descriptor;
            if (string.IsNullOrWhiteSpace(instance) ||
                !byInstance.TryGetValue(instance, out descriptor)) continue;
            int? tech = ToNullableInt(mo["VideoOutputTechnology"]);
            descriptor.ConnectionTechnology = DecodeVideoOutputTechnology(tech);
            try {
              object active = mo["Active"];
              if (active is bool b) descriptor.IsActive = b;
            } catch { }
          }
        } catch {
          // WmiMonitorConnectionParams not available on every Windows SKU.
        }

        // WmiMonitorBasicDisplayParams — physical size.
        foreach (ManagementObject mo in new ManagementObjectSearcher(scope,
          new ObjectQuery("SELECT InstanceName,MaxHorizontalImageSize,MaxVerticalImageSize " +
            "FROM WmiMonitorBasicDisplayParams")).Get()) {

          string instance = mo["InstanceName"] as string;
          MonitorDescriptor descriptor;
          if (string.IsNullOrWhiteSpace(instance) ||
              !byInstance.TryGetValue(instance, out descriptor)) continue;

          descriptor.MaxHorizontalCm = ToNullableFloat(mo["MaxHorizontalImageSize"]);
          descriptor.MaxVerticalCm = ToNullableFloat(mo["MaxVerticalImageSize"]);
        }

        // WmiMonitorListedSupportedSourceModes — list of source modes that the
        // monitor reports through EDID (CEA / DTD blocks).
        foreach (ManagementObject mo in new ManagementObjectSearcher(scope,
          new ObjectQuery("SELECT * FROM WmiMonitorListedSupportedSourceModes")).Get()) {

          string instance = mo["InstanceName"] as string;
          MonitorDescriptor descriptor;
          if (string.IsNullOrWhiteSpace(instance) ||
              !byInstance.TryGetValue(instance, out descriptor)) continue;

          object modes = mo["MonitorSourceModes"];
          if (modes is ManagementBaseObject[] modeArray) {
            int preferred = ToNullableInt(mo["PreferredMonitorSourceModeIndex"]) ?? -1;

            for (int i = 0; i < modeArray.Length; i++) {
              var mode = modeArray[i];
              int? w = ToNullableInt(mode["HorizontalActivePixels"]);
              int? h = ToNullableInt(mode["VerticalActivePixels"]);
              int? hz = ToNullableInt(mode["VerticalRefreshRateNumerator"]);
              int? hzDen = ToNullableInt(mode["VerticalRefreshRateDenominator"]);
              if (!w.HasValue || !h.HasValue) continue;

              int refresh = 0;
              if (hz.HasValue && hzDen.HasValue && hzDen.Value != 0) {
                refresh = (int)Math.Round(hz.Value / (double)hzDen.Value);
              } else if (hz.HasValue) {
                refresh = hz.Value;
              }

              descriptor.SupportedModes.Add(new MonitorSupportedMode {
                Width = w.Value, Height = h.Value, RefreshRate = refresh
              });

              if (i == preferred) {
                descriptor.PreferredWidth = w;
                descriptor.PreferredHeight = h;
              }
            }
          }
        }
      } catch {
        // WMI root\wmi unavailable on some restricted systems — return what we got.
      }

      // Read raw EDID blocks from the registry and pair each with the matching
      // descriptor by manufacturer code + product code + serial number.
      IList<EdidDescriptor> edids = null;
      try {
        edids = EdidReader.ReadAll();
      } catch {
        edids = null;
      }

      foreach (var descriptor in byInstance.Values) {
        if (edids != null) {
          descriptor.Edid = MatchEdid(descriptor, edids);
        }

        // If WMI didn't tell us the connection type but EDID did, use EDID.
        if (string.IsNullOrEmpty(descriptor.ConnectionTechnology) &&
            descriptor.Edid != null) {
          descriptor.ConnectionTechnology =
            EdidReader.DescribeInterface(descriptor.Edid);
        }

        // Use the EDID manufacturer name if WMI returned only the raw code.
        if (descriptor.Edid != null && !string.IsNullOrEmpty(descriptor.Edid.ManufacturerName)
            && (string.IsNullOrEmpty(descriptor.ManufacturerName) ||
                descriptor.ManufacturerName == descriptor.ManufacturerCode)) {
          descriptor.ManufacturerName = descriptor.Edid.ManufacturerName;
        }

        // Deduplicate supported modes.
        var seen = new HashSet<string>();
        var dedup = new List<MonitorSupportedMode>();
        foreach (var mode in descriptor.SupportedModes) {
          string key = mode.Width + "x" + mode.Height + "@" + mode.RefreshRate;
          if (seen.Add(key)) {
            dedup.Add(mode);
          }
        }
        descriptor.SupportedModes = dedup;
        yield return descriptor;
      }
    }

    private static EdidDescriptor MatchEdid(MonitorDescriptor d,
      IList<EdidDescriptor> edids) {
      EdidDescriptor best = null;
      int bestScore = 0;
      foreach (var e in edids) {
        int score = 0;
        if (!string.IsNullOrEmpty(d.ManufacturerCode) &&
            string.Equals(d.ManufacturerCode, e.ManufacturerCode,
              StringComparison.OrdinalIgnoreCase)) score += 4;
        if (!string.IsNullOrEmpty(d.ProductCodeId) &&
            string.Equals(d.ProductCodeId,
              e.ProductCode.ToString("X4", CultureInfo.InvariantCulture),
              StringComparison.OrdinalIgnoreCase)) score += 4;
        if (d.YearOfManufacture.HasValue &&
            d.YearOfManufacture.Value == e.ManufactureYear) score += 1;
        if (d.WeekOfManufacture.HasValue &&
            d.WeekOfManufacture.Value == e.ManufactureWeek) score += 1;
        if (score > bestScore) {
          bestScore = score;
          best = e;
        }
      }
      return bestScore >= 4 ? best : null;
    }

    private static string DecodeVideoOutputTechnology(int? code) {
      if (!code.HasValue) return null;
      switch (code.Value) {
        case -2: return null;
        case -1: return "Other";
        case 0:  return "VGA (HD15)";
        case 1:  return "S-Video";
        case 2:  return "Composite Video";
        case 3:  return "Component Video";
        case 4:  return "DVI";
        case 5:  return "HDMI";
        case 6:  return "LVDS";
        case 8:  return "D-Jpn";
        case 9:  return "SDI";
        case 10: return "DisplayPort (External)";
        case 11: return "DisplayPort (Embedded)";
        case 12: return "UDI (External)";
        case 13: return "UDI (Embedded)";
        case 14: return "SDTV Dongle";
        case 15: return "Miracast";
        case 16: return "Indirect Wired";
        case 17: return "Indirect Virtual";
        default: return "Other (" + code.Value.ToString(CultureInfo.InvariantCulture) + ")";
      }
    }

    private static float? ToNullableFloat(object value) {
      if (value == null) return null;
      try {
        float f = Convert.ToSingle(value, CultureInfo.InvariantCulture);
        return f > 0 ? f : (float?)null;
      } catch {
        return null;
      }
    }

    private static int? ToNullableInt(object value) {
      if (value == null) return null;
      try {
        int i = Convert.ToInt32(value, CultureInfo.InvariantCulture);
        return i;
      } catch {
        return null;
      }
    }

    private static string DecodeUshortString(ushort[] data) {
      if (data == null || data.Length == 0) return null;
      StringBuilder sb = new StringBuilder();
      foreach (ushort u in data) {
        if (u == 0) break;
        sb.Append((char)u);
      }
      string text = sb.ToString().Trim();
      return text.Length == 0 ? null : text;
    }
  }
}
