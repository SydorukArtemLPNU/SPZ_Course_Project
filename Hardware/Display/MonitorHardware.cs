/*
  Monitor hardware — wraps MonitorDescriptor with sensors exposing physical
  size + max resolution + max refresh rate.
  КП Сидорук А.В., КІ-304.
*/

using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VMViewer.Hardware.Display {

  internal class MonitorHardware : Hardware {

    private readonly MonitorDescriptor monitor;
    private readonly Sensor diagonalSensor;
    private readonly Sensor maxWidthSensor;
    private readonly Sensor maxHeightSensor;
    private readonly Sensor preferredWidthSensor;
    private readonly Sensor preferredHeightSensor;
    private readonly Sensor maxRefreshSensor;

    public MonitorHardware(MonitorDescriptor monitor, int index, ISettings settings)
      : base(monitor.DisplayName,
             new Identifier("display", "monitor",
               index.ToString(CultureInfo.InvariantCulture)),
             settings) {

      this.monitor = monitor;

      diagonalSensor = new Sensor("Diagonal (in)", 0, SensorType.Factor, this, settings);
      maxWidthSensor = new Sensor("Physical Width (cm)", 1, SensorType.Factor, this, settings);
      maxHeightSensor = new Sensor("Physical Height (cm)", 2, SensorType.Factor, this, settings);
      preferredWidthSensor = new Sensor("Preferred Width (px)", 3, SensorType.Factor, this, settings);
      preferredHeightSensor = new Sensor("Preferred Height (px)", 4, SensorType.Factor, this, settings);
      maxRefreshSensor = new Sensor("Max Refresh (Hz)", 5, SensorType.Factor, this, settings);

      ActivateSensor(diagonalSensor);
      ActivateSensor(maxWidthSensor);
      ActivateSensor(maxHeightSensor);
      ActivateSensor(preferredWidthSensor);
      ActivateSensor(preferredHeightSensor);
      ActivateSensor(maxRefreshSensor);

      // Monitor descriptor data (physical size, EDID identity, preferred mode,
      // supported timings) is intrinsically static — captured once from EDID
      // and never changes at runtime. Populate sensors here instead of in
      // Update() to avoid wasting CPU on every poll tick.
      diagonalSensor.Value = monitor.DiagonalInches;
      maxWidthSensor.Value = monitor.MaxHorizontalCm;
      maxHeightSensor.Value = monitor.MaxVerticalCm;
      preferredWidthSensor.Value = monitor.PreferredWidth;
      preferredHeightSensor.Value = monitor.PreferredHeight;

      int maxHz = 0;
      foreach (var mode in monitor.SupportedModes) {
        if (mode.RefreshRate > maxHz) maxHz = mode.RefreshRate;
      }
      maxRefreshSensor.Value = maxHz > 0 ? (float?)maxHz : null;
    }

    public override HardwareType HardwareType {
      get { return HardwareType.Display; }
    }

    public MonitorDescriptor Descriptor { get { return monitor; } }

    public override void Update() {
      // Intentional no-op: monitor descriptor fields are static.
      // The user's current resolution / refresh rate is reported by the
      // associated DisplayAdapterHardware, which queries WMI on each tick.
    }

    public override string GetReport() {
      StringBuilder sb = new StringBuilder();
      sb.AppendLine("Monitor");
      sb.AppendLine("Name              : " + monitor.DisplayName);
      sb.AppendLine("Manufacturer      : " + monitor.ManufacturerCode);
      sb.AppendLine("Serial            : " + monitor.SerialNumber);
      if (!string.IsNullOrEmpty(monitor.ProductCodeId)) {
        sb.AppendLine("Product Code      : " + monitor.ProductCodeId);
      }
      if (monitor.YearOfManufacture.HasValue) {
        sb.AppendLine("Year / Week       : " + monitor.YearOfManufacture.Value +
          " / " + (monitor.WeekOfManufacture.HasValue ? monitor.WeekOfManufacture.Value.ToString() : "—"));
      }
      if (monitor.MaxHorizontalCm.HasValue && monitor.MaxVerticalCm.HasValue) {
        sb.AppendLine("Physical Size     : " + monitor.MaxHorizontalCm.Value + " x " +
          monitor.MaxVerticalCm.Value + " cm");
      }
      if (monitor.DiagonalInches.HasValue) {
        sb.AppendLine("Diagonal          : " + monitor.DiagonalInches.Value.ToString("0.0", CultureInfo.InvariantCulture) + " in");
      }
      if (monitor.PreferredWidth.HasValue && monitor.PreferredHeight.HasValue) {
        sb.AppendLine("Preferred Mode    : " + monitor.PreferredWidth.Value + " x " +
          monitor.PreferredHeight.Value);
      }
      if (monitor.SupportedModes.Count > 0) {
        sb.AppendLine("Supported Modes   :");
        foreach (var mode in monitor.SupportedModes) {
          sb.AppendLine("                    " + mode);
        }
      }
      return sb.ToString();
    }
  }
}
