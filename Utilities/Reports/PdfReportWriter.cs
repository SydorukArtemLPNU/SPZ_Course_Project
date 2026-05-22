/*
  Minimal PDF 1.4 writer — no external dependencies. Emits a multi-page
  document using Helvetica from the PDF standard 14 font set. Lines that don't
  fit on the current page automatically start a new page.

  Format follows ISO 32000-1 §7 with a single Catalog → Pages → Page tree.
  Text is encoded as WinAnsi-compatible ASCII; non-ASCII characters are
  replaced with their nearest ASCII equivalent or '?' to keep the file
  self-contained and avoid embedding TrueType fonts.

  КП Сидорук А.В., КІ-304.
*/

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace VMViewer.Utilities.Reports {

  public static class PdfReportWriter {

    private const int PageWidth = 595;   // A4 width  in points
    private const int PageHeight = 842;  // A4 height in points
    private const int MarginLeft = 50;
    private const int MarginTop = 50;
    private const int LineHeight = 14;
    private const int MaxCharsPerLine = 90;

    public static void Write(ReportData data, string path) {
      List<Line> lines = BuildLines(data);

      var pages = new List<List<Line>>();
      var current = new List<Line>();
      int maxLinesPerPage = (PageHeight - 2 * MarginTop) / LineHeight;
      foreach (var line in lines) {
        if (current.Count >= maxLinesPerPage) {
          pages.Add(current);
          current = new List<Line>();
        }
        current.Add(line);
      }
      if (current.Count > 0) pages.Add(current);
      if (pages.Count == 0) pages.Add(new List<Line>());

      using (var fs = new FileStream(path, FileMode.Create, FileAccess.Write))
      using (var w = new BinaryWriter(fs, Encoding.ASCII)) {
        WriteDocument(w, pages);
      }
    }

    private struct Line {
      public string Text;
      public int FontSize;
      public bool Bold;
    }

    private static List<Line> BuildLines(ReportData data) {
      var lines = new List<Line>();
      void H1(string t) { lines.Add(new Line { Text = t, FontSize = 16, Bold = true }); lines.Add(default); }
      void H2(string t) { lines.Add(default); lines.Add(new Line { Text = t, FontSize = 13, Bold = true }); }
      void T(string t) { foreach (var part in Wrap(t, MaxCharsPerLine)) lines.Add(new Line { Text = part, FontSize = 10, Bold = false }); }

      H1("V&M Viewer — Report");
      T("Generated: " + data.GeneratedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
      T("OS: " + data.OperatingSystem + "   |   " + data.Bitness + "   |   Version: " + data.ApplicationVersion);

      H2("Graphics APIs");
      T("DirectX : " + (data.DirectXVersion ?? "—"));
      T("OpenGL  : " + (data.OpenGLVersion ?? "—"));
      if (!string.IsNullOrEmpty(data.OpenGLVendor)) T("  Vendor   : " + data.OpenGLVendor);
      if (!string.IsNullOrEmpty(data.OpenGLRenderer)) T("  Renderer : " + data.OpenGLRenderer);
      if (!string.IsNullOrEmpty(data.OpenGLShadingLanguage)) T("  GLSL     : " + data.OpenGLShadingLanguage);
      T("Vulkan  : " + (data.VulkanVersion ?? "—"));

      H2("Video Adapters");
      foreach (var a in data.Adapters) {
        T("Name              : " + a.Name);
        T("Vendor            : " + a.Vendor);
        T("Video Processor   : " + a.VideoProcessor);
        T("Adapter Compat.   : " + (a.AdapterCompatibility ?? "—"));
        T("Driver            : " + a.DriverVersion + " (" + a.DriverDate + ")");
        if (!string.IsNullOrEmpty(a.InfFilename))
          T("INF / Drivers     : " + a.InfFilename + " | " + (a.InstalledDisplayDrivers ?? "—"));
        T("PNP Device ID     : " + a.PnpDeviceId);
        T("VID / DID         : " +
          (a.VendorId.HasValue ? "0x" + a.VendorId.Value.ToString("X4") : "----") + " / " +
          (a.DeviceId.HasValue ? "0x" + a.DeviceId.Value.ToString("X4") : "----") +
          (a.SubsystemId.HasValue ? "  SubSys 0x" + a.SubsystemId.Value.ToString("X8") : "") +
          (a.Revision.HasValue ? "  Rev 0x" + a.Revision.Value.ToString("X2") : ""));
        T("D3D Feature Level : " + (a.FeatureLevel ?? "—"));
        T("Memory            : " + Fmt(a.DedicatedVramGb, "GB") + "  [" + (a.MemoryType ?? "—") + "]");
        T("Current Mode      : " + (a.CurrentResolution ?? "—") +
          (a.CurrentRefreshHz.HasValue ? " @ " + a.CurrentRefreshHz.Value + " Hz" : ""));
        T("");
      }

      H2("Monitors");
      foreach (var m in data.Monitors) {
        T("Name              : " + m.Name);
        T("Manufacturer      : " + (m.ManufacturerName ?? m.Manufacturer) +
          " (code " + m.Manufacturer + ")   Serial: " + m.Serial);
        T("Product / Year    : " + (m.ProductCode ?? "—") + "   " +
          (m.YearOfManufacture.HasValue ? m.YearOfManufacture.ToString() : "—") +
          (m.WeekOfManufacture.HasValue ? " / w" + m.WeekOfManufacture.Value : ""));
        T("Physical Size     : " + Fmt(m.PhysicalWidthCm, "cm") + " x " + Fmt(m.PhysicalHeightCm, "cm") +
          (m.DiagonalInches.HasValue ? "  (" + m.DiagonalInches.Value.ToString("0.0", CultureInfo.InvariantCulture) + " in)" : ""));
        T("Preferred Mode    : " + (m.PreferredResolution ?? "—"));
        T("Max Refresh Rate  : " + (m.MaxRefreshHz.HasValue ? m.MaxRefreshHz.Value + " Hz" : "—"));
        T("Connection        : " + (m.ConnectionTechnology ?? m.InterfaceFromEdid ?? "—") +
          "  EDID " + (m.EdidVersion ?? "—"));
        if (m.Gamma.HasValue || m.MaxHorizontalKhz.HasValue || m.MaxVerticalHz.HasValue) {
          T("Gamma / Freq      : " +
            (m.Gamma.HasValue ? "gamma " + m.Gamma.Value.ToString("0.00", CultureInfo.InvariantCulture) : "") +
            (m.MaxHorizontalKhz.HasValue ? "  H " + m.MinHorizontalKhz + "-" + m.MaxHorizontalKhz + " kHz" : "") +
            (m.MaxVerticalHz.HasValue ? "  V " + m.MinVerticalHz + "-" + m.MaxVerticalHz + " Hz" : "") +
            (m.MaxPixelClockMhz.HasValue ? "  pclk " + m.MaxPixelClockMhz + " MHz" : ""));
        }
        if (m.SupportedModes.Count > 0) {
          T("Supported Modes   :");
          foreach (var mode in m.SupportedModes) T("    " + mode);
        }
        T("");
      }

      if (data.MonitorLayout.Count > 0) {
        H2("Multi-Monitor Topology");
        foreach (var ml in data.MonitorLayout) {
          T(string.Format(CultureInfo.InvariantCulture,
            "{0}  pos ({1},{2})  size {3}x{4}{5}",
            ml.DeviceName, ml.Left, ml.Top, ml.Width, ml.Height,
            ml.IsPrimary ? "  (primary)" : ""));
        }
      }

      H2("Display Devices");
      foreach (var d in data.DisplayDevices) {
        T(d.DeviceName + (d.IsPrimary ? " (primary)" : ""));
        T("  " + d.DeviceString);
        T("  Current: " + d.CurrentMode);
        T("");
      }

      if (data.Sensors.Count > 0) {
        H2("Live Sensors");
        foreach (var s in data.Sensors) {
          T(string.Format(CultureInfo.InvariantCulture,
            "{0,-18} {1,-22} {2,-10} val: {3,8}  min: {4,8}  max: {5,8}",
            Truncate(s.Hardware, 18), Truncate(s.Name, 22), Truncate(s.Type, 10),
            s.Value.HasValue ? s.Value.Value.ToString("0.##", CultureInfo.InvariantCulture) : "—",
            s.Min.HasValue ? s.Min.Value.ToString("0.##", CultureInfo.InvariantCulture) : "—",
            s.Max.HasValue ? s.Max.Value.ToString("0.##", CultureInfo.InvariantCulture) : "—"));
        }
      }

      if (data.Issues.Count > 0) {
        H2("Configuration Issues");
        foreach (var issue in data.Issues) {
          T("[" + issue.Severity + "] " + issue.Message);
        }
      }

      return lines;
    }

    private static string Truncate(string s, int n) {
      if (string.IsNullOrEmpty(s)) return "";
      return s.Length <= n ? s : s.Substring(0, n - 1) + "…";
    }

    private static IEnumerable<string> Wrap(string text, int width) {
      if (string.IsNullOrEmpty(text)) {
        yield return string.Empty;
        yield break;
      }
      while (text.Length > width) {
        yield return text.Substring(0, width);
        text = text.Substring(width);
      }
      yield return text;
    }

    private static string Fmt(double? value, string unit) {
      if (!value.HasValue) return "—";
      return value.Value.ToString("0.##", CultureInfo.InvariantCulture) + " " + unit;
    }

    // ------------------------- PDF SERIALIZATION ------------------------------

    private static void WriteDocument(BinaryWriter w, List<List<Line>> pages) {
      var offsets = new List<long>();

      void WriteAscii(string s) { byte[] b = Encoding.ASCII.GetBytes(s); w.Write(b); }
      long BeginObject(int id) {
        long off = w.BaseStream.Position;
        while (offsets.Count <= id) offsets.Add(0);
        offsets[id] = off;
        WriteAscii(id + " 0 obj\n");
        return off;
      }
      void EndObject() { WriteAscii("endobj\n"); }

      WriteAscii("%PDF-1.4\n");
      // Magic comment that signals binary PDF content (4 high-bit bytes).
      w.Write((byte)'%'); w.Write((byte)0xE2); w.Write((byte)0xE3); w.Write((byte)0xCF);
      w.Write((byte)0xD3); w.Write((byte)'\n');

      // Object 1: Catalog
      BeginObject(1);
      WriteAscii("<< /Type /Catalog /Pages 2 0 R >>\n");
      EndObject();

      // Object 2: Pages
      BeginObject(2);
      var kids = new StringBuilder();
      for (int i = 0; i < pages.Count; i++) {
        if (i > 0) kids.Append(' ');
        kids.Append(3 + i * 2).Append(" 0 R");
      }
      WriteAscii("<< /Type /Pages /Kids [" + kids + "] /Count " + pages.Count + " >>\n");
      EndObject();

      // For each page: object 3+i*2 = Page, 4+i*2 = Contents stream
      int firstFontId = 3 + pages.Count * 2;
      int boldFontId = firstFontId + 1;

      for (int i = 0; i < pages.Count; i++) {
        int pageId = 3 + i * 2;
        int contentsId = pageId + 1;

        BeginObject(pageId);
        WriteAscii("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 " + PageWidth + " " + PageHeight +
          "] /Contents " + contentsId + " 0 R /Resources << /Font << /F1 " + firstFontId +
          " 0 R /F2 " + boldFontId + " 0 R >> >> >>\n");
        EndObject();

        byte[] streamBytes = BuildContentStream(pages[i]);
        BeginObject(contentsId);
        WriteAscii("<< /Length " + streamBytes.Length + " >>\nstream\n");
        w.Write(streamBytes);
        WriteAscii("endstream\n");
        EndObject();
      }

      // Fonts
      BeginObject(firstFontId);
      WriteAscii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\n");
      EndObject();

      BeginObject(boldFontId);
      WriteAscii("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\n");
      EndObject();

      // xref
      long xrefOff = w.BaseStream.Position;
      WriteAscii("xref\n0 " + (boldFontId + 1) + "\n");
      WriteAscii("0000000000 65535 f \n");
      for (int id = 1; id <= boldFontId; id++) {
        long off = id < offsets.Count ? offsets[id] : 0;
        WriteAscii(off.ToString("D10") + " 00000 n \n");
      }

      // trailer
      WriteAscii("trailer\n<< /Size " + (boldFontId + 1) + " /Root 1 0 R >>\nstartxref\n" +
        xrefOff + "\n%%EOF\n");
    }

    private static byte[] BuildContentStream(List<Line> lines) {
      var sb = new StringBuilder();
      sb.Append("BT\n");

      int y = PageHeight - MarginTop;
      bool firstLine = true;
      int currentFontSize = 10;
      bool currentBold = false;

      foreach (var line in lines) {
        if (firstLine) {
          string fontTag = line.Bold ? "/F2" : "/F1";
          int fs = line.FontSize == 0 ? 10 : line.FontSize;
          sb.Append(fontTag).Append(' ').Append(fs).Append(" Tf\n");
          sb.Append(MarginLeft).Append(' ').Append(y).Append(" Td\n");
          currentFontSize = fs;
          currentBold = line.Bold;
          firstLine = false;
        } else {
          int fs = line.FontSize == 0 ? 10 : line.FontSize;
          bool bold = line.Bold;
          if (fs != currentFontSize || bold != currentBold) {
            string fontTag = bold ? "/F2" : "/F1";
            sb.Append(fontTag).Append(' ').Append(fs).Append(" Tf\n");
            currentFontSize = fs;
            currentBold = bold;
          }
          sb.Append("0 -").Append(LineHeight).Append(" Td\n");
          y -= LineHeight;
        }

        string safe = ToAscii(line.Text ?? string.Empty);
        sb.Append("(").Append(EscapePdfString(safe)).Append(") Tj\n");
      }

      sb.Append("ET\n");
      return Encoding.ASCII.GetBytes(sb.ToString());
    }

    private static string EscapePdfString(string text) {
      var sb = new StringBuilder(text.Length);
      foreach (char c in text) {
        if (c == '(' || c == ')' || c == '\\') sb.Append('\\').Append(c);
        else if (c == '\r') sb.Append("\\r");
        else if (c == '\n') sb.Append("\\n");
        else if (c == '\t') sb.Append("\\t");
        else sb.Append(c);
      }
      return sb.ToString();
    }

    private static string ToAscii(string text) {
      if (string.IsNullOrEmpty(text)) return text;
      var sb = new StringBuilder(text.Length);
      foreach (char c in text) {
        if (c < 128) {
          sb.Append(c);
        } else {
          switch (c) {
            case '—': sb.Append("--"); break;
            case '–': sb.Append('-'); break;
            case '×': sb.Append('x'); break;
            case '°': sb.Append("deg"); break;
            case '″': sb.Append('"'); break;
            case '\u2022': sb.Append('*'); break;
            case '\u2026': sb.Append("..."); break;
            default: sb.Append('?'); break;
          }
        }
      }
      return sb.ToString();
    }
  }
}
