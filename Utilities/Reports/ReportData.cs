/*
  Strongly-typed report model shared by all report writers (TXT/JSON/HTML/PDF).
  Built once from Hardware.Display data and Computer sensors, then rendered by
  the matching writer.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;

namespace VMViewer.Utilities.Reports {

  public class ReportData {

    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    public string ApplicationVersion { get; set; }
    public string OperatingSystem { get; set; }
    public string Bitness { get; set; }

    public string DirectXVersion { get; set; }
    public string OpenGLVersion { get; set; }
    public string OpenGLVendor { get; set; }
    public string OpenGLRenderer { get; set; }
    public string OpenGLShadingLanguage { get; set; }
    public string VulkanVersion { get; set; }

    public List<AdapterReport> Adapters { get; set; } = new List<AdapterReport>();
    public List<MonitorReport> Monitors { get; set; } = new List<MonitorReport>();
    public List<DisplayDeviceReport> DisplayDevices { get; set; } = new List<DisplayDeviceReport>();
    public List<MonitorLayoutReport> MonitorLayout { get; set; } = new List<MonitorLayoutReport>();
    public List<SensorReport> Sensors { get; set; } = new List<SensorReport>();
    public List<DiagnosticIssue> Issues { get; set; } = new List<DiagnosticIssue>();

    public class AdapterReport {
      public string Name { get; set; }
      public string Vendor { get; set; }
      public string VideoProcessor { get; set; }
      public string DriverVersion { get; set; }
      public string DriverDate { get; set; }
      public string PnpDeviceId { get; set; }
      public string MemoryType { get; set; }
      public double? DedicatedVramGb { get; set; }
      public double? SharedMemoryGb { get; set; }
      public string CurrentResolution { get; set; }
      public int? CurrentRefreshHz { get; set; }
      public uint? VendorId { get; set; }
      public uint? DeviceId { get; set; }
      public uint? SubsystemId { get; set; }
      public uint? Revision { get; set; }
      public string FeatureLevel { get; set; }
      public string AdapterCompatibility { get; set; }
      public string InfFilename { get; set; }
      public string InstalledDisplayDrivers { get; set; }
      public string VideoArchitecture { get; set; }
    }

    public class MonitorReport {
      public string Name { get; set; }
      public string Manufacturer { get; set; }
      public string ManufacturerName { get; set; }
      public string Serial { get; set; }
      public string ProductCode { get; set; }
      public int? YearOfManufacture { get; set; }
      public int? WeekOfManufacture { get; set; }
      public double? PhysicalWidthCm { get; set; }
      public double? PhysicalHeightCm { get; set; }
      public double? DiagonalInches { get; set; }
      public string PreferredResolution { get; set; }
      public int? MaxRefreshHz { get; set; }
      public string ConnectionTechnology { get; set; }
      public string InterfaceFromEdid { get; set; }
      public string EdidVersion { get; set; }
      public int? ColorBitDepth { get; set; }
      public double? Gamma { get; set; }
      public int? MinHorizontalKhz { get; set; }
      public int? MaxHorizontalKhz { get; set; }
      public int? MinVerticalHz { get; set; }
      public int? MaxVerticalHz { get; set; }
      public int? MaxPixelClockMhz { get; set; }
      public string EdidMonitorName { get; set; }
      public string EdidMonitorSerial { get; set; }
      public bool? DpmsStandby { get; set; }
      public bool? DpmsSuspend { get; set; }
      public bool? DpmsActiveOff { get; set; }
      public bool? SupportsSrgb { get; set; }
      public List<string> SupportedModes { get; set; } = new List<string>();
    }

    public class MonitorLayoutReport {
      public string DeviceName { get; set; }
      public int Left { get; set; }
      public int Top { get; set; }
      public int Width { get; set; }
      public int Height { get; set; }
      public int WorkLeft { get; set; }
      public int WorkTop { get; set; }
      public int WorkWidth { get; set; }
      public int WorkHeight { get; set; }
      public bool IsPrimary { get; set; }
    }

    public class DisplayDeviceReport {
      public string DeviceName { get; set; }
      public string DeviceString { get; set; }
      public bool IsPrimary { get; set; }
      public string CurrentMode { get; set; }
      public List<string> SupportedModes { get; set; } = new List<string>();
    }

    public class SensorReport {
      public string Hardware { get; set; }
      public string Name { get; set; }
      public string Type { get; set; }
      public float? Value { get; set; }
      public float? Min { get; set; }
      public float? Max { get; set; }
      public string Unit { get; set; }
    }

    public class DiagnosticIssue {
      public string Severity { get; set; }
      public string Message { get; set; }
    }
  }
}
