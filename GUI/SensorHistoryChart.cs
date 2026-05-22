/*
  Draws ISensor.Values (ring buffer aggregated in Sensor.cs) as a time-series
  line plot using theme colours — no charting NuGet deps (GDI+, .NET 4.5).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Linq;
using System.Windows.Forms;

using VMViewer.Hardware;

namespace VMViewer.GUI {

  internal class SensorHistoryChart : System.Windows.Forms.Control {

    private ISensor sensor;

    public SensorHistoryChart() {
      SetStyle(ControlStyles.AllPaintingInWmPaint |
        ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
        ControlStyles.ResizeRedraw, true);
      TabStop = false;
      ThemeManager.ThemeChanged += OnThemeChanged;
      Disposed += (_, __) => ThemeManager.ThemeChanged -= OnThemeChanged;
    }

    public ISensor Sensor {
      get { return sensor; }
      set {
        sensor = value;
        Invalidate();
      }
    }

    private void OnThemeChanged(object sender, EventArgs e) {
      if (IsHandleCreated) Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) {
      base.OnPaint(e);
      var g = e.Graphics;
      g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
      g.SmoothingMode = SmoothingMode.AntiAlias;
      ThemePalette palette = ThemeManager.CurrentPalette;

      Rectangle bounds = ClientRectangle;
      using (Brush bg = new SolidBrush(palette.Surface))
        g.FillRectangle(bg, bounds);
      using (Pen edge = new Pen(palette.Border))
        g.DrawRectangle(edge, 0, 0, bounds.Width - 1, bounds.Height - 1);

      if (sensor == null) {
        DrawBanner(g, palette.Muted,
          Fallback("SensorsChartPickSensor", "Select a sensor in the list above."));
        return;
      }

      var samples = new List<Tuple<DateTime, float>>(64);
      foreach (SensorValue sv in sensor.Values) {
        if (float.IsNaN(sv.Value) || float.IsInfinity(sv.Value))
          continue;
        samples.Add(Tuple.Create(sv.Time.ToLocalTime(), sv.Value));
      }

      string unit = CategoryViews.FormatSensorAxisUnit(sensor).TrimStart();

      string head = sensor.Name ?? string.Empty;
      if (sensor.Value.HasValue)
        head += "  •  " + sensor.Value.Value.ToString("0.###",
          System.Globalization.CultureInfo.InvariantCulture) +
          CategoryViews.FormatSensorAxisUnit(sensor);

      if (samples.Count < 2) {
        DrawHeader(g, palette, bounds, head);
        DrawBanner(g, palette.Muted,
          Fallback("SensorsChartWaiting",
            "Collecting history… (values appear after several refresh cycles)"),
          forceBelowHeader: true);
        return;
      }

      DrawHeader(g, palette, bounds, head);

      DateTime t0 = samples.First().Item1;
      DateTime t1 = samples.Last().Item1;
      double spanSec = Math.Max((t1 - t0).TotalSeconds, 1e-4);

      float vmin = samples.Min(q => q.Item2);
      float vmax = samples.Max(q => q.Item2);
      float pad = Math.Max((vmax - vmin) * 0.12f, 1e-3f);
      vmin -= pad;
      vmax += pad;
      if (Math.Abs(vmax - vmin) < 1e-6f) {
        vmin -= 0.5f;
        vmax += 0.5f;
      }

      const int padL = 52;
      const int padR = 10;
      const int padT = 36;
      const int padB = 26;

      Rectangle plot = Rectangle.FromLTRB(
        padL, padT, Math.Max(padL + 4, bounds.Right - padR),
        Math.Max(padT + 4, bounds.Bottom - padB));

      Color plotBg = PlotBackground(palette);
      using (Brush plotBrush = new SolidBrush(plotBg))
        g.FillRectangle(plotBrush, plot);

      DrawGrid(g, palette, plot, plotBg);
      DrawAxisTicks(g, palette, plot, vmin, vmax, unit, sensor);

      Color lineColor = LineColorFor(sensor, palette);
      var path = new GraphicsPath(FillMode.Winding);
      bool firstPt = true;
      PointF last = PointF.Empty;
      foreach (var q in samples) {
        float nx = plot.Left + (float)((q.Item1 - t0).TotalSeconds / spanSec * plot.Width);
        float ny = plot.Bottom -
          (float)((q.Item2 - vmin) / (double)(vmax - vmin)) * plot.Height;
        nx = Math.Max(plot.Left, Math.Min(plot.Right, nx));
        ny = Math.Max(plot.Top, Math.Min(plot.Bottom, ny));

        var ptf = new PointF(nx, ny);
        if (firstPt) {
          path.StartFigure();
          path.AddLine(plot.Left + 1, ny, ptf.X, ny);
          firstPt = false;
        } else
          path.AddLine(last.X, last.Y, ptf.X, ptf.Y);
        last = ptf;
      }
      path.AddLine(last.X, last.Y, plot.Right - 1, last.Y);
      path.AddLine(plot.Right - 1, plot.Bottom, plot.Left + 1, plot.Bottom);
      path.CloseFigure();

      using (Brush fillBrush = new SolidBrush(Color.FromArgb(
        ThemeManager.CurrentTheme == AppTheme.Dark ? 70 : 55, lineColor)))
        g.FillPath(fillBrush, path);

      using (Pen linePen = new Pen(lineColor, 2f))
        g.DrawLines(linePen, PathPoints(samples, t0, spanSec, vmin, vmax, plot));

      string tLbl = LeftLabel(t0) + " … " + LeftLabel(t1);
      using (var f = new Font(Font.FontFamily, 8.25f, Font.Style))
      using (var br = new SolidBrush(palette.Muted))
        g.DrawString(tLbl, f, br, plot.Left,
          bounds.Bottom - padB + 5);
    }

    private static PointF[] PathPoints(List<Tuple<DateTime, float>> samples,
      DateTime t0, double spanSec, float vmin, float vmax, Rectangle plot) {

      var pts = new PointF[samples.Count];
      for (int i = 0; i < samples.Count; i++) {
        DateTime tt = samples[i].Item1;
        float val = samples[i].Item2;
        float nx = plot.Left +
          (float)((tt - t0).TotalSeconds / spanSec * plot.Width);
        float ny = plot.Bottom -
          (float)((val - vmin) / (double)(vmax - vmin)) * plot.Height;
        pts[i] = new PointF(nx, ny);
      }
      return pts;
    }

    private static Color PlotBackground(ThemePalette palette) {
      if (ThemeManager.CurrentTheme == AppTheme.Dark)
        return Color.FromArgb(14, 18, 14);
      return Color.FromArgb(
        Math.Max(0, palette.Surface.R - 6),
        Math.Max(0, palette.Surface.G - 6),
        Math.Max(0, palette.Surface.B - 6));
    }

    private static Color LineColorFor(ISensor sensor, ThemePalette palette) {
      if (sensor == null) return palette.Accent;
      bool dark = ThemeManager.CurrentTheme == AppTheme.Dark;
      switch (sensor.SensorType) {
        case SensorType.Temperature:
          return dark ? Color.FromArgb(96, 220, 112) : Color.FromArgb(0, 150, 64);
        case SensorType.Load:
        case SensorType.Control:
          return dark ? Color.FromArgb(240, 200, 64) : Color.FromArgb(200, 140, 0);
        case SensorType.Fan:
          return dark ? Color.FromArgb(120, 200, 255) : Color.FromArgb(0, 110, 200);
        case SensorType.Clock:
          return dark ? Color.FromArgb(180, 140, 255) : Color.FromArgb(100, 60, 200);
        case SensorType.Power:
          return dark ? Color.FromArgb(255, 140, 100) : Color.FromArgb(200, 80, 40);
        default:
          return palette.Accent;
      }
    }

    private static string AxisTitle(ISensor sensor, string unitSuffix) {
      if (sensor == null) return string.Empty;
      string unit = unitSuffix ?? string.Empty;
      switch (sensor.SensorType) {
        case SensorType.Temperature:
          return string.IsNullOrEmpty(unit) ? "Temperature" : "Temperature, " + unit;
        case SensorType.Load:
          return "Load, %";
        case SensorType.Fan:
          return "Fan speed, RPM";
        case SensorType.Clock:
          return string.IsNullOrEmpty(unit) ? "Clock" : "Clock, " + unit;
        case SensorType.Power:
          return string.IsNullOrEmpty(unit) ? "Power" : "Power, " + unit;
        default:
          return string.IsNullOrEmpty(unit) ? (sensor.Name ?? "Value")
            : (sensor.Name ?? "Value") + ", " + unit;
      }
    }

    private void DrawGrid(Graphics g, ThemePalette palette, Rectangle plot,
      Color plotBg) {

      Color gridColor = ThemeManager.CurrentTheme == AppTheme.Dark
        ? Color.FromArgb(42, 88, 48) : palette.GridLine;
      using (Pen grid = new Pen(gridColor)) {
        for (int i = 1; i <= 4; i++) {
          int y = plot.Top + (plot.Height * i / 5);
          g.DrawLine(grid, plot.Left, y, plot.Right, y);
        }
        for (int j = 1; j <= 4; j++) {
          int x = plot.Left + (plot.Width * j / 5);
          g.DrawLine(grid, x, plot.Top, x, plot.Bottom);
        }
      }
      using (Pen axis = new Pen(
        ThemeManager.CurrentTheme == AppTheme.Dark
          ? Color.FromArgb(60, 120, 68) : palette.Border))
        g.DrawRectangle(axis, plot.Left, plot.Top, plot.Width - 1, plot.Height - 1);
    }

    private static void DrawAxisTicks(Graphics g, ThemePalette palette,
      Rectangle plot, float vmin, float vmax, string unitSuffix, ISensor sensor) {

      using (var f = new Font("Segoe UI", 8f, FontStyle.Regular))
        using (var valBr = new SolidBrush(palette.Foreground))
      using (var sf = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center }) {

        string fmt = vmax - vmin > 120 ? "0" :
          vmax - vmin > 15 ? "0.#" :
          vmax - vmin > 3 ? "0.##" : "0.###";

        for (int i = 0; i <= 4; i++) {
          float frac = i / 4f;
          float v = vmin + (vmax - vmin) * (1f - frac);
          string text = v.ToString(fmt,
            System.Globalization.CultureInfo.InvariantCulture);
          int y = plot.Top + (int)(plot.Height * frac);
          g.DrawString(text + (unitSuffix.Length > 0 ? " " + unitSuffix : ""),
            f, valBr,
            new RectangleF(plot.Left - 50, y - 10, 48, 20), sf);
        }

        string yTitle = AxisTitle(sensor, unitSuffix);
        if (yTitle.Length > 0) {
          using (var titleFont = new Font("Segoe UI", 8.25f, FontStyle.Regular))
          using (var titleBr = new SolidBrush(palette.Muted)) {
            g.DrawString(yTitle, titleFont, titleBr,
              plot.Left, plot.Top - 14);
          }
        }
      }
    }

    private void DrawHeader(Graphics g, ThemePalette p, Rectangle bounds, string text) {
      using (var f = new Font(Font.FontFamily ?? SystemFonts.MessageBoxFont.FontFamily, 9f, FontStyle.Regular))
      using (var br = new SolidBrush(p.Foreground)) {
        g.DrawString(text, f, br, new RectangleF(12, 8,
          bounds.Width - 24, 24));
      }
    }

    private void DrawBanner(Graphics g, Color c, string message,
      bool forceBelowHeader = false) {

      using (var f = new Font(Font.FontFamily ?? SystemFonts.MessageBoxFont.FontFamily, 9f, FontStyle.Italic))
      using (var br = new SolidBrush(c)) {
        var sz = g.MeasureString(message, f,
          new SizeF(ClientRectangle.Width - 40, ClientRectangle.Height - 40));
        float x = (ClientRectangle.Width - sz.Width) / 2f;
        float y = (ClientRectangle.Height - sz.Height) / 2f;
        if (float.IsNaN(x) || float.IsInfinity(x)) x = 14;
        if (float.IsNaN(y) || float.IsInfinity(y)) y = 14;
        if (forceBelowHeader) y = Math.Max(y, 52);
        else y = Math.Max(y, 40);
        g.DrawString(message, f, br, x, y);
      }
    }

    private static string LeftLabel(DateTime dt) =>
      dt.ToString("HH:mm:ss", System.Globalization.CultureInfo.CurrentCulture);

    private static string Fallback(string key, string def) {
      string s = VMViewer.Utilities.Localization.Strings.ResourceManager.GetString(key,
        VMViewer.Utilities.Localization.LocalizationManager.CurrentCulture);
      return string.IsNullOrEmpty(s) ? def : s;
    }
  }
}
