/*
  TXT report writer. Produces a human-readable plain-text dump from ReportData.
  КП Сидорук А.В., КІ-304.
*/

using System.Globalization;
using System.IO;
using System.Text;

namespace VMViewer.Utilities.Reports {

  public static class TxtReportWriter {

    public static void Write(ReportData data, string path) {
      using (var writer = new StreamWriter(path, false, Encoding.UTF8)) {
        writer.Write(BuildText(data));
      }
    }

    public static string BuildText(ReportData data) {
      var sb = new StringBuilder();
      sb.AppendLine("================================================================================");
      sb.AppendLine("                       V&M VIEWER — REPORT");
      sb.AppendLine("================================================================================");
      sb.AppendLine("Generated         : " + data.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
      sb.AppendLine("App version       : " + (data.ApplicationVersion ?? "—"));
      sb.AppendLine("Operating System  : " + (data.OperatingSystem ?? "—"));
      sb.AppendLine("Process Type      : " + (data.Bitness ?? "—"));
      sb.AppendLine();

      sb.AppendLine("--- Graphics APIs --------------------------------------------------------------");
      sb.AppendLine("DirectX        : " + (data.DirectXVersion ?? "—"));
      sb.AppendLine("OpenGL         : " + (data.OpenGLVersion ?? "—"));
      if (!string.IsNullOrEmpty(data.OpenGLVendor))
        sb.AppendLine("  Vendor       : " + data.OpenGLVendor);
      if (!string.IsNullOrEmpty(data.OpenGLRenderer))
        sb.AppendLine("  Renderer     : " + data.OpenGLRenderer);
      if (!string.IsNullOrEmpty(data.OpenGLShadingLanguage))
        sb.AppendLine("  GLSL         : " + data.OpenGLShadingLanguage);
      sb.AppendLine("Vulkan         : " + (data.VulkanVersion ?? "—"));
      sb.AppendLine();

      sb.AppendLine("--- Video Adapters -------------------------------------------------------------");
      foreach (var a in data.Adapters) {
        sb.AppendLine("Name                : " + a.Name);
        sb.AppendLine("Vendor              : " + a.Vendor);
        sb.AppendLine("Video Processor     : " + a.VideoProcessor);
        sb.AppendLine("Adapter Compat.     : " + (a.AdapterCompatibility ?? "—"));
        sb.AppendLine("Video Architecture  : " + (a.VideoArchitecture ?? "—"));
        sb.AppendLine("Driver Version      : " + a.DriverVersion);
        sb.AppendLine("Driver Date         : " + a.DriverDate);
        sb.AppendLine("INF Filename        : " + (a.InfFilename ?? "—"));
        sb.AppendLine("Installed Drivers   : " + (a.InstalledDisplayDrivers ?? "—"));
        sb.AppendLine("PNP Device ID       : " + a.PnpDeviceId);
        sb.AppendLine("VID / DID           : 0x" + (a.VendorId.HasValue ? a.VendorId.Value.ToString("X4") : "----") +
                                     " / 0x" + (a.DeviceId.HasValue ? a.DeviceId.Value.ToString("X4") : "----"));
        if (a.SubsystemId.HasValue) {
          sb.AppendLine("Subsystem           : 0x" + a.SubsystemId.Value.ToString("X8"));
        }
        if (a.Revision.HasValue) {
          sb.AppendLine("Revision            : 0x" + a.Revision.Value.ToString("X2"));
        }
        sb.AppendLine("D3D Feature Level   : " + (a.FeatureLevel ?? "—"));
        sb.AppendLine("Memory Type         : " + (a.MemoryType ?? "—"));
        sb.AppendLine("Dedicated VRAM      : " + Format(a.DedicatedVramGb, "GB"));
        sb.AppendLine("Shared System Mem   : " + Format(a.SharedMemoryGb, "GB"));
        sb.AppendLine("Current Mode        : " + (a.CurrentResolution ?? "—") +
          (a.CurrentRefreshHz.HasValue ? " @ " + a.CurrentRefreshHz.Value + " Hz" : ""));
        sb.AppendLine();
      }

      sb.AppendLine("--- Monitors -------------------------------------------------------------------");
      foreach (var m in data.Monitors) {
        sb.AppendLine("Name                : " + m.Name);
        sb.AppendLine("Manufacturer        : " + (m.ManufacturerName ?? m.Manufacturer));
        sb.AppendLine("Manufacturer Code   : " + m.Manufacturer);
        sb.AppendLine("Serial              : " + m.Serial);
        sb.AppendLine("Product Code        : " + (m.ProductCode ?? "—"));
        sb.AppendLine("Year / Week         : " +
          (m.YearOfManufacture.HasValue ? m.YearOfManufacture.ToString() : "—") +
          (m.WeekOfManufacture.HasValue ? " / w" + m.WeekOfManufacture.Value : ""));
        sb.AppendLine("Physical Size       : " + Format(m.PhysicalWidthCm, "cm") + " x " + Format(m.PhysicalHeightCm, "cm") +
          (m.DiagonalInches.HasValue ? "  (" + m.DiagonalInches.Value.ToString("0.0", CultureInfo.InvariantCulture) + " in)" : ""));
        sb.AppendLine("Preferred Mode      : " + (m.PreferredResolution ?? "—"));
        sb.AppendLine("Max Refresh Rate    : " + (m.MaxRefreshHz.HasValue ? m.MaxRefreshHz.Value + " Hz" : "—"));
        sb.AppendLine("Connection (WMI)    : " + (m.ConnectionTechnology ?? "—"));
        sb.AppendLine("Interface (EDID)    : " + (m.InterfaceFromEdid ?? "—"));
        sb.AppendLine("EDID Version        : " + (m.EdidVersion ?? "—"));
        if (m.ColorBitDepth.HasValue)
          sb.AppendLine("Color Bit Depth     : " + m.ColorBitDepth.Value + " bpc");
        if (m.Gamma.HasValue)
          sb.AppendLine("Gamma               : " + m.Gamma.Value.ToString("0.00", CultureInfo.InvariantCulture));
        if (m.MaxHorizontalKhz.HasValue)
          sb.AppendLine("H Frequency Range   : " + m.MinHorizontalKhz + "-" + m.MaxHorizontalKhz + " kHz");
        if (m.MaxVerticalHz.HasValue)
          sb.AppendLine("V Frequency Range   : " + m.MinVerticalHz + "-" + m.MaxVerticalHz + " Hz");
        if (m.MaxPixelClockMhz.HasValue)
          sb.AppendLine("Max Pixel Clock     : " + m.MaxPixelClockMhz + " MHz");
        if (!string.IsNullOrEmpty(m.EdidMonitorName))
          sb.AppendLine("EDID Monitor Name   : " + m.EdidMonitorName);
        if (!string.IsNullOrEmpty(m.EdidMonitorSerial))
          sb.AppendLine("EDID Monitor Serial : " + m.EdidMonitorSerial);
        if (m.DpmsStandby.HasValue || m.DpmsSuspend.HasValue || m.DpmsActiveOff.HasValue) {
          sb.AppendLine("DPMS Support        : " +
            (m.DpmsStandby == true ? "Standby " : "") +
            (m.DpmsSuspend == true ? "Suspend " : "") +
            (m.DpmsActiveOff == true ? "Active-Off " : "") +
            (m.SupportsSrgb == true ? "+ sRGB" : ""));
        }
        if (m.SupportedModes.Count > 0) {
          sb.AppendLine("Supported Modes     :");
          foreach (var mode in m.SupportedModes) {
            sb.AppendLine("                      " + mode);
          }
        }
        sb.AppendLine();
      }

      if (data.MonitorLayout.Count > 0) {
        sb.AppendLine("--- Multi-Monitor Topology -----------------------------------------------------");
        foreach (var ml in data.MonitorLayout) {
          sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "{0,-12}  pos ({1},{2})  size {3}x{4}  work {5}x{6}{7}",
            ml.DeviceName, ml.Left, ml.Top, ml.Width, ml.Height,
            ml.WorkWidth, ml.WorkHeight, ml.IsPrimary ? "  (primary)" : ""));
        }
        sb.AppendLine();
      }

