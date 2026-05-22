/*
  HTML report writer. Self-contained single-file HTML with inline CSS
  — opens in any browser and prints cleanly to PDF if needed.
  КП Сидорук А.В., КІ-304.
*/

using System.Globalization;
using System.IO;
using System.Text;

namespace VMViewer.Utilities.Reports {

  public static class HtmlReportWriter {

    public static void Write(ReportData data, string path) {
      using (var w = new StreamWriter(path, false, new UTF8Encoding(false))) {
        w.Write(BuildHtml(data));
      }
    }

    public static string BuildHtml(ReportData data) {
      var sb = new StringBuilder();
      sb.AppendLine("<!doctype html>");
      sb.AppendLine("<html lang=\"en\"><head>");
      sb.AppendLine("<meta charset=\"utf-8\">");
      sb.AppendLine("<title>V&M Viewer — Report</title>");
      sb.AppendLine("<style>");
      sb.AppendLine("  body { font-family: 'Segoe UI', Tahoma, sans-serif; margin: 24px; color: #1a1a1a; }");
      sb.AppendLine("  h1 { margin: 0 0 4px 0; font-size: 22px; }");
      sb.AppendLine("  h2 { margin-top: 28px; font-size: 16px; border-bottom: 1px solid #d8d8d8; padding-bottom: 4px; }");
      sb.AppendLine("  .meta { color: #666; font-size: 12px; margin-bottom: 18px; }");
      sb.AppendLine("  table { border-collapse: collapse; width: 100%; margin-top: 8px; font-size: 13px; }");
      sb.AppendLine("  th, td { text-align: left; padding: 6px 10px; border-bottom: 1px solid #ececec; }");
      sb.AppendLine("  th { background: #f6f6f6; font-weight: 600; }");
      sb.AppendLine("  tr:nth-child(even) td { background: #fafafa; }");
      sb.AppendLine("  .pill { display: inline-block; padding: 1px 8px; border-radius: 10px; font-size: 11px; border: 1px solid #d8d8d8; }");
      sb.AppendLine("  .warn { color: #b58105; border-color: #f3d574; }");
      sb.AppendLine("  .err  { color: #b3261e; border-color: #f4b9b3; }");
      sb.AppendLine("  .info { color: #2962b3; border-color: #b0c8f0; }");
      sb.AppendLine("  code { font-family: Consolas, monospace; background: #f3f3f3; padding: 1px 4px; border-radius: 3px; }");
      sb.AppendLine("</style>");
      sb.AppendLine("</head><body>");

      sb.AppendLine("<h1>V&M Viewer — Report</h1>");
      sb.AppendLine("<div class=\"meta\">Generated " + Esc(data.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)) +
        " · " + Esc(data.OperatingSystem) + " · " + Esc(data.Bitness) +
        " · Version " + Esc(data.ApplicationVersion) + "</div>");

      sb.AppendLine("<h2>Graphics APIs</h2>");
      sb.AppendLine("<table>");
      sb.AppendLine("<tr><th>API</th><th>Version</th><th>Vendor</th><th>Renderer</th></tr>");
      sb.AppendLine("<tr><td>DirectX</td><td colspan=\"3\">" + Esc(data.DirectXVersion) + "</td></tr>");
      sb.AppendLine("<tr><td>OpenGL</td><td>" + Esc(data.OpenGLVersion) +
        "</td><td>" + Esc(data.OpenGLVendor) + "</td><td>" + Esc(data.OpenGLRenderer) + "</td></tr>");
      if (!string.IsNullOrEmpty(data.OpenGLShadingLanguage)) {
        sb.AppendLine("<tr><td>GLSL</td><td colspan=\"3\">" + Esc(data.OpenGLShadingLanguage) + "</td></tr>");
      }
      sb.AppendLine("<tr><td>Vulkan</td><td colspan=\"3\">" + Esc(data.VulkanVersion) + "</td></tr>");
      sb.AppendLine("</table>");

      sb.AppendLine("<h2>Video Adapters</h2>");
      sb.AppendLine("<table>");
      sb.AppendLine("<tr><th>Name</th><th>Vendor</th><th>Driver</th><th>Date</th><th>VRAM</th><th>Memory</th>" +
        "<th>D3D FL</th><th>PCI</th><th>Mode</th></tr>");
      foreach (var a in data.Adapters) {
        string pci = a.VendorId.HasValue
          ? "VEN_" + a.VendorId.Value.ToString("X4") +
            (a.DeviceId.HasValue ? " DEV_" + a.DeviceId.Value.ToString("X4") : "") +
            (a.SubsystemId.HasValue ? " SUB_" + a.SubsystemId.Value.ToString("X8") : "") +
            (a.Revision.HasValue ? " REV_" + a.Revision.Value.ToString("X2") : "")
          : "—";
        sb.AppendLine("<tr><td>" + Esc(a.Name) + "</td><td>" + Esc(a.Vendor) +
          "</td><td><code>" + Esc(a.DriverVersion) + "</code></td><td>" + Esc(a.DriverDate) +
          "</td><td>" + Fmt(a.DedicatedVramGb, "GB") + "</td><td>" + Esc(a.MemoryType) +
          "</td><td>" + Esc(a.FeatureLevel) +
          "</td><td><code>" + pci + "</code></td><td>" + Esc(a.CurrentResolution) +
          (a.CurrentRefreshHz.HasValue ? " @ " + a.CurrentRefreshHz.Value + " Hz" : "") +
          "</td></tr>");
      }
      sb.AppendLine("</table>");

