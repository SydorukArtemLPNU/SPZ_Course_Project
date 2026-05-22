/*
  Fullscreen monitor diagnostics with test patterns + hotkeys.
  Used by the Diagnostics tab to evaluate panel uniformity, geometry,
  contrast and stuck pixels.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace VMViewer.GUI {

  internal class MonitorDiagnosticsForm : Form {

    private enum Pattern {
      SolidWhite,
      SolidBlack,
      SolidRed,
      SolidGreen,
      SolidBlue,
      GrayscaleGradient,
      GrayscaleSteps,
      Checkerboard,
      GeometryGrid,
      ColorBars,
      StuckPixels
    }

    private static readonly string[] PatternLabels = {
      "1. Solid White",
      "2. Solid Black",
      "3. Solid Red",
      "4. Solid Green",
      "5. Solid Blue",
      "6. Gray Gradient",
      "7. Contrast Steps",
      "8. Checkerboard",
      "9. Geometry Grid",
      "0. Color Bars",
      "P. Stuck Pixels"
    };

    private int patternIndex;
    private bool showOverlay = true;

    public MonitorDiagnosticsForm() {
      Text = "Monitor Diagnostics";
      BackColor = Color.Black;
      DoubleBuffered = true;
      KeyPreview = true;
      WindowState = FormWindowState.Maximized;
      FormBorderStyle = FormBorderStyle.None;
      TopMost = true;
      Cursor.Hide();
    }

    protected override void OnFormClosed(FormClosedEventArgs e) {
      base.OnFormClosed(e);
      Cursor.Show();
    }

    protected override void OnKeyDown(KeyEventArgs e) {
      base.OnKeyDown(e);

      switch (e.KeyCode) {
        case Keys.Escape:
        case Keys.Q:
          Close();
          return;
        case Keys.Right:
        case Keys.Space:
        case Keys.Down:
          patternIndex = (patternIndex + 1) % PatternLabels.Length;
          break;
        case Keys.Left:
        case Keys.Up:
          patternIndex = (patternIndex - 1 + PatternLabels.Length) % PatternLabels.Length;
          break;
        case Keys.H:
          showOverlay = !showOverlay;
          break;
        case Keys.D1: patternIndex = (int)Pattern.SolidWhite; break;
        case Keys.D2: patternIndex = (int)Pattern.SolidBlack; break;
        case Keys.D3: patternIndex = (int)Pattern.SolidRed; break;
        case Keys.D4: patternIndex = (int)Pattern.SolidGreen; break;
        case Keys.D5: patternIndex = (int)Pattern.SolidBlue; break;
        case Keys.D6: patternIndex = (int)Pattern.GrayscaleGradient; break;
        case Keys.D7: patternIndex = (int)Pattern.GrayscaleSteps; break;
        case Keys.D8: patternIndex = (int)Pattern.Checkerboard; break;
        case Keys.D9: patternIndex = (int)Pattern.GeometryGrid; break;
        case Keys.D0: patternIndex = (int)Pattern.ColorBars; break;
        case Keys.P: patternIndex = (int)Pattern.StuckPixels; break;
        default: return;
      }

      Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e) {
      base.OnPaint(e);

      Rectangle bounds = ClientRectangle;
      Graphics g = e.Graphics;
      g.SmoothingMode = SmoothingMode.None;
      g.InterpolationMode = InterpolationMode.NearestNeighbor;

      switch ((Pattern)patternIndex) {
        case Pattern.SolidWhite: g.Clear(Color.White); break;
        case Pattern.SolidBlack: g.Clear(Color.Black); break;
        case Pattern.SolidRed: g.Clear(Color.Red); break;
        case Pattern.SolidGreen: g.Clear(Color.Lime); break;
        case Pattern.SolidBlue: g.Clear(Color.Blue); break;
        case Pattern.GrayscaleGradient: DrawGradient(g, bounds); break;
        case Pattern.GrayscaleSteps: DrawGrayscaleSteps(g, bounds); break;
        case Pattern.Checkerboard: DrawCheckerboard(g, bounds); break;
        case Pattern.GeometryGrid: DrawGrid(g, bounds); break;
        case Pattern.ColorBars: DrawColorBars(g, bounds); break;
        case Pattern.StuckPixels: DrawStuckPixels(g, bounds); break;
      }

      if (showOverlay) {
        DrawOverlayHint(g);
      }
    }

    private static void DrawGradient(Graphics g, Rectangle bounds) {
      using (var brush = new LinearGradientBrush(bounds, Color.Black, Color.White, 0f)) {
        g.FillRectangle(brush, bounds);
      }
    }

    private static void DrawGrayscaleSteps(Graphics g, Rectangle bounds) {
      const int steps = 16;
      g.Clear(Color.Black);
      float stepWidth = bounds.Width / (float)steps;
      for (int i = 0; i < steps; i++) {
        int gray = (int)Math.Round(i * 255.0 / (steps - 1));
        using (var brush = new SolidBrush(Color.FromArgb(gray, gray, gray))) {
          g.FillRectangle(brush, i * stepWidth, 0, stepWidth + 1, bounds.Height);
        }
      }
      using (var font = new Font("Segoe UI", 11f))
      using (var brush = new SolidBrush(Color.Magenta)) {
        for (int i = 0; i < steps; i++) {
          int gray = (int)Math.Round(i * 255.0 / (steps - 1));
          g.DrawString(gray.ToString(), font, brush, i * stepWidth + 4, bounds.Height - 26);
        }
      }
    }

    private static void DrawCheckerboard(Graphics g, Rectangle bounds) {
      g.Clear(Color.Black);
      const int cell = 8;
      using (var brush = new SolidBrush(Color.White)) {
        for (int y = 0; y < bounds.Height; y += cell) {
          for (int x = 0; x < bounds.Width; x += cell) {
            if (((x / cell) + (y / cell)) % 2 == 0) {
              g.FillRectangle(brush, x, y, cell, cell);
            }
          }
        }
      }
    }

    private static void DrawGrid(Graphics g, Rectangle bounds) {
      g.Clear(Color.Black);
      using (var pen = new Pen(Color.White, 1f))
      using (var diagPen = new Pen(Color.FromArgb(120, Color.White), 1f)) {
        const int step = 40;
        for (int x = 0; x < bounds.Width; x += step) {
          g.DrawLine(pen, x, 0, x, bounds.Height);
        }
        for (int y = 0; y < bounds.Height; y += step) {
          g.DrawLine(pen, 0, y, bounds.Width, y);
        }
        g.DrawLine(diagPen, 0, 0, bounds.Width, bounds.Height);
        g.DrawLine(diagPen, bounds.Width, 0, 0, bounds.Height);
        g.DrawRectangle(pen, 2, 2, bounds.Width - 4, bounds.Height - 4);

        int cx = bounds.Width / 2;
        int cy = bounds.Height / 2;
        int r = Math.Min(cx, cy) - 10;
        g.DrawEllipse(pen, cx - r, cy - r, r * 2, r * 2);
      }
    }

    private static void DrawColorBars(Graphics g, Rectangle bounds) {
      Color[] colors = {
        Color.White, Color.Yellow, Color.Cyan, Color.Lime,
        Color.Magenta, Color.Red, Color.Blue, Color.Black
      };
      float w = bounds.Width / (float)colors.Length;
      for (int i = 0; i < colors.Length; i++) {
        using (var brush = new SolidBrush(colors[i])) {
          g.FillRectangle(brush, i * w, 0, w + 1, bounds.Height);
        }
      }
    }

    private static void DrawStuckPixels(Graphics g, Rectangle bounds) {
      // Cycle through R/G/B with 1 second per color so a stuck subpixel becomes
      // visible against a single primary background.
      int phase = (Environment.TickCount / 1000) % 3;
      Color c = phase == 0 ? Color.Red : phase == 1 ? Color.Lime : Color.Blue;
      g.Clear(c);
    }

    private void DrawOverlayHint(Graphics g) {
      string hint = PatternLabels[patternIndex] + "    " +
        "[1-9/0/P]: pattern    [←/→]: switch    [H]: hide hint    [Esc]: close";
      using (var font = new Font("Segoe UI", 12f, FontStyle.Bold)) {
        SizeF size = g.MeasureString(hint, font);
        var box = new RectangleF(20, ClientRectangle.Height - size.Height - 28,
          size.Width + 16, size.Height + 10);
        using (var bg = new SolidBrush(Color.FromArgb(160, 0, 0, 0))) {
          g.FillRectangle(bg, box);
        }
        using (var textBrush = new SolidBrush(Color.White)) {
          g.DrawString(hint, font, textBrush, box.X + 8, box.Y + 5);
        }
      }
    }

    private Timer animationTimer;

    protected override void OnShown(EventArgs e) {
      base.OnShown(e);
      animationTimer = new Timer { Interval = 1000 };
      animationTimer.Tick += (s, args) => {
        if ((Pattern)patternIndex == Pattern.StuckPixels) {
          Invalidate();
        }
      };
      animationTimer.Start();
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
      base.OnFormClosing(e);
      if (animationTimer != null) {
        animationTimer.Stop();
        animationTimer.Dispose();
      }
    }
  }
}