      sb.AppendLine("--- Display Devices (EnumDisplaySettings) --------------------------------------");
      foreach (var d in data.DisplayDevices) {
        sb.AppendLine("Device            : " + d.DeviceName + (d.IsPrimary ? "  (primary)" : ""));
        sb.AppendLine("Description       : " + d.DeviceString);
        sb.AppendLine("Current Mode      : " + d.CurrentMode);
        if (d.SupportedModes.Count > 0) {
          sb.AppendLine("Supported Modes   :");
          foreach (var mode in d.SupportedModes) {
            sb.AppendLine("                    " + mode);
          }
        }
        sb.AppendLine();
      }

      if (data.Sensors.Count > 0) {
        sb.AppendLine("--- Live Sensors ---------------------------------------------------------------");
        foreach (var s in data.Sensors) {
          sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
            "{0,-20} {1,-24} {2,-12} {3,10}  min:{4,8}  max:{5,8}",
            s.Hardware, s.Name, s.Type,
            s.Value.HasValue ? s.Value.Value.ToString("0.##") : "—",
            s.Min.HasValue ? s.Min.Value.ToString("0.##") : "—",
            s.Max.HasValue ? s.Max.Value.ToString("0.##") : "—"));
        }
        sb.AppendLine();
      }

      if (data.Issues.Count > 0) {
        sb.AppendLine("--- Configuration Issues -------------------------------------------------------");
        foreach (var issue in data.Issues) {
          sb.AppendLine("[" + issue.Severity + "] " + issue.Message);
        }
        sb.AppendLine();
      }

      return sb.ToString();
    }

    private static string Format(double? value, string unit) {
      if (!value.HasValue) return "—";
      return value.Value.ToString("0.##", CultureInfo.InvariantCulture) + " " + unit;
    }
  }
}