      sb.AppendLine("<h2>Monitors</h2>");
      sb.AppendLine("<table>");
      sb.AppendLine("<tr><th>Name</th><th>Vendor</th><th>Model</th><th>Serial</th><th>Year</th><th>Size</th>" +
        "<th>Connection</th><th>EDID</th><th>Gamma</th><th>H kHz</th><th>V Hz</th><th>Max Hz</th></tr>");
      foreach (var m in data.Monitors) {
        sb.AppendLine("<tr><td>" + Esc(m.Name) +
          "</td><td>" + Esc(m.ManufacturerName ?? m.Manufacturer) +
          "</td><td><code>" + Esc(m.ProductCode) + "</code>" +
          "</td><td><code>" + Esc(m.Serial) + "</code></td><td>" +
          (m.YearOfManufacture.HasValue ? m.YearOfManufacture.ToString() : "—") +
          (m.WeekOfManufacture.HasValue ? "/w" + m.WeekOfManufacture.Value : "") +
          "</td><td>" + Fmt(m.PhysicalWidthCm, "cm") + " × " + Fmt(m.PhysicalHeightCm, "cm") +
          (m.DiagonalInches.HasValue ? "  (<code>" + m.DiagonalInches.Value.ToString("0.0", CultureInfo.InvariantCulture) + "″</code>)" : "") +
          "</td><td>" + Esc(m.ConnectionTechnology ?? m.InterfaceFromEdid) +
          "</td><td>" + Esc(m.EdidVersion) +
          "</td><td>" + (m.Gamma.HasValue ? m.Gamma.Value.ToString("0.00", CultureInfo.InvariantCulture) : "—") +
          "</td><td>" + (m.MaxHorizontalKhz.HasValue ? m.MinHorizontalKhz + "-" + m.MaxHorizontalKhz : "—") +
          "</td><td>" + (m.MaxVerticalHz.HasValue ? m.MinVerticalHz + "-" + m.MaxVerticalHz : "—") +
          "</td><td>" + (m.MaxRefreshHz.HasValue ? m.MaxRefreshHz.Value + " Hz" : "—") +
          "</td></tr>");
      }
      sb.AppendLine("</table>");

      if (data.MonitorLayout.Count > 0) {
        sb.AppendLine("<h2>Multi-Monitor Topology</h2>");
        sb.AppendLine("<table>");
        sb.AppendLine("<tr><th>Device</th><th>Position</th><th>Size</th><th>Work Area</th><th>Primary</th></tr>");
        foreach (var ml in data.MonitorLayout) {
          sb.AppendLine("<tr><td><code>" + Esc(ml.DeviceName) + "</code></td><td>" +
            ml.Left + "," + ml.Top + "</td><td>" + ml.Width + "×" + ml.Height + "</td><td>" +
            ml.WorkWidth + "×" + ml.WorkHeight + "</td><td>" +
            (ml.IsPrimary ? "<span class=\"pill info\">yes</span>" : "—") + "</td></tr>");
        }
        sb.AppendLine("</table>");
      }

      sb.AppendLine("<h2>Display Devices &amp; Supported Modes</h2>");
      foreach (var d in data.DisplayDevices) {
        sb.AppendLine("<h3 style=\"font-size:14px\">" + Esc(d.DeviceString) + " — <code>" +
          Esc(d.DeviceName) + "</code>" + (d.IsPrimary ? " <span class=\"pill info\">primary</span>" : "") + "</h3>");
        sb.AppendLine("<div>Current: <code>" + Esc(d.CurrentMode) + "</code></div>");
        if (d.SupportedModes.Count > 0) {
          sb.AppendLine("<table><tr><th>Mode</th></tr>");
          foreach (var mode in d.SupportedModes) {
            sb.AppendLine("<tr><td><code>" + Esc(mode) + "</code></td></tr>");
          }
          sb.AppendLine("</table>");
        }
      }

      if (data.Sensors.Count > 0) {
        sb.AppendLine("<h2>Live Sensors</h2>");
        sb.AppendLine("<table><tr><th>Hardware</th><th>Sensor</th><th>Type</th><th>Value</th><th>Min</th><th>Max</th></tr>");
        foreach (var s in data.Sensors) {
          sb.AppendLine("<tr><td>" + Esc(s.Hardware) + "</td><td>" + Esc(s.Name) +
            "</td><td>" + Esc(s.Type) + "</td><td>" + FmtFloat(s.Value) +
            " " + Esc(s.Unit) + "</td><td>" + FmtFloat(s.Min) + "</td><td>" + FmtFloat(s.Max) + "</td></tr>");
        }
        sb.AppendLine("</table>");
      }

      if (data.Issues.Count > 0) {
        sb.AppendLine("<h2>Configuration Issues</h2>");
        sb.AppendLine("<table><tr><th>Severity</th><th>Message</th></tr>");
        foreach (var issue in data.Issues) {
          string klass = issue.Severity == "Warning" ? "warn" :
                         issue.Severity == "Error" ? "err" : "info";
          sb.AppendLine("<tr><td><span class=\"pill " + klass + "\">" + Esc(issue.Severity) +
            "</span></td><td>" + Esc(issue.Message) + "</td></tr>");
        }
        sb.AppendLine("</table>");
      }

      sb.AppendLine("</body></html>");
      return sb.ToString();
    }

    private static string Esc(string text) {
      if (string.IsNullOrEmpty(text)) return "—";
      return text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    private static string Fmt(double? value, string unit) {
      if (!value.HasValue) return "—";
      return value.Value.ToString("0.##", CultureInfo.InvariantCulture) + " " + unit;
    }

    private static string FmtFloat(float? value) {
      if (!value.HasValue) return "—";
      return value.Value.ToString("0.##", CultureInfo.InvariantCulture);
    }
  }
}
