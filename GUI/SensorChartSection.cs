/*
  Reusable chart + sensor picker strip (used on Sensors and GPU detail pages).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using VMViewer.Utilities.Localization;

namespace VMViewer.GUI {

  internal class SensorChartSection : UserControl {

    private readonly ComboBox picker;
    private readonly SensorHistoryChart chart;
    private readonly Label sectionHeading;
    private readonly Label pickerCaption;
    private string lastStablePickKey;

    public SensorChartSection() {
      Dock = DockStyle.Fill;

      chart = new SensorHistoryChart { Dock = DockStyle.Fill };

      picker = new ComboBox {
        DropDownStyle = ComboBoxStyle.DropDownList,
        Dock = DockStyle.Top,
        Height = 26,
        IntegralHeight = false
      };
      picker.SelectedIndexChanged += (_, __) => ApplyPickerSelection();

      sectionHeading = new Label {
        Dock = DockStyle.Top,
        AutoSize = false,
        Height = 26,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(0, 6, 0, 2),
        Font = new Font("Segoe UI", 9f, FontStyle.Bold),
        Tag = "GroupPlot",
        Text = Fallback("GroupPlot", "Real-time Plot")
      };
      pickerCaption = new Label {
        Dock = DockStyle.Top,
        AutoSize = false,
        Height = 22,
        TextAlign = ContentAlignment.MiddleLeft,
        Padding = new Padding(0, 6, 0, 2),
        Font = new Font("Segoe UI", 9f, FontStyle.Regular),
        Tag = "SensorsChartPicker",
        Text = Fallback("SensorsChartPicker", "Plot sensor:")
      };

      Controls.Add(chart);
      Controls.Add(picker);
      Controls.Add(pickerCaption);
      Controls.Add(sectionHeading);

      ThemeManager.ThemeChanged += OnThemeChanged;
      Disposed += (_, __) => ThemeManager.ThemeChanged -= OnThemeChanged;
      ApplyPalette();
    }

    public SensorHistoryChart Chart {
      get { return chart; }
    }

    public void SetCatalog(IList<SensorChartEntry> entries, bool preserveSelection) {
      string preserveKey = preserveSelection ? lastStablePickKey : null;
      Populate(entries, preserveKey);
    }

    public void RefreshChart() {
      chart.Invalidate();
    }

    public void ApplyLocalization() {
      sectionHeading.Text = Fallback("GroupPlot", "Real-time Plot");
      pickerCaption.Text = Fallback("SensorsChartPicker", "Plot sensor:");
    }

    private void OnThemeChanged(object sender, EventArgs e) {
      ApplyPalette();
    }

    private void ApplyPalette() {
      ThemePalette p = ThemeManager.CurrentPalette;
      BackColor = p.Background;
      sectionHeading.ForeColor = p.Foreground;
      pickerCaption.ForeColor = p.Foreground;
      picker.BackColor = p.Surface;
      picker.ForeColor = p.Foreground;
      chart.Invalidate();
    }

    private void Populate(IList<SensorChartEntry> entries, string preserveKey) {
      picker.BeginUpdate();
      try {
        picker.Items.Clear();
        if (entries != null) {
          foreach (var e in entries) picker.Items.Add(e);
        }

        int choose = SensorPlotCatalog.PreferDefaultIndex(entries);
        if (!string.IsNullOrEmpty(preserveKey)) {
          int ix = IndexOfKey(entries, preserveKey);
          if (ix >= 0) choose = ix;
        }

        if (choose >= 0 && choose < picker.Items.Count)
          picker.SelectedIndex = choose;
        else if (picker.Items.Count > 0)
          picker.SelectedIndex = 0;
        else {
          picker.SelectedIndex = -1;
          chart.Sensor = null;
        }
      } finally {
        picker.EndUpdate();
      }

      chart.Invalidate();
    }

    private static int IndexOfKey(IList<SensorChartEntry> entries, string key) {
      if (entries == null || string.IsNullOrEmpty(key)) return -1;
      for (int i = 0; i < entries.Count; i++) {
        if (string.Equals(entries[i].StableKey, key, StringComparison.Ordinal))
          return i;
      }
      return -1;
    }

    private void ApplyPickerSelection() {
      if (!(picker.SelectedItem is SensorChartEntry entry)) {
        chart.Sensor = null;
        return;
      }
      chart.Sensor = entry.Sensor;
      lastStablePickKey = entry.StableKey;
    }

    private static string Fallback(string key, string def) {
      string s = Strings.ResourceManager.GetString(key,
        LocalizationManager.CurrentCulture);
      return string.IsNullOrEmpty(s) ? def : s;
    }
  }
}
