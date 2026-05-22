/*
  Display-adapter detail: live chart (temperature, load, …) above the static
  property list (AIDA64-style).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

using VMViewer.Hardware;
using VMViewer.Hardware.Display;

namespace VMViewer.GUI {

  internal class GpuDetailPanel : UserControl {

    private readonly SplitContainer split;
    private readonly SensorChartSection chartSection;
    private readonly PropertyListView propertyList;
    private bool splitDistanceApplied;
    private DisplayAdapterHardware boundAdapter;
    private string lastCatalogFingerprint;

    public PropertyListView PropertyList {
      get { return propertyList; }
    }

    public GpuDetailPanel() {
      Dock = DockStyle.Fill;

      propertyList = new PropertyListView { Dock = DockStyle.Fill };
      chartSection = new SensorChartSection { Dock = DockStyle.Fill };

      split = new SplitContainer {
        Dock = DockStyle.Fill,
        Orientation = Orientation.Horizontal
      };
      split.Panel1.Controls.Add(chartSection);
      split.Panel2.Controls.Add(propertyList);
      Controls.Add(split);

      Load += GpuDetailPanel_HandleLoad;
      split.SizeChanged += (_, __) => TryApplySplitDistance();
    }

    public void Bind(DisplayAdapterHardware adapter,
      IEnumerable<IHardware> allHardware) {

      if (adapter == null) return;

      bool adapterChanged = !ReferenceEquals(boundAdapter, adapter);
      boundAdapter = adapter;

      if (adapterChanged) {
        CategoryViews.BuildGpuView(propertyList, adapter);
        propertyList.AdjustColumnWidths();
      }

      string fp = BuildFingerprint(adapter, allHardware);
      if (!adapterChanged &&
          string.Equals(fp, lastCatalogFingerprint, StringComparison.Ordinal)) {
        chartSection.RefreshChart();
        return;
      }

      lastCatalogFingerprint = fp;
      var entries = SensorPlotCatalog.ForAdapter(adapter, allHardware);
      chartSection.SetCatalog(entries, preserveSelection: !adapterChanged);
      chartSection.ApplyLocalization();
    }

    public void RefreshLive() {
      if (boundAdapter != null)
        CategoryViews.RefreshGpuLiveValues(propertyList, boundAdapter);
      chartSection.RefreshChart();
    }

    private static string BuildFingerprint(DisplayAdapterHardware adapter,
      IEnumerable<IHardware> allHardware) {

      if (adapter == null) return string.Empty;
      var linked = SensorPlotCatalog.FindLinkedGpu(adapter, allHardware);
      int gpuSensorCount = linked != null ? linked.Sensors.Length : 0;
      return adapter.Identifier + ":" + adapter.Sensors.Length + ":" +
        (linked != null ? linked.Identifier.ToString() : "") + ":" +
        gpuSensorCount;
    }

    private void GpuDetailPanel_HandleLoad(object sender, EventArgs e) {
      if (!TryApplySplitDistance())
        BeginInvoke(new Action(() => TryApplySplitDistance()));
    }

    private bool TryApplySplitDistance() {
      if (splitDistanceApplied || split == null) return splitDistanceApplied;

      int h = split.Height;
      int sw = split.SplitterWidth;
      if (h <= sw + 2) return false;

      const int desiredP1Min = 200;
      const int desiredP2Min = 160;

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
          Math.Max(200, Math.Min(340, (int)(h * 0.38)))));
        split.SplitterDistance = d;
        splitDistanceApplied = true;
      } catch {
        splitDistanceApplied = false;
        return false;
      }
      return true;
    }
  }
}
