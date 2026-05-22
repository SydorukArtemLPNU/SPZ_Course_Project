/*
  Combo-box item binding a plottable ISensor to a stable selection key.
  КП Сидорук А.В., КІ-304.
*/

using System;

using VMViewer.Hardware;

namespace VMViewer.GUI {

  internal sealed class SensorChartEntry {

    internal ISensor Sensor { get; private set; }

    internal string StableKey { get; private set; }

    internal static SensorChartEntry Create(ISensor sensor, string stableKey) {
      return new SensorChartEntry {
        Sensor = sensor,
        StableKey = stableKey ?? string.Empty
      };
    }

    public override string ToString() {
      string hw = Sensor != null && Sensor.Hardware != null
        ? Sensor.Hardware.Name : string.Empty;
      string name = Sensor != null ? (Sensor.Name ?? string.Empty) : string.Empty;
      if (string.IsNullOrEmpty(hw)) return name;
      if (string.IsNullOrEmpty(name)) return hw;
      return hw + " — " + name;
    }
  }
}
