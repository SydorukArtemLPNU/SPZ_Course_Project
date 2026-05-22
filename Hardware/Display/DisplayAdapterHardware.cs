/*
  Display adapter hardware: collects WMI Win32_VideoController data and
  augments it with DXGI memory info + installed graphics APIs.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Text;
using System.Text.RegularExpressions;

namespace VMViewer.Hardware.Display {

  public struct PciIdentifiers {
    public uint VendorId;
    public uint DeviceId;
    public uint SubsystemVendor;
    public uint SubsystemDevice;
    public uint Revision;
    public bool HasValue;
  }

  internal class DisplayAdapterHardware : Hardware {

    private readonly string adapterName;
    private readonly string driverVersion;
    private readonly string driverDate;
    private readonly string videoProcessor;
    private readonly string videoModeDescription;
    private readonly string pnpDeviceId;
    private readonly string adapterCompatibility;
    private readonly string infFilename;
    private readonly string installedDisplayDrivers;
    private readonly string videoArchitecture;
    private readonly long? adapterRamBytes;
    private readonly DxgiAdapterDescriptor? dxgi;
    private readonly ApiSupport apiSupport;
    private readonly PciIdentifiers pci;
    private readonly D3DFeatureLevelInfo featureLevel;
    private readonly GpuArchInfo archInfo;

    private readonly Sensor widthSensor;
    private readonly Sensor heightSensor;
    private readonly Sensor refreshSensor;
    private readonly Sensor vramSensor;
    private readonly Sensor sharedSensor;

    public DisplayAdapterHardware(ManagementObject adapter, int index,
      DxgiAdapterDescriptor? matchedDxgi, ApiSupport apiSupport,
      D3DFeatureLevelInfo matchedFeatureLevel, ISettings settings)
      : base(GetAdapterName(adapter),
             new Identifier("display", "adapter",
               index.ToString(CultureInfo.InvariantCulture)),
             settings) {

      adapterName = GetAdapterName(adapter);
      driverVersion = ReadString(adapter["DriverVersion"]);
      driverDate = FormatWmiDate(ReadString(adapter["DriverDate"]));
      videoProcessor = ReadString(adapter["VideoProcessor"]);
      videoModeDescription = ReadString(adapter["VideoModeDescription"]);
      pnpDeviceId = ReadString(adapter["PNPDeviceID"]);
      adapterCompatibility = ReadString(SafeGet(adapter, "AdapterCompatibility"));
      infFilename = ReadString(SafeGet(adapter, "InfFilename"));
      installedDisplayDrivers = ReadString(SafeGet(adapter, "InstalledDisplayDrivers"));
      videoArchitecture = DecodeVideoArchitecture(SafeGet(adapter, "VideoArchitecture"));
      adapterRamBytes = ReadLong(adapter["AdapterRAM"]);
      dxgi = matchedDxgi;
      this.apiSupport = apiSupport;
      pci = ParsePnpDeviceId(pnpDeviceId);
      featureLevel = matchedFeatureLevel;
      archInfo = GpuArchLookup.Resolve(adapterName,
        pci.HasValue ? pci.VendorId : (matchedDxgi.HasValue ? matchedDxgi.Value.VendorId : 0));

      widthSensor = new Sensor("Current Width", 0, SensorType.Factor, this, settings);
      heightSensor = new Sensor("Current Height", 1, SensorType.Factor, this, settings);
      refreshSensor = new Sensor("Refresh Rate (Hz)", 2, SensorType.Factor, this, settings);
      vramSensor = new Sensor("Dedicated VRAM (GB)", 3, SensorType.Data, this, settings);
      sharedSensor = new Sensor("Shared Memory (GB)", 4, SensorType.Data, this, settings);

      ActivateSensor(widthSensor);
      ActivateSensor(heightSensor);
      ActivateSensor(refreshSensor);
      ActivateSensor(vramSensor);
      ActivateSensor(sharedSensor);

      widthSensor.Value = ReadFloat(adapter["CurrentHorizontalResolution"]);
      heightSensor.Value = ReadFloat(adapter["CurrentVerticalResolution"]);
      refreshSensor.Value = ReadFloat(adapter["CurrentRefreshRate"]);
      vramSensor.Value = BytesToGiB(ChooseDedicatedBytes());
      sharedSensor.Value = BytesToGiB(dxgi.HasValue ? (long?)dxgi.Value.SharedSystemMemoryBytes : null);
    }

    public override HardwareType HardwareType {
      get { return HardwareType.Display; }
    }

    public string DriverVersion { get { return driverVersion ?? "—"; } }
    public string DriverDate { get { return driverDate ?? "—"; } }
    public string VideoProcessor { get { return videoProcessor ?? "—"; } }
    public string VideoModeDescription { get { return videoModeDescription ?? "—"; } }
    public string PnpDeviceId { get { return pnpDeviceId ?? "—"; } }
    public string Vendor { get { return dxgi.HasValue ? dxgi.Value.VendorName : "—"; } }
    public string MemoryType { get { return InferMemoryType(); } }
    public ApiSupport ApiSupport { get { return apiSupport; } }
    public DxgiAdapterDescriptor? Dxgi { get { return dxgi; } }
    public PciIdentifiers Pci { get { return pci; } }
    public D3DFeatureLevelInfo FeatureLevel { get { return featureLevel; } }
    public GpuArchInfo ArchInfo { get { return archInfo; } }
    public long? AdapterRamBytes { get { return adapterRamBytes; } }
    public string AdapterCompatibility { get { return adapterCompatibility ?? "—"; } }
    public string InfFilename { get { return infFilename ?? "—"; } }
    public string InstalledDisplayDrivers { get { return installedDisplayDrivers ?? "—"; } }
    public string VideoArchitecture { get { return videoArchitecture ?? "—"; } }

    public string PciAddressString {
      get {
        if (!pci.HasValue) return null;
        return string.Format(CultureInfo.InvariantCulture,
          "VEN_{0:X4} DEV_{1:X4} SUBSYS_{2:X4}{3:X4} REV_{4:X2}",
          pci.VendorId, pci.DeviceId, pci.SubsystemDevice,
          pci.SubsystemVendor, pci.Revision);
      }
    }

    public override void Update() {
      try {
        foreach (ManagementObject adapter in new ManagementObjectSearcher(
          "SELECT Name,CurrentHorizontalResolution,CurrentVerticalResolution,CurrentRefreshRate FROM Win32_VideoController").Get()) {
          if (!string.Equals(GetAdapterName(adapter), adapterName, StringComparison.OrdinalIgnoreCase)) {
            continue;
          }

          widthSensor.Value = ReadFloat(adapter["CurrentHorizontalResolution"]);
          heightSensor.Value = ReadFloat(adapter["CurrentVerticalResolution"]);
          refreshSensor.Value = ReadFloat(adapter["CurrentRefreshRate"]);
          break;
        }
      } catch {
        // WMI may be temporarily unavailable.
      }
    }

    public override string GetReport() {
      StringBuilder sb = new StringBuilder();
      sb.AppendLine("Display Adapter");
      sb.AppendLine("Name                 : " + adapterName);
      sb.AppendLine("Vendor               : " + Vendor);
      sb.AppendLine("Video Processor      : " + VideoProcessor);
      sb.AppendLine("Adapter Compatibility: " + AdapterCompatibility);
      sb.AppendLine("Video Architecture   : " + VideoArchitecture);
      sb.AppendLine("Driver Version       : " + DriverVersion);
      sb.AppendLine("Driver Date          : " + DriverDate);
      sb.AppendLine("INF Filename         : " + InfFilename);
      sb.AppendLine("Installed Drivers    : " + InstalledDisplayDrivers);
      sb.AppendLine("PNP Device ID        : " + PnpDeviceId);
      if (pci.HasValue) {
        sb.AppendLine("PCI Identifiers      : " + PciAddressString);
      }
      sb.AppendLine("Current Mode         : " + widthSensor.Value + " x " + heightSensor.Value +
                    " @ " + refreshSensor.Value + " Hz");
      sb.AppendLine("Video Mode Desc.     : " + VideoModeDescription);

      float? gib = vramSensor.Value;
      if (gib.HasValue) {
        sb.AppendLine("Dedicated VRAM       : " + gib.Value.ToString("0.##", CultureInfo.InvariantCulture) + " GB");
      }
      float? shared = sharedSensor.Value;
      if (shared.HasValue) {
        sb.AppendLine("Shared System Mem    : " + shared.Value.ToString("0.##", CultureInfo.InvariantCulture) + " GB");
      }
      sb.AppendLine("Memory Type          : " + MemoryType);
      sb.AppendLine("DirectX              : " + (apiSupport.DirectX ?? "—"));
      if (featureLevel != null) {
        sb.AppendLine("D3D Feature Level    : " + featureLevel.FeatureLevelText);
      }
      sb.AppendLine("OpenGL               : " + (apiSupport.OpenGL ?? "—"));
      if (!string.IsNullOrEmpty(apiSupport.OpenGLVendor)) {
        sb.AppendLine("  Vendor             : " + apiSupport.OpenGLVendor);
      }
      if (!string.IsNullOrEmpty(apiSupport.OpenGLRenderer)) {
        sb.AppendLine("  Renderer           : " + apiSupport.OpenGLRenderer);
      }
      if (!string.IsNullOrEmpty(apiSupport.OpenGLShadingLanguage)) {
        sb.AppendLine("  GLSL               : " + apiSupport.OpenGLShadingLanguage);
      }
      sb.AppendLine("Vulkan               : " + (apiSupport.Vulkan ?? "—"));
      return sb.ToString();
    }

    private static PciIdentifiers ParsePnpDeviceId(string pnp) {
      var result = new PciIdentifiers();
      if (string.IsNullOrEmpty(pnp)) return result;

      // PCI\VEN_10DE&DEV_2484&SUBSYS_25A11458&REV_A1\...
      var m = Regex.Match(pnp,
        @"VEN_(?<v>[0-9A-Fa-f]{4})&DEV_(?<d>[0-9A-Fa-f]{4})(?:&SUBSYS_(?<svd>[0-9A-Fa-f]{4})(?<ssv>[0-9A-Fa-f]{4}))?(?:&REV_(?<r>[0-9A-Fa-f]{1,2}))?");
      if (!m.Success) return result;

      result.VendorId = uint.Parse(m.Groups["v"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
      result.DeviceId = uint.Parse(m.Groups["d"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
      if (m.Groups["svd"].Success) {
        result.SubsystemDevice = uint.Parse(m.Groups["svd"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        result.SubsystemVendor = uint.Parse(m.Groups["ssv"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
      }
      if (m.Groups["r"].Success) {
        result.Revision = uint.Parse(m.Groups["r"].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
      }
      result.HasValue = true;
      return result;
    }

    private static string DecodeVideoArchitecture(object value) {
      if (value == null) return null;
      try {
        int v = Convert.ToInt32(value, CultureInfo.InvariantCulture);
        switch (v) {
          case 1: return "Other";
          case 2: return "Unknown";
          case 3: return "CGA";
          case 4: return "EGA";
          case 5: return "VGA";
          case 6: return "SVGA";
          case 7: return "MDA";
          case 8: return "HGC";
          case 9: return "MCGA";
          case 10: return "8514A";
          case 11: return "XGA";
          case 12: return "Linear Frame Buffer";
          case 160: return "PC-98";
          default: return "Architecture " + v.ToString(CultureInfo.InvariantCulture);
        }
      } catch {
        return null;
      }
    }

    private static object SafeGet(ManagementObject mo, string property) {
      try { return mo[property]; } catch { return null; }
    }

    private long? ChooseDedicatedBytes() {
      if (dxgi.HasValue && dxgi.Value.DedicatedVideoMemoryBytes > 0) {
        return (long)dxgi.Value.DedicatedVideoMemoryBytes;
      }
      return adapterRamBytes;
    }

    private string InferMemoryType() {
      // The Windows public API does not expose VRAM technology (GDDR6 / HBM2…)
      // directly. We do a best-effort hint based on vendor + dedicated size +
      // the description string from WMI.
      string desc = (videoProcessor + " " + adapterName + " " + videoModeDescription).ToLowerInvariant();
      if (desc.Contains("hbm")) return "HBM";
      if (desc.Contains("gddr6x")) return "GDDR6X";
      if (desc.Contains("gddr6")) return "GDDR6";
      if (desc.Contains("gddr5x")) return "GDDR5X";
      if (desc.Contains("gddr5")) return "GDDR5";
      if (desc.Contains("gddr4")) return "GDDR4";
      if (desc.Contains("gddr3")) return "GDDR3";
      if (desc.Contains("integrated") || desc.Contains("uhd graphics") ||
          desc.Contains("vega") && desc.Contains("apu")) return "Shared (DDR/LPDDR)";

      // Vendor + size heuristic for modern GPUs without explicit memory string.
      if (dxgi.HasValue) {
        ulong gb = dxgi.Value.DedicatedVideoMemoryBytes / (1024UL * 1024UL * 1024UL);
        switch (dxgi.Value.VendorId) {
          case 0x10DE: return gb >= 8 ? "GDDR6 (NVIDIA, est.)" : "GDDR (NVIDIA, est.)";
          case 0x1002: return gb >= 12 ? "GDDR6 (AMD, est.)" : "GDDR (AMD, est.)";
          case 0x8086: return "Shared (Intel iGPU)";
        }
      }
      return "Unknown";
    }

    private static string GetAdapterName(ManagementObject adapter) {
      object value = adapter["Name"];
      return value == null ? "Video Adapter" : value.ToString();
    }

    private static float? ReadFloat(object value) {
      if (value == null) return null;
      try {
        return Convert.ToSingle(value, CultureInfo.InvariantCulture);
      } catch {
        return null;
      }
    }

    private static long? ReadLong(object value) {
      if (value == null) return null;
      try {
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
      } catch {
        return null;
      }
    }

    private static string ReadString(object value) {
      if (value == null) return null;
      string text = value.ToString();
      return string.IsNullOrWhiteSpace(text) ? null : text.Trim();
    }

    private static float? BytesToGiB(long? bytes) {
      if (!bytes.HasValue || bytes.Value <= 0) return null;
      return (float)(bytes.Value / 1073741824.0);
    }

    private static string FormatWmiDate(string raw) {
      // WMI DriverDate is yyyymmddHHMMSS.SSSSSS+UUU. Keep just yyyy-mm-dd.
      if (string.IsNullOrEmpty(raw) || raw.Length < 8) return raw;
      try {
        return string.Format("{0}-{1}-{2}",
          raw.Substring(0, 4), raw.Substring(4, 2), raw.Substring(6, 2));
      } catch {
        return raw;
      }
    }
  }
}
