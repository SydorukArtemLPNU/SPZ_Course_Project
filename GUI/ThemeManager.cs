/*
  Light/Dark theme manager — applies a palette to a root Control tree and
  persists the choice through PersistentSettings.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Drawing;
using System.Windows.Forms;

namespace VMViewer.GUI {

  public enum AppTheme { Light, Dark }

  public class ThemePalette {
    public Color Background { get; set; }
    public Color Surface { get; set; }
    public Color Foreground { get; set; }
    public Color Muted { get; set; }
    public Color Accent { get; set; }
    public Color GridLine { get; set; }
    public Color Border { get; set; }
  }

  public static class ThemeManager {

    public const string SettingKey = "ui.theme";

    public static event EventHandler ThemeChanged;

    public static AppTheme CurrentTheme { get; private set; } = AppTheme.Light;

    public static ThemePalette CurrentPalette {
      get { return CurrentTheme == AppTheme.Dark ? Dark() : Light(); }
    }

    public static ThemePalette Light() {
      return new ThemePalette {
        Background = SystemColors.Control,
        Surface = SystemColors.Window,
        Foreground = SystemColors.ControlText,
        Muted = SystemColors.GrayText,
        Accent = Color.FromArgb(0, 120, 215),
        GridLine = Color.FromArgb(232, 232, 232),
        Border = SystemColors.ControlDark
      };
    }

    public static ThemePalette Dark() {
      return new ThemePalette {
        Background = Color.FromArgb(32, 32, 36),
        Surface = Color.FromArgb(45, 45, 50),
        Foreground = Color.FromArgb(232, 232, 235),
        Muted = Color.FromArgb(160, 160, 165),
        Accent = Color.FromArgb(94, 156, 235),
        GridLine = Color.FromArgb(70, 70, 76),
        Border = Color.FromArgb(80, 80, 86)
      };
    }

    public static void ApplyFromSettings(PersistentSettings settings) {
      string code = settings != null
        ? settings.GetValue(SettingKey, "Light")
        : "Light";
      CurrentTheme = string.Equals(code, "Dark", StringComparison.OrdinalIgnoreCase)
        ? AppTheme.Dark : AppTheme.Light;
    }

    public static void Set(AppTheme theme, PersistentSettings settings) {
      if (CurrentTheme == theme) return;
      CurrentTheme = theme;
      if (settings != null) {
        settings.SetValue(SettingKey, theme.ToString());
      }
      var handler = ThemeChanged;
      if (handler != null) handler(null, EventArgs.Empty);
    }

    public static void Apply(Control root) {
      if (root == null) return;
      var p = CurrentPalette;
      ApplyRecursive(root, p);
    }

    private static void ApplyRecursive(Control c, ThemePalette p) {
      if (c is Form) {
        c.BackColor = p.Background;
        c.ForeColor = p.Foreground;
      } else if (c is TabControl tc) {
        tc.BackColor = p.Background;
        tc.ForeColor = p.Foreground;
      } else if (c is TabPage tp) {
        tp.BackColor = p.Background;
        tp.ForeColor = p.Foreground;
      } else if (c is GroupBox gb) {
        gb.BackColor = p.Background;
        gb.ForeColor = p.Foreground;
      } else if (c is DataGridView dgv) {
        dgv.BackgroundColor = p.Surface;
        dgv.GridColor = p.GridLine;
        dgv.DefaultCellStyle.BackColor = p.Surface;
        dgv.DefaultCellStyle.ForeColor = p.Foreground;
        dgv.DefaultCellStyle.SelectionBackColor = p.Accent;
        dgv.DefaultCellStyle.SelectionForeColor = Color.White;
        dgv.ColumnHeadersDefaultCellStyle.BackColor = p.Background;
        dgv.ColumnHeadersDefaultCellStyle.ForeColor = p.Foreground;
        dgv.EnableHeadersVisualStyles = false;
        dgv.AlternatingRowsDefaultCellStyle.BackColor =
          CurrentTheme == AppTheme.Dark
            ? Color.FromArgb(50, 50, 55)
            : Color.FromArgb(248, 248, 248);
      } else if (c is TreeView tv) {
        tv.BackColor = p.Surface;
        tv.ForeColor = p.Foreground;
      } else if (c is ListView lv) {
        lv.BackColor = p.Surface;
        lv.ForeColor = p.Foreground;
      } else if (c is StatusStrip ss) {
        ss.BackColor = p.Background;
        ss.ForeColor = p.Foreground;
      } else if (c is ToolStrip ts) {
        ts.BackColor = p.Background;
        ts.ForeColor = p.Foreground;
      } else if (c is Button btn) {
        btn.BackColor = p.Background;
        btn.ForeColor = p.Foreground;
        btn.FlatStyle = FlatStyle.System;
      } else if (c is Label || c is CheckBox || c is RadioButton || c is LinkLabel ||
                 c is ComboBox || c is NumericUpDown || c is TextBox) {
        c.BackColor = c is TextBox || c is ComboBox || c is NumericUpDown
          ? p.Surface : p.Background;
        c.ForeColor = p.Foreground;
      } else {
        c.BackColor = p.Background;
        c.ForeColor = p.Foreground;
      }

      foreach (Control child in c.Controls) {
        ApplyRecursive(child, p);
      }
    }
  }
}
