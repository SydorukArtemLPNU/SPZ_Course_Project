/*
  Minimal hand-rolled JSON writer for ReportData. Avoids pulling in
  System.Text.Json / Newtonsoft so the project remains a single-folder
  portable build under .NET Framework 4.5.
  КП Сидорук А.В., КІ-304.
*/

using System.Collections;
using System.Globalization;
using System.IO;
using System.Text;

namespace VMViewer.Utilities.Reports {

  public static class JsonReportWriter {

    public static void Write(ReportData data, string path) {
      using (var w = new StreamWriter(path, false, new UTF8Encoding(false))) {
        w.Write(BuildJson(data));
      }
    }

    public static string BuildJson(ReportData data) {
      var sb = new StringBuilder();
      sb.Append("{\n");
      AppendField(sb, "generatedAt", data.GeneratedAt.ToString("o", CultureInfo.InvariantCulture), 1);
      AppendField(sb, "applicationVersion", data.ApplicationVersion, 1);
      AppendField(sb, "operatingSystem", data.OperatingSystem, 1);
      AppendField(sb, "bitness", data.Bitness, 1);

      sb.Append("  \"apis\": {\n");
      AppendField(sb, "directx", data.DirectXVersion, 2);
      AppendField(sb, "opengl", data.OpenGLVersion, 2);
      AppendField(sb, "openglVendor", data.OpenGLVendor, 2);
      AppendField(sb, "openglRenderer", data.OpenGLRenderer, 2);
      AppendField(sb, "openglShadingLanguage", data.OpenGLShadingLanguage, 2);
      AppendField(sb, "vulkan", data.VulkanVersion, 2, last: true);
      sb.Append("  },\n");

      AppendArrayStart(sb, "adapters", 1);
      for (int i = 0; i < data.Adapters.Count; i++) {
        var a = data.Adapters[i];
        sb.Append("    {\n");
        AppendField(sb, "name", a.Name, 3);
        AppendField(sb, "vendor", a.Vendor, 3);
        AppendField(sb, "videoProcessor", a.VideoProcessor, 3);
        AppendField(sb, "driverVersion", a.DriverVersion, 3);
        AppendField(sb, "driverDate", a.DriverDate, 3);
        AppendField(sb, "infFilename", a.InfFilename, 3);
        AppendField(sb, "installedDisplayDrivers", a.InstalledDisplayDrivers, 3);
        AppendField(sb, "adapterCompatibility", a.AdapterCompatibility, 3);
        AppendField(sb, "videoArchitecture", a.VideoArchitecture, 3);
        AppendField(sb, "pnpDeviceId", a.PnpDeviceId, 3);
        AppendField(sb, "memoryType", a.MemoryType, 3);
        AppendField(sb, "vendorId", a.VendorId, 3);
        AppendField(sb, "deviceId", a.DeviceId, 3);
        AppendField(sb, "subsystemId", a.SubsystemId, 3);
        AppendField(sb, "revision", a.Revision, 3);
        AppendField(sb, "featureLevel", a.FeatureLevel, 3);
        AppendField(sb, "dedicatedVramGb", a.DedicatedVramGb, 3);
        AppendField(sb, "sharedMemoryGb", a.SharedMemoryGb, 3);
        AppendField(sb, "currentResolution", a.CurrentResolution, 3);
        AppendField(sb, "currentRefreshHz", a.CurrentRefreshHz, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.Adapters.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1);

      AppendArrayStart(sb, "monitors", 1);
      for (int i = 0; i < data.Monitors.Count; i++) {
        var m = data.Monitors[i];
        sb.Append("    {\n");
        AppendField(sb, "name", m.Name, 3);
        AppendField(sb, "manufacturerCode", m.Manufacturer, 3);
        AppendField(sb, "manufacturerName", m.ManufacturerName, 3);
        AppendField(sb, "serial", m.Serial, 3);
        AppendField(sb, "productCode", m.ProductCode, 3);
        AppendField(sb, "yearOfManufacture", m.YearOfManufacture, 3);
        AppendField(sb, "weekOfManufacture", m.WeekOfManufacture, 3);
        AppendField(sb, "physicalWidthCm", m.PhysicalWidthCm, 3);
        AppendField(sb, "physicalHeightCm", m.PhysicalHeightCm, 3);
        AppendField(sb, "diagonalInches", m.DiagonalInches, 3);
        AppendField(sb, "preferredResolution", m.PreferredResolution, 3);
        AppendField(sb, "maxRefreshHz", m.MaxRefreshHz, 3);
        AppendField(sb, "connectionTechnology", m.ConnectionTechnology, 3);
        AppendField(sb, "interfaceFromEdid", m.InterfaceFromEdid, 3);
        AppendField(sb, "edidVersion", m.EdidVersion, 3);
        AppendField(sb, "colorBitDepth", m.ColorBitDepth, 3);
        AppendField(sb, "gamma", m.Gamma, 3);
        AppendField(sb, "minHorizontalKhz", m.MinHorizontalKhz, 3);
        AppendField(sb, "maxHorizontalKhz", m.MaxHorizontalKhz, 3);
        AppendField(sb, "minVerticalHz", m.MinVerticalHz, 3);
        AppendField(sb, "maxVerticalHz", m.MaxVerticalHz, 3);
        AppendField(sb, "maxPixelClockMhz", m.MaxPixelClockMhz, 3);
        AppendField(sb, "edidMonitorName", m.EdidMonitorName, 3);
        AppendField(sb, "edidMonitorSerial", m.EdidMonitorSerial, 3);
        AppendField(sb, "dpmsStandby", m.DpmsStandby, 3);
        AppendField(sb, "dpmsSuspend", m.DpmsSuspend, 3);
        AppendField(sb, "dpmsActiveOff", m.DpmsActiveOff, 3);
        AppendField(sb, "supportsSrgb", m.SupportsSrgb, 3);
        AppendStringArray(sb, "supportedModes", m.SupportedModes, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.Monitors.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1);

      AppendArrayStart(sb, "monitorLayout", 1);
      for (int i = 0; i < data.MonitorLayout.Count; i++) {
        var ml = data.MonitorLayout[i];
        sb.Append("    {\n");
        AppendField(sb, "deviceName", ml.DeviceName, 3);
        AppendField(sb, "left", ml.Left, 3);
        AppendField(sb, "top", ml.Top, 3);
        AppendField(sb, "width", ml.Width, 3);
        AppendField(sb, "height", ml.Height, 3);
        AppendField(sb, "workLeft", ml.WorkLeft, 3);
        AppendField(sb, "workTop", ml.WorkTop, 3);
        AppendField(sb, "workWidth", ml.WorkWidth, 3);
        AppendField(sb, "workHeight", ml.WorkHeight, 3);
        AppendField(sb, "isPrimary", ml.IsPrimary, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.MonitorLayout.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1);

      AppendArrayStart(sb, "displayDevices", 1);
      for (int i = 0; i < data.DisplayDevices.Count; i++) {
        var d = data.DisplayDevices[i];
        sb.Append("    {\n");
        AppendField(sb, "deviceName", d.DeviceName, 3);
        AppendField(sb, "deviceString", d.DeviceString, 3);
        AppendField(sb, "isPrimary", d.IsPrimary, 3);
        AppendField(sb, "currentMode", d.CurrentMode, 3);
        AppendStringArray(sb, "supportedModes", d.SupportedModes, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.DisplayDevices.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1);

      AppendArrayStart(sb, "sensors", 1);
      for (int i = 0; i < data.Sensors.Count; i++) {
        var s = data.Sensors[i];
        sb.Append("    {\n");
        AppendField(sb, "hardware", s.Hardware, 3);
        AppendField(sb, "name", s.Name, 3);
        AppendField(sb, "type", s.Type, 3);
        AppendField(sb, "value", s.Value, 3);
        AppendField(sb, "min", s.Min, 3);
        AppendField(sb, "max", s.Max, 3);
        AppendField(sb, "unit", s.Unit, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.Sensors.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1);

      AppendArrayStart(sb, "issues", 1);
      for (int i = 0; i < data.Issues.Count; i++) {
        var issue = data.Issues[i];
        sb.Append("    {\n");
        AppendField(sb, "severity", issue.Severity, 3);
        AppendField(sb, "message", issue.Message, 3, last: true);
        sb.Append("    }");
        sb.Append(i == data.Issues.Count - 1 ? "\n" : ",\n");
      }
      AppendArrayEnd(sb, 1, last: true);

      sb.Append("}\n");
      return sb.ToString();
    }

    private static void AppendField(StringBuilder sb, string key, object value, int indent, bool last = false) {
      sb.Append(new string(' ', indent * 2));
      sb.Append('"').Append(Escape(key)).Append("\": ");
      sb.Append(JsonValue(value));
      sb.Append(last ? "\n" : ",\n");
    }

    private static void AppendArrayStart(StringBuilder sb, string key, int indent) {
      sb.Append(new string(' ', indent * 2));
      sb.Append('"').Append(Escape(key)).Append("\": [\n");
    }

    private static void AppendArrayEnd(StringBuilder sb, int indent, bool last = false) {
      sb.Append(new string(' ', indent * 2));
      sb.Append(last ? "]\n" : "],\n");
    }

    private static void AppendStringArray(StringBuilder sb, string key, IList values, int indent, bool last = false) {
      sb.Append(new string(' ', indent * 2));
      sb.Append('"').Append(Escape(key)).Append("\": [");
      if (values == null || values.Count == 0) {
        sb.Append(last ? "]\n" : "],\n");
        return;
      }
      sb.Append('\n');
      for (int i = 0; i < values.Count; i++) {
        sb.Append(new string(' ', (indent + 1) * 2));
        sb.Append(JsonValue(values[i]));
        sb.Append(i == values.Count - 1 ? "\n" : ",\n");
      }
      sb.Append(new string(' ', indent * 2));
      sb.Append(last ? "]\n" : "],\n");
    }

    private static string JsonValue(object value) {
      if (value == null) return "null";

      if (value is bool b) return b ? "true" : "false";
      if (value is string s) return '"' + Escape(s) + '"';

      if (value is uint || value is int || value is long || value is short ||
          value is byte || value is sbyte || value is ushort || value is ulong) {
        return System.Convert.ToString(value, CultureInfo.InvariantCulture);
      }

      if (value is float f) return f.ToString("0.######", CultureInfo.InvariantCulture);
      if (value is double d) return d.ToString("0.######", CultureInfo.InvariantCulture);

      return '"' + Escape(value.ToString()) + '"';
    }

    private static string Escape(string text) {
      if (string.IsNullOrEmpty(text)) return "";
      var sb = new StringBuilder(text.Length);
      foreach (char c in text) {
        switch (c) {
          case '"': sb.Append("\\\""); break;
          case '\\': sb.Append("\\\\"); break;
          case '\n': sb.Append("\\n"); break;
          case '\r': sb.Append("\\r"); break;
          case '\t': sb.Append("\\t"); break;
          case '\b': sb.Append("\\b"); break;
          case '\f': sb.Append("\\f"); break;
          default:
            if (c < 0x20) {
              sb.Append("\\u").Append(((int)c).ToString("X4"));
            } else {
              sb.Append(c);
            }
            break;
        }
      }
      return sb.ToString();
    }
  }
}
