/*
  Sensors navigation page: combo + live chart (Sensor.Values ring buffer)
  stacked above the existing PropertyListView table.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Text;
using System.Windows.Forms;

using VMViewer.Hardware;
using VMViewer.Hardware.Display;

namespace VMViewer.GUI {

  internal class SensorsDashboardPanel : UserControl {

    private SplitContainer split;
    private SensorChartSection chartSection;
    private PropertyListView listView;
    private bool splitDistanceApplied;
    private string lastCatalogFingerprint;

    public PropertyListView SensorsPropertyList {
      get { return listView; }
    }

    public SensorsDashboardPanel() {
      Dock = DockStyle.Fill;

      listView = new PropertyListView { Dock = DockStyle.Fill };
      chartSection = new SensorChartSection { Dock = DockStyle.Fill };

      split = new SplitContainer {
        Dock = DockStyle.Fill,
        Orientation = Orientation.Horizontal
      };
      split.Panel1.Controls.Add(chartSection);
      split.Panel2.Controls.Add(listView);
      Controls.Add(split);

      Load += SensorsDashboard_HandleLoad;
      split.SizeChanged += (_, __) => TryApplySplitDistance();
    }

    private void SensorsDashboard_HandleLoad(object sender, EventArgs e) {
      if (!TryApplySplitDistance())
        BeginInvoke(new Action(() => TryApplySplitDistance()));
    }

    private bool TryApplySplitDistance() {
      if (splitDistanceApplied || split == null) return splitDistanceApplied;

      int h = split.Height;
      int sw = split.SplitterWidth;
      if (h <= sw + 2) return false;

      const int desiredP1Min = 220;
      const int desiredP2Min = 180;

      int maxSum = h - sw;
      int p1Min = Math.Min(desiredP1Min, Math.Max(40, maxSum / 5));
      int p2Min = Math.Min(desiredP2Min, Math.Max(80, maxSum - p1Min));
      if (p1Min + p2Min > maxSum) {
        p2Min = Math.Max(0, maxSum - p1Min);
        if (p1Min + p2Min > maxSum)
          p1Min = Math.Max(0, maxSum - p2Min);
      }

      try {
        split.Panel1MinSize = p1Min;
        split.Panel2MinSize = p2Min;
      } catch (InvalidOperationException) {
        return false;
      }

      try {
        int minD = p1Min;
        int maxD = h - p2Min - sw;
        if (maxD < minD) maxD = minD;
        int d = Math.Max(minD, Math.Min(maxD,
          Math.Max(228, Math.Min(380, (int)(h * 0.40)))));
        split.SplitterDistance = d;
        splitDistanceApplied = true;
      } catch {
        splitDistanceApplied = false;
        return false;
      }
      return true;
    }

    public void EnsureCatalog(IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors,
      IEnumerable<IHardware> allHardware) {

      string fp = BuildFingerprint(adapters, monitors, allHardware);
      if (string.Equals(fp, lastCatalogFingerprint, StringComparison.Ordinal))
        return;

      lastCatalogFingerprint = fp;
      var entries = SensorPlotCatalog.ForSensorsPage(adapters, monitors, allHardware);
      chartSection.SetCatalog(entries, preserveSelection: true);
      chartSection.ApplyLocalization();
    }

    private static string BuildFingerprint(
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors,
      IEnumerable<IHardware> allHardware) {

      var sb = new StringBuilder(256);
      if (adapters != null) {
        sb.Append('A').Append(adapters.Count);
        foreach (var a in adapters) {
          sb.Append('|').Append(a.Identifier).Append(':').Append(a.Sensors.Length);
          var g = SensorPlotCatalog.FindLinkedGpu(a, allHardware);
          sb.Append(':').Append(g != null ? g.Sensors.Length : 0);
        }
      } else sb.Append("A0");

      if (monitors != null) {
        sb.Append('M').Append(monitors.Count);
        foreach (var m in monitors) {
          sb.Append('|').Append(m.Identifier).Append(':').Append(m.Sensors.Length);
        }
      } else sb.Append("M0");

      return sb.ToString();
    }

    public void RefreshChartVisual() {
      chartSection.RefreshChart();
    }

    public void ApplyLocalizationToLabels() {
      chartSection.ApplyLocalization();
    }
  }
}
