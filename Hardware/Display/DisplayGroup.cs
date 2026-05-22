/*
  Display group: collects video adapters via Win32_VideoController +
  DXGI factory and monitors via root\wmi. Exposes a flat IHardware[] list.
  КП Сидорук А.В., КІ-304.
*/

using System.Collections.Generic;
using System.Management;
using System.Text;

namespace VMViewer.Hardware.Display {

  internal class DisplayGroup : IGroup {

    private readonly Hardware[] hardware;
    private readonly ApiSupport apiSupport;
    private readonly IList<DxgiAdapterDescriptor> dxgiAdapters;
    private readonly IList<D3DFeatureLevelInfo> featureLevels;
    private readonly IList<MonitorLayoutInfo> monitorLayout;

    public DisplayGroup(ISettings settings) {

      apiSupport = DisplayApiProbe.Probe();
      dxgiAdapters = DxgiAdapterInfo.EnumerateAdapters();
      featureLevels = D3DFeatureLevelProbe.Probe();
      monitorLayout = DisplayLayoutEnumerator.Enumerate();

      var devices = new List<Hardware>();

      int adapterIndex = 0;
      try {
        // Query the full Win32_VideoController surface — Aida64-class detail.
        foreach (ManagementObject adapter in new ManagementObjectSearcher(
          "SELECT * FROM Win32_VideoController").Get()) {

          DxgiAdapterDescriptor? matched = MatchDxgi(adapter["Name"] as string);
          D3DFeatureLevelInfo fl = MatchFeatureLevel(matched);
          devices.Add(new DisplayAdapterHardware(adapter, adapterIndex++,
            matched, apiSupport, fl, settings));
        }
      } catch {
        // WMI Win32_VideoController unavailable — keep going with whatever we have.
      }

      int monitorIndex = 0;
      foreach (MonitorDescriptor monitor in MonitorWmiReader.ReadMonitors()) {
        devices.Add(new MonitorHardware(monitor, monitorIndex++, settings));
      }

      hardware = devices.ToArray();
    }

    public ApiSupport ApiSupport { get { return apiSupport; } }
    public IList<DxgiAdapterDescriptor> DxgiAdapters { get { return dxgiAdapters; } }
    public IList<D3DFeatureLevelInfo> FeatureLevels { get { return featureLevels; } }
    public IList<MonitorLayoutInfo> MonitorLayout { get { return monitorLayout; } }

    private D3DFeatureLevelInfo MatchFeatureLevel(DxgiAdapterDescriptor? dxgi) {
      if (!dxgi.HasValue || featureLevels == null) return null;
      foreach (var fl in featureLevels) {
        if (fl.VendorId == dxgi.Value.VendorId &&
            fl.DeviceId == dxgi.Value.DeviceId) return fl;
      }
      return null;
    }

    private DxgiAdapterDescriptor? MatchDxgi(string adapterName) {
      if (string.IsNullOrEmpty(adapterName) || dxgiAdapters == null) return null;

      string a = adapterName.Trim();
      foreach (var dxgi in dxgiAdapters) {
        if (string.IsNullOrEmpty(dxgi.Description)) continue;
        string b = dxgi.Description.Trim();
        if (string.Equals(a, b, System.StringComparison.OrdinalIgnoreCase)) {
          return dxgi;
        }
        if (a.IndexOf(b, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
            b.IndexOf(a, System.StringComparison.OrdinalIgnoreCase) >= 0) {
          return dxgi;
        }
      }
      return null;
    }

    public string GetReport() {
      StringBuilder sb = new StringBuilder();
      sb.AppendLine("Display Subsystem Summary");
      sb.AppendLine("DirectX : " + (apiSupport.DirectX ?? "—"));
      sb.AppendLine("OpenGL  : " + (apiSupport.OpenGL ?? "—"));
      sb.AppendLine("Vulkan  : " + (apiSupport.Vulkan ?? "—"));
      sb.AppendLine();
      sb.AppendLine("DXGI Adapters:");
      foreach (var dxgi in dxgiAdapters) {
        sb.AppendLine("  - " + dxgi.Description + "  [VID 0x" + dxgi.VendorId.ToString("X4") +
          "  DID 0x" + dxgi.DeviceId.ToString("X4") + "]" +
          (dxgi.IsSoftwareAdapter ? "  (software)" : string.Empty));
      }
      return sb.ToString();
    }

    public IHardware[] Hardware {
      get { return hardware; }
    }

    public void Close() {
      foreach (Hardware h in hardware) {
        h.Close();
      }
    }
  }
}
