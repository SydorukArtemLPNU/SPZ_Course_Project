/*
  Collects time-series plottable sensors for chart pickers (display adapters,
  linked NVAPI/ADL GPUs, monitors).
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Linq;

using VMViewer.Hardware;
using VMViewer.Hardware.Display;

namespace VMViewer.GUI {

  internal static class SensorPlotCatalog {

    public static bool IsPlottable(ISensor sensor) {
      if (sensor == null) return false;
      switch (sensor.SensorType) {
        case SensorType.Control:
        case SensorType.Flow:
        case SensorType.Level:
          return false;
        default:
          return true;
      }
    }

    public static List<SensorChartEntry> ForAdapter(DisplayAdapterHardware adapter,
      IEnumerable<IHardware> allHardware) {

      var entries = new List<SensorChartEntry>();
      if (adapter == null) return entries;

      foreach (ISensor s in adapter.Sensors) {
        if (!IsPlottable(s)) continue;
        entries.Add(SensorChartEntry.Create(s,
          "A:" + adapter.Identifier + "|" + s.Identifier));
      }

      IHardware linked = FindLinkedGpu(adapter, allHardware);
      if (linked != null) {
        foreach (ISensor s in linked.Sensors) {
          if (!IsPlottable(s)) continue;
          entries.Add(SensorChartEntry.Create(s,
            "G:" + linked.Identifier + "|" + s.Identifier));
        }
      }

      SortEntries(entries);
      return entries;
    }

    public static List<SensorChartEntry> ForSensorsPage(
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors,
      IEnumerable<IHardware> allHardware) {

      var entries = new List<SensorChartEntry>();
      var linkedGpus = new HashSet<string>();

      if (adapters != null) {
        foreach (var a in adapters) {
          foreach (ISensor s in a.Sensors) {
            if (!IsPlottable(s)) continue;
            entries.Add(SensorChartEntry.Create(s,
              "A:" + a.Identifier + "|" + s.Identifier));
          }
          IHardware linked = FindLinkedGpu(a, allHardware);
          if (linked == null) continue;
          string gid = linked.Identifier.ToString();
          if (!linkedGpus.Add(gid)) continue;
          foreach (ISensor s in linked.Sensors) {
            if (!IsPlottable(s)) continue;
            entries.Add(SensorChartEntry.Create(s,
              "G:" + linked.Identifier + "|" + s.Identifier));
          }
        }
      }

      if (monitors != null) {
        foreach (var m in monitors) {
          foreach (ISensor s in m.Sensors) {
            if (!IsPlottable(s)) continue;
            entries.Add(SensorChartEntry.Create(s,
              "M:" + m.Identifier + "|" + s.Identifier));
          }
        }
      }
      SortEntries(entries);
      return entries;
    }

    public static int PreferDefaultIndex(IList<SensorChartEntry> entries) {
      if (entries == null || entries.Count == 0) return -1;

      int temp = IndexFirst(entries, SensorType.Temperature,
        n => n.IndexOf("Core", StringComparison.OrdinalIgnoreCase) >= 0);
      if (temp >= 0) return temp;

      temp = IndexFirst(entries, SensorType.Temperature, null);
      if (temp >= 0) return temp;

      int load = IndexFirst(entries, SensorType.Load,
        n => n.IndexOf("Core", StringComparison.OrdinalIgnoreCase) >= 0);
      if (load >= 0) return load;

      for (int i = 0; i < entries.Count; i++) {
        string n = entries[i].Sensor != null ? (entries[i].Sensor.Name ?? "") : "";
        if (n.IndexOf("Refresh", StringComparison.OrdinalIgnoreCase) >= 0 &&
            n.IndexOf("Hz", StringComparison.OrdinalIgnoreCase) >= 0)
          return i;
      }

      return 0;
    }

    public static IHardware FindLinkedGpu(DisplayAdapterHardware adapter,
      IEnumerable<IHardware> hardware) {

      if (adapter == null || hardware == null) return null;

      string adapterName = Normalize(adapter.Name);
      IHardware vendorMatch = null;
      var gpus = new List<IHardware>();

      foreach (var h in hardware) {
        if (h.HardwareType != HardwareType.GpuNvidia &&
            h.HardwareType != HardwareType.GpuAti)
          continue;

        gpus.Add(h);
        string gpuName = Normalize(h.Name);
        if (gpuName.Length > 0 && adapterName.Length > 0) {
          if (adapterName.IndexOf(gpuName, StringComparison.OrdinalIgnoreCase) >= 0 ||
              gpuName.IndexOf(adapterName, StringComparison.OrdinalIgnoreCase) >= 0)
            return h;
        }

        uint? ven = adapter.Pci.HasValue ? (uint?)adapter.Pci.VendorId :
          (adapter.Dxgi.HasValue ? adapter.Dxgi.Value.VendorId : (uint?)null);
        if (ven.HasValue) {
          if (ven.Value == 0x10DE && h.HardwareType == HardwareType.GpuNvidia)
            vendorMatch = h;
          if (ven.Value == 0x1002 && h.HardwareType == HardwareType.GpuAti)
            vendorMatch = h;
        }
      }

      if (gpus.Count == 1) return gpus[0];
      return vendorMatch;
    }

    private static int IndexFirst(IList<SensorChartEntry> entries, SensorType type,
      Func<string, bool> nameFilter) {

      for (int i = 0; i < entries.Count; i++) {
        ISensor s = entries[i].Sensor;
        if (s == null || s.SensorType != type) continue;
        if (nameFilter != null) {
          string n = s.Name ?? string.Empty;
          if (!nameFilter(n)) continue;
        }
        return i;
      }
      return -1;
    }

    private static void SortEntries(List<SensorChartEntry> entries) {
      entries.Sort((a, b) => string.Compare(
        a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase));
    }

    private static string Normalize(string text) {
      if (string.IsNullOrWhiteSpace(text)) return string.Empty;
      return text.Trim();
    }
  }
}
