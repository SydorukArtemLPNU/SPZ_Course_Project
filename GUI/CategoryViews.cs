/*
  Populates the PropertyListView for each navigation-tree category. Each
  method builds the same field/value layout AIDA64 uses on the right pane
  for the corresponding node: Computer summary, Display Adapters list,
  per-GPU detail, per-Monitor detail, Desktop topology, Video Modes per
  device, OpenGL / DirectX / Vulkan capability sheets, and the live Sensors
  snapshot.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

using VMViewer.Hardware;
using VMViewer.Hardware.Display;
using VMViewer.Utilities.Localization;

namespace VMViewer.GUI {

  internal static class CategoryViews {

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    // ----------------------------- Computer ---------------------------------

    public static void BuildComputerView(PropertyListView plv,
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors,
      ApiSupport api) {

      plv.ResetContent();
      var sum = plv.AddSection(L("CatComputer", "Computer Summary"));
      plv.AddRow(sum, L("FieldOs", "Operating System"), Environment.OSVersion.ToString());
      plv.AddRow(sum, L("FieldBitness", "Bitness"),
        IntPtr.Size == 4 ? "32-bit" : "64-bit");
      plv.AddRow(sum, L("FieldMachine", "Computer Name"), Environment.MachineName);
      plv.AddRow(sum, L("FieldUser", "User Name"), Environment.UserName);
      plv.AddRow(sum, L("FieldProcessors", "Logical Processors"),
        Environment.ProcessorCount.ToString(Inv));
      Version ver = Assembly.GetExecutingAssembly().GetName().Version;
      plv.AddRow(sum, L("FieldAppVersion", "Application"),
        "V&M Viewer v" + ver);

      var disp = plv.AddSection(L("CatDisplaySummary", "Display Summary"));
      plv.AddRow(disp, L("FieldAdapterCount", "Display Adapters"),
        adapters.Count.ToString(Inv));
      plv.AddRow(disp, L("FieldMonitorCount", "Attached Monitors"),
        monitors.Count.ToString(Inv));
      plv.AddRow(disp, "DirectX", api.DirectX ?? "—");
      plv.AddRow(disp, "OpenGL", api.OpenGL ?? "—");
      plv.AddRow(disp, "Vulkan", api.Vulkan ?? "—");

      if (adapters.Count > 0) {
        var primary = adapters[0];
        var primarySect = plv.AddSection(L("CatPrimaryAdapter", "Primary Display Adapter"));
        plv.AddRow(primarySect, L("FieldDevice", "Device Description"), primary.Name);
        plv.AddRow(primarySect, L("FieldVendor", "Vendor"), primary.Vendor);
        plv.AddRow(primarySect, L("FieldDriver", "Driver Version"), primary.DriverVersion);
        if (primary.ArchInfo != null) {
          plv.AddRow(primarySect, L("FieldArchitecture", "Architecture"),
            primary.ArchInfo.Architecture);
        }
      }
    }

    // ----------------------------- Adapters list ----------------------------

    public static void BuildAdaptersListView(PropertyListView plv,
      IList<DisplayAdapterHardware> adapters) {

      plv.ResetContent();
      var dev = plv.AddSection(L("CatDeviceDescription", "Device Description"));
      foreach (var a in adapters) {
        plv.AddRow(dev, FormatBusType(a), a.Name);
      }

      foreach (var a in adapters) {
        var section = plv.AddSection(a.Name);
        plv.AddRow(section, L("FieldVendor", "Vendor"), a.Vendor);
        plv.AddRow(section, L("FieldVideoProcessor", "Video Processor"),
          a.VideoProcessor);
        if (a.ArchInfo != null) {
          plv.AddRow(section, L("FieldArchitecture", "Architecture"),
            a.ArchInfo.Architecture);
          plv.AddRow(section, L("FieldCodename", "Codename"),
            a.ArchInfo.Codename, 1);
        }
        plv.AddRow(section, L("FieldDriver", "Driver Version"), a.DriverVersion);
        plv.AddRow(section, L("FieldDriverDate", "Driver Date"), a.DriverDate);
        plv.AddRow(section, L("FieldMemory", "Memory"), FormatMemory(a));
        if (a.FeatureLevel != null) {
          plv.AddRow(section, "D3D Feature Level", a.FeatureLevel.FeatureLevelText);
        }
        plv.AddRow(section, "PCI ID", a.PciAddressString ?? "—");
      }
    }

    // ----------------------------- GPU (detail) -----------------------------

    public static void BuildGpuView(PropertyListView plv,
      DisplayAdapterHardware a) {

      plv.ResetContent();

      var desc = plv.AddSection(L("CatDeviceDescription", "Device Description"));
      plv.AddRow(desc, FormatBusType(a), a.Name);

      var ident = plv.AddSection(L("CatIdentification", "Adapter Identification"));
      plv.AddRow(ident, L("FieldName", "Name"), a.Name);
      plv.AddRow(ident, L("FieldVendor", "Vendor"), a.Vendor);
      plv.AddRow(ident, L("FieldVideoProcessor", "Video Processor"), a.VideoProcessor);
      plv.AddRow(ident, L("FieldPnpId", "PNP Device ID"), a.PnpDeviceId);
      if (a.Pci.HasValue) {
        plv.AddRow(ident, L("FieldPciVendor", "PCI Vendor ID"),
          string.Format(Inv, "0x{0:X4}", a.Pci.VendorId));
        plv.AddRow(ident, L("FieldPciDevice", "PCI Device ID"),
          string.Format(Inv, "0x{0:X4}", a.Pci.DeviceId));
        if (a.Pci.SubsystemVendor != 0) {
          plv.AddRow(ident, L("FieldPciSubsysVendor", "PCI Subsystem Vendor"),
            string.Format(Inv, "0x{0:X4}", a.Pci.SubsystemVendor));
          plv.AddRow(ident, L("FieldPciSubsysDevice", "PCI Subsystem Device"),
            string.Format(Inv, "0x{0:X4}", a.Pci.SubsystemDevice));
        }
        plv.AddRow(ident, L("FieldPciRevision", "PCI Revision"),
          string.Format(Inv, "0x{0:X2}", a.Pci.Revision));
      }

      if (a.ArchInfo != null) {
        var arch = plv.AddSection(L("CatArchitecture", "Architecture"));
        plv.AddRow(arch, L("FieldArchitecture", "Architecture"),
          a.ArchInfo.Architecture);
        plv.AddRow(arch, L("FieldCodename", "Codename"), a.ArchInfo.Codename, 1);
        plv.AddRow(arch, L("FieldFamily", "Product Family"), a.ArchInfo.Family, 1);
        plv.AddRow(arch, L("FieldFabProcess", "Fab Process"), a.ArchInfo.FabProcess, 1);
        plv.AddRow(arch, L("FieldVideoArch", "Video Architecture (WMI)"),
          a.VideoArchitecture, 1);
      }

      var mem = plv.AddSection(L("CatMemory", "Memory"));
      plv.AddRow(mem, L("FieldDedicatedVram", "Dedicated VRAM"), FormatMemory(a));
      if (a.Dxgi.HasValue && a.Dxgi.Value.SharedSystemMemoryBytes > 0) {
        plv.AddRow(mem, L("FieldSharedMem", "Shared System Memory"),
          FormatBytes(a.Dxgi.Value.SharedSystemMemoryBytes));
      }
      if (a.Dxgi.HasValue && a.Dxgi.Value.DedicatedSystemMemoryBytes > 0) {
        plv.AddRow(mem, L("FieldDedSysMem", "Dedicated System Memory"),
          FormatBytes(a.Dxgi.Value.DedicatedSystemMemoryBytes));
      }
      plv.AddRow(mem, L("FieldMemoryType", "Memory Type (inferred)"), a.MemoryType);

      var driver = plv.AddSection(L("CatDriver", "Driver"));
      plv.AddRow(driver, L("FieldDriverVersion", "Driver Version"), a.DriverVersion);
      plv.AddRow(driver, L("FieldDriverDate", "Driver Date"), a.DriverDate);
      plv.AddRow(driver, L("FieldInfFile", "INF Filename"), a.InfFilename);
      plv.AddRow(driver, L("FieldInstalledDriver", "Installed Drivers"),
        a.InstalledDisplayDrivers);
      plv.AddRow(driver, L("FieldAdapterCompat", "Adapter Compatibility"),
        a.AdapterCompatibility);

      var apis = plv.AddSection(L("CatApiSupport", "API Support"));
      plv.AddRow(apis, "DirectX", a.ApiSupport.DirectX ?? "—");
      if (a.FeatureLevel != null) {
        plv.AddRow(apis, "D3D Feature Level", a.FeatureLevel.FeatureLevelText, 1);
      }
      plv.AddRow(apis, "OpenGL", a.ApiSupport.OpenGL ?? "—");
      if (!string.IsNullOrEmpty(a.ApiSupport.OpenGLVendor)) {
        plv.AddRow(apis, "OpenGL Vendor", a.ApiSupport.OpenGLVendor, 1);
      }
      if (!string.IsNullOrEmpty(a.ApiSupport.OpenGLRenderer)) {
        plv.AddRow(apis, "OpenGL Renderer", a.ApiSupport.OpenGLRenderer, 1);
      }
      if (!string.IsNullOrEmpty(a.ApiSupport.OpenGLShadingLanguage)) {
        plv.AddRow(apis, "GLSL", a.ApiSupport.OpenGLShadingLanguage, 1);
      }
      plv.AddRow(apis, "Vulkan", a.ApiSupport.Vulkan ?? "—");

      var util = plv.AddSection(L("CatUtilization", "Utilization"));
      foreach (var s in a.Sensors) {
        if (s.Name == "Current Width" || s.Name == "Current Height" ||
            s.Name == "Refresh Rate (Hz)") {
          var row = plv.AddRow(util, FormatSensorLabel(s), FormatSensorValue(s));
          row.Tag = s;
        }
      }
      var modeRow = plv.AddRow(util, L("FieldCurrentMode", "Current Mode"),
        FormatCurrentMode(a));
      modeRow.Tag = a;

      var manuf = plv.AddSection(L("CatManufacturer", "Graphics Processor Manufacturer"));
      plv.AddRow(manuf, L("FieldCompany", "Company Name"), VendorFullName(a));
    }

    /// <summary>
    /// Updates live utilization rows without clearing the list (preserves scroll).
    /// </summary>
    public static void RefreshGpuLiveValues(PropertyListView plv,
      DisplayAdapterHardware a) {
      if (plv == null || a == null || plv.Items.Count == 0) return;

      plv.BeginUpdate();
      try {
        foreach (ListViewItem item in plv.Items) {
          if (item.Tag is ISensor sensor) {
            SetValueIfChanged(item, FormatSensorValue(sensor));
          } else if (ReferenceEquals(item.Tag, a)) {
            SetValueIfChanged(item, FormatCurrentMode(a));
          }
        }
      } finally {
        plv.EndUpdate();
      }
    }

    // ----------------------------- Monitor ----------------------------------

    public static void BuildMonitorView(PropertyListView plv, MonitorHardware mh) {
      plv.ResetContent();
      var d = mh.Descriptor;
      var e = d.Edid;

      var desc = plv.AddSection(L("CatDeviceDescription", "Device Description"));
      plv.AddRow(desc, !string.IsNullOrEmpty(d.ConnectionTechnology)
        ? d.ConnectionTechnology : "Display", d.DisplayName);

      var ident = plv.AddSection(L("CatMonitorIdentity", "Monitor Identification"));
      plv.AddRow(ident, L("FieldName", "Monitor Name"), d.DisplayName);
      plv.AddRow(ident, L("FieldVendor", "Manufacturer"),
        d.ManufacturerName + " (" + d.ManufacturerCode + ")");
      plv.AddRow(ident, L("FieldModel", "Model / Product Code"),
        d.ProductCodeId ?? "—");
      plv.AddRow(ident, L("FieldSerial", "Serial Number"), d.SerialNumber);
      if (d.YearOfManufacture.HasValue) {
        plv.AddRow(ident, L("FieldYearOfMfg", "Year of Manufacture"),
          d.YearOfManufacture.Value.ToString(Inv) +
          (d.WeekOfManufacture.HasValue ? " (week " + d.WeekOfManufacture.Value + ")" : ""));
      }
      plv.AddRow(ident, L("FieldInstance", "Instance Path"), d.InstanceName);

      var phys = plv.AddSection(L("CatPhysical", "Physical"));
      plv.AddRow(phys, L("FieldSize", "Display Size"), FormatPhysicalSize(d));
      if (d.MaxHorizontalCm.HasValue) {
        plv.AddRow(phys, L("FieldWidth", "Image Width"),
          d.MaxHorizontalCm.Value.ToString("0.#", Inv) + " cm", 1);
      }
      if (d.MaxVerticalCm.HasValue) {
        plv.AddRow(phys, L("FieldHeight", "Image Height"),
          d.MaxVerticalCm.Value.ToString("0.#", Inv) + " cm", 1);
      }
      if (d.DiagonalInches.HasValue) {
        plv.AddRow(phys, L("FieldDiagonal", "Diagonal"),
          d.DiagonalInches.Value.ToString("0.0", Inv) + " inch", 1);
      }
      if (d.PreferredWidth.HasValue && d.PreferredHeight.HasValue) {
        plv.AddRow(phys, L("FieldPreferred", "Preferred Resolution"),
          d.PreferredWidth.Value + " x " + d.PreferredHeight.Value);
        if (d.MaxHorizontalCm.HasValue && d.MaxVerticalCm.HasValue) {
          double diagPx = Math.Sqrt(
            d.PreferredWidth.Value * (double)d.PreferredWidth.Value +
            d.PreferredHeight.Value * (double)d.PreferredHeight.Value);
          double diagCm = Math.Sqrt(
            d.MaxHorizontalCm.Value * (double)d.MaxHorizontalCm.Value +
            d.MaxVerticalCm.Value * (double)d.MaxVerticalCm.Value);
          if (diagCm > 0) {
            double dpi = diagPx / (diagCm / 2.54);
            plv.AddRow(phys, L("FieldPixelDensity", "Pixel Density"),
              dpi.ToString("0", Inv) + " DPI", 1);
          }
        }
      }

      var conn = plv.AddSection(L("CatConnection", "Connection"));
      plv.AddRow(conn, L("FieldInterface", "Interface"),
        d.ConnectionTechnology ?? "—");
      if (d.IsActive.HasValue) {
        plv.AddRow(conn, L("FieldActive", "Active"),
          d.IsActive.Value ? "Yes" : "No");
      }

      if (e != null) {
        var edid = plv.AddSection(L("CatEdid", "EDID Data"));
        plv.AddRow(edid, L("FieldEdidVersion", "EDID Version"), e.EdidVersion);
        plv.AddRow(edid, L("FieldChecksum", "Checksum"),
          e.ChecksumValid ? "Valid" : "Invalid");
        plv.AddRow(edid, L("FieldSignalType", "Signal Type"),
          e.IsDigital ? "Digital" : "Analog");
        if (e.IsDigital && e.DigitalInterfaceType != DigitalInterface.Unknown) {
          plv.AddRow(edid, L("FieldDigitalInterface", "Digital Interface"),
            e.DigitalInterfaceType.ToString(), 1);
        }
        if (e.ColorBitDepth > 0) {
          plv.AddRow(edid, L("FieldColorBitDepth", "Color Bit Depth"),
            e.ColorBitDepth + " bits per color");
        }
        if (e.Gamma > 0) {
          plv.AddRow(edid, L("FieldGamma", "Gamma"),
            e.Gamma.ToString("0.00", Inv));
        }
        if (e.MaxHorizontalKhz > 0) {
          plv.AddRow(edid, L("FieldHFreqRange", "Horizontal Frequency Range"),
            e.MinHorizontalKhz + " – " + e.MaxHorizontalKhz + " kHz");
        }
        if (e.MaxVerticalHz > 0) {
          plv.AddRow(edid, L("FieldVFreqRange", "Vertical Frequency Range"),
            e.MinVerticalHz + " – " + e.MaxVerticalHz + " Hz");
        }
        if (e.MaxPixelClockMhz > 0) {
          plv.AddRow(edid, L("FieldMaxPixelClock", "Maximum Pixel Clock"),
            e.MaxPixelClockMhz + " MHz");
        }
        plv.AddRow(edid, L("FieldExtensions", "EDID Extension Blocks"),
          e.NumberOfExtensions.ToString(Inv));
        if (!string.IsNullOrEmpty(e.MonitorName)) {
          plv.AddRow(edid, L("FieldMonitorNameEdid", "Monitor Name (EDID)"), e.MonitorName);
        }
        if (!string.IsNullOrEmpty(e.MonitorSerialString)) {
          plv.AddRow(edid, L("FieldMonitorSerialEdid", "Serial String (EDID)"),
            e.MonitorSerialString);
        }
      }

      if (e != null) {
        var caps = plv.AddSection(L("CatCapabilities", "Capabilities"));
        plv.AddRow(caps, "sRGB Color Space", e.SupportsSrgb ? "Yes" : "No");
        plv.AddRow(caps, "Preferred Timing Mode", e.PreferredTimingIncluded ? "Included" : "—");
        plv.AddRow(caps, "DPMS Standby", e.DpmsStandby ? "Supported" : "—");
        plv.AddRow(caps, "DPMS Suspend", e.DpmsSuspend ? "Supported" : "—");
        plv.AddRow(caps, "DPMS Active-Off", e.DpmsActiveOff ? "Supported" : "—");

        var color = plv.AddSection(L("CatColor", "Color Characteristics (xy)"));
        plv.AddRow(color, "Red Primary",
          string.Format(Inv, "x={0:0.000}, y={1:0.000}", e.ChromaticityRedX, e.ChromaticityRedY));
        plv.AddRow(color, "Green Primary",
          string.Format(Inv, "x={0:0.000}, y={1:0.000}", e.ChromaticityGreenX, e.ChromaticityGreenY));
        plv.AddRow(color, "Blue Primary",
          string.Format(Inv, "x={0:0.000}, y={1:0.000}", e.ChromaticityBlueX, e.ChromaticityBlueY));
        plv.AddRow(color, "White Point",
          string.Format(Inv, "x={0:0.000}, y={1:0.000}", e.ChromaticityWhiteX, e.ChromaticityWhiteY));
      }

      if (d.SupportedModes != null && d.SupportedModes.Count > 0) {
        var modes = plv.AddSection(L("CatSupportedTimings", "Supported Timings"));
        foreach (var m in d.SupportedModes.Take(40)) {
          plv.AddRow(modes, m.Width + " × " + m.Height,
            m.RefreshRate + " Hz");
        }
      }
    }

    // ----------------------------- Desktop topology -------------------------

    public static void BuildDesktopView(PropertyListView plv,
      IList<MonitorLayoutInfo> layout) {

      plv.ResetContent();
      var sum = plv.AddSection(L("CatDesktop", "Desktop"));
      plv.AddRow(sum, L("FieldMonitorCount", "Attached Monitors"),
        layout.Count.ToString(Inv));
      var primary = layout.FirstOrDefault(l => l.IsPrimary);
      if (primary != null) {
        plv.AddRow(sum, L("FieldPrimary", "Primary Monitor"),
          primary.DeviceName + "  (" + primary.Width + "×" + primary.Height + ")");
      }

      int minLeft = layout.Count > 0 ? layout.Min(l => l.Left) : 0;
      int minTop = layout.Count > 0 ? layout.Min(l => l.Top) : 0;
      int maxRight = layout.Count > 0 ? layout.Max(l => l.Right) : 0;
      int maxBottom = layout.Count > 0 ? layout.Max(l => l.Bottom) : 0;
      plv.AddRow(sum, L("FieldVirtualDesktop", "Virtual Desktop Size"),
        (maxRight - minLeft) + " × " + (maxBottom - minTop));

      for (int i = 0; i < layout.Count; i++) {
        var l = layout[i];
        string title = string.Format(Inv, "{0} #{1}",
          L("CatMonitor", "Monitor"), i + 1);
        if (l.IsPrimary) title += " (primary)";
        var section = plv.AddSection(title);
        plv.AddRow(section, L("FieldDeviceName", "Device Name"), l.DeviceName);
        plv.AddRow(section, L("FieldPosition", "Position"),
          string.Format(Inv, "{0}, {1}", l.Left, l.Top));
        plv.AddRow(section, L("FieldSize", "Size"),
          string.Format(Inv, "{0} × {1}", l.Width, l.Height));
        plv.AddRow(section, L("FieldBounds", "Bounds"),
          string.Format(Inv, "({0},{1}) – ({2},{3})", l.Left, l.Top, l.Right, l.Bottom));
        plv.AddRow(section, L("FieldWorkArea", "Work Area"),
          string.Format(Inv, "{0} × {1} at ({2},{3})",
            l.WorkRight - l.WorkLeft, l.WorkBottom - l.WorkTop,
            l.WorkLeft, l.WorkTop));
      }
    }

    // ----------------------------- Video modes ------------------------------

    public static void BuildVideoModesView(PropertyListView plv,
      IList<DisplayDeviceDescriptor> devices) {

      plv.ResetContent();
      var info = plv.AddSection(L("CatVideoModes", "Video Modes"));
      int total = 0;
      foreach (var d in devices) total += d.SupportedModes != null ? d.SupportedModes.Count : 0;
      plv.AddRow(info, L("FieldDeviceCount", "Display Devices"),
        devices.Count.ToString(Inv));
      plv.AddRow(info, L("FieldModeCount", "Total Reported Modes"),
        total.ToString(Inv));

      foreach (var device in devices) {
        string title = device.DeviceString +
          (device.IsPrimary ? " (primary)" : string.Empty);
        var section = plv.AddSection(title);
        plv.AddRow(section, L("FieldDeviceName", "Device Name"), device.DeviceName);
        plv.AddRow(section, L("FieldCurrentMode", "Current Mode"),
          device.CurrentMode.Width + " × " + device.CurrentMode.Height +
          " @ " + device.CurrentMode.RefreshRate + " Hz, " +
          device.CurrentMode.BitsPerPixel + " bpp");
        plv.AddRow(section, L("FieldAttached", "Attached to Desktop"),
          device.IsAttachedToDesktop ? "Yes" : "No");

        if (device.SupportedModes == null) continue;
        foreach (var m in device.SupportedModes.Take(80)) {
          plv.AddRow(section,
            string.Format(Inv, "  {0} × {1}", m.Width, m.Height),
            string.Format(Inv, "{0} Hz, {1} bpp", m.RefreshRate, m.BitsPerPixel));
        }
      }
    }

    // ----------------------------- OpenGL / DirectX / Vulkan ----------------

    public static void BuildOpenGlView(PropertyListView plv, ApiSupport api,
      IList<DisplayAdapterHardware> adapters) {
      plv.ResetContent();
      var sect = plv.AddSection(L("CatOpenGl", "OpenGL"));
      plv.AddRow(sect, "Version", api.OpenGL ?? "—");
      plv.AddRow(sect, "Vendor", api.OpenGLVendor ?? "—");
      plv.AddRow(sect, "Renderer", api.OpenGLRenderer ?? "—");
      plv.AddRow(sect, "Shading Language", api.OpenGLShadingLanguage ?? "—");

      var ada = plv.AddSection(L("CatRelatedAdapter", "Related Display Adapter"));
      foreach (var a in adapters) {
        plv.AddRow(ada, a.Name, a.Vendor);
      }
    }

    public static void BuildDirectXView(PropertyListView plv, ApiSupport api,
      IList<DisplayAdapterHardware> adapters) {
      plv.ResetContent();
      var sect = plv.AddSection(L("CatDirectX", "DirectX"));
      plv.AddRow(sect, "Runtime", api.DirectX ?? "—");

      var per = plv.AddSection(L("CatFeatureLevels", "Direct3D Feature Levels"));
      foreach (var a in adapters) {
        plv.AddRow(per, a.Name,
          a.FeatureLevel != null ? a.FeatureLevel.FeatureLevelText : "—");
      }
    }

    public static void BuildVulkanView(PropertyListView plv, ApiSupport api) {
      plv.ResetContent();
      var sect = plv.AddSection(L("CatVulkan", "Vulkan"));
      plv.AddRow(sect, "Instance Version", api.Vulkan ?? "—");
      plv.AddRow(sect, "ICD Loader",
        api.Vulkan != null && api.Vulkan != "Not installed"
          ? "vulkan-1.dll detected" : "Not detected");
    }

    // ----------------------------- Live sensors -----------------------------

    public static void BuildSensorsView(PropertyListView plv,
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors) {
      plv.ResetContent();

      foreach (var a in adapters) {
        var sect = plv.AddSection(a.Name);
        foreach (var s in a.Sensors) {
          var row = plv.AddRow(sect, FormatSensorLabel(s), FormatSensorValue(s));
          row.Tag = s;
        }
      }

      foreach (var m in monitors) {
        var sect = plv.AddSection(m.Name);
        foreach (var s in m.Sensors) {
          var row = plv.AddRow(sect, FormatSensorLabel(s), FormatSensorValue(s));
          row.Tag = s;
        }
      }
    }

    /// <summary>
    /// Updates sensor values in place when the catalog is unchanged; otherwise
    /// rebuilds the list (e.g. a new sensor was registered).
    /// </summary>
    public static void RefreshSensorsView(PropertyListView plv,
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors) {

      int expected = CountSensors(adapters, monitors);
      int tagged = 0;
      if (plv != null) {
        foreach (ListViewItem item in plv.Items) {
          if (item.Tag is ISensor) tagged++;
        }
      }

      if (plv == null || plv.Items.Count == 0 || tagged != expected) {
        BuildSensorsView(plv, adapters, monitors);
        return;
      }

      RefreshSensorsLiveValues(plv);
    }

    private static int CountSensors(
      IList<DisplayAdapterHardware> adapters,
      IList<MonitorHardware> monitors) {

      int n = 0;
      if (adapters != null) {
        foreach (var a in adapters) n += a.Sensors.Length;
      }
      if (monitors != null) {
        foreach (var m in monitors) n += m.Sensors.Length;
      }
      return n;
    }

    /// <summary>
    /// Updates sensor value cells in place (no list rebuild).
    /// </summary>
    public static void RefreshSensorsLiveValues(PropertyListView plv) {
      if (plv == null || plv.Items.Count == 0) return;

      plv.BeginUpdate();
      try {
        foreach (ListViewItem item in plv.Items) {
          if (item.Tag is ISensor sensor)
            SetValueIfChanged(item, FormatSensorValue(sensor));
        }
      } finally {
        plv.EndUpdate();
      }
    }

    // ----------------------------- Helpers ----------------------------------

    private static void SetValueIfChanged(ListViewItem item, string newValue) {
      if (item.SubItems.Count < 2) return;
      string text = newValue ?? string.Empty;
      if (item.SubItems[1].Text != text)
        item.SubItems[1].Text = text;
    }

    private static string L(string key, string fallback) {
      string s = Strings.ResourceManager.GetString(key,
        LocalizationManager.CurrentCulture);
      return string.IsNullOrEmpty(s) ? fallback : s;
    }

    private static string FormatBusType(DisplayAdapterHardware a) {
      // Mimics AIDA64's left column: "PCI Express 4.0 x16:" or "Integrated:".
      if (a.Pci.HasValue) {
        bool integrated = a.Pci.VendorId == 0x8086 ||
          (a.Name != null && a.Name.IndexOf("UHD", StringComparison.OrdinalIgnoreCase) >= 0);
        return integrated ? L("BusIntegrated", "Integrated:")
                          : L("BusPciExpress", "PCI Express:");
      }
      return L("BusAdapter", "Adapter:");
    }

    private static string FormatPhysicalSize(MonitorDescriptor d) {
      if (!d.MaxHorizontalCm.HasValue || !d.MaxVerticalCm.HasValue) return "—";
      string s = d.MaxHorizontalCm.Value.ToString("0.#", Inv) + " × " +
        d.MaxVerticalCm.Value.ToString("0.#", Inv) + " cm";
      if (d.DiagonalInches.HasValue) {
        s += "  (" + d.DiagonalInches.Value.ToString("0.0", Inv) + " inch)";
      }
      return s;
    }

    private static string FormatMemory(DisplayAdapterHardware a) {
      var dxgi = a.Dxgi;
      if (dxgi.HasValue && dxgi.Value.DedicatedVideoMemoryBytes > 0) {
        return FormatBytes(dxgi.Value.DedicatedVideoMemoryBytes);
      }
      if (a.AdapterRamBytes.HasValue && a.AdapterRamBytes.Value > 0) {
        return FormatBytes((ulong)a.AdapterRamBytes.Value);
      }
      return "—";
    }

    private static string FormatBytes(ulong bytes) {
      if (bytes >= 1073741824UL) {
        return (bytes / 1073741824.0).ToString("0.##", Inv) + " GB";
      }
      if (bytes >= 1048576UL) {
        return (bytes / 1048576.0).ToString("0", Inv) + " MB";
      }
      return bytes.ToString(Inv) + " B";
    }

    private static string FormatCurrentMode(DisplayAdapterHardware a) {
      float? w = null, h = null, hz = null;
      foreach (var s in a.Sensors) {
        if (s.Name == "Current Width") w = s.Value;
        else if (s.Name == "Current Height") h = s.Value;
        else if (s.Name == "Refresh Rate (Hz)") hz = s.Value;
      }
      if (!w.HasValue || !h.HasValue) return "—";
      string r = w.Value.ToString("0") + " × " + h.Value.ToString("0");
      if (hz.HasValue) r += " @ " + hz.Value.ToString("0") + " Hz";
      return r;
    }

    private static string FormatSensorLabel(ISensor s) {
      return s.Name ?? string.Empty;
    }

    private static string FormatSensorValue(ISensor s) {
      if (!s.Value.HasValue) return "—";
      string unit = FormatSensorAxisUnit(s);
      return s.Value.Value.ToString("0.###", Inv) + unit;
    }

    /// <summary>Y-axis suffix for charts and formatted values.</summary>
    internal static string FormatSensorAxisUnit(ISensor s) {
      string n = s.Name ?? string.Empty;
      switch (s.SensorType) {
        case SensorType.Temperature: return " °C";
        case SensorType.Clock: return " MHz";
        case SensorType.Load: return " %";
        case SensorType.Voltage: return " V";
        case SensorType.Data: return " GB";
        case SensorType.SmallData: return " MB";
        case SensorType.Throughput: return " MB/s";
        case SensorType.Fan: return " RPM";
        case SensorType.Power: return " W";
        case SensorType.Factor:
          if (n.IndexOf("(cm)", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Physical", StringComparison.OrdinalIgnoreCase) >= 0 &&
              n.IndexOf("cm", StringComparison.OrdinalIgnoreCase) >= 0)
            return " cm";
          if (n.IndexOf("(in)", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Diagonal", StringComparison.OrdinalIgnoreCase) >= 0)
            return " in";
          if (n.IndexOf("(px)", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Preferred", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Current Width", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Current Height", StringComparison.OrdinalIgnoreCase) >= 0)
            return " px";
          if (n.IndexOf("Hz", StringComparison.OrdinalIgnoreCase) >= 0 ||
              n.IndexOf("Refresh", StringComparison.OrdinalIgnoreCase) >= 0)
            return " Hz";
          return string.Empty;
        default:
          return string.Empty;
      }
    }

    private static string VendorFullName(DisplayAdapterHardware a) {
      uint v = a.Pci.HasValue ? a.Pci.VendorId :
        (a.Dxgi.HasValue ? a.Dxgi.Value.VendorId : 0u);
      switch (v) {
        case 0x10DE: return "NVIDIA Corporation";
        case 0x1002: return "Advanced Micro Devices, Inc.";
        case 0x1022: return "Advanced Micro Devices, Inc.";
        case 0x8086: return "Intel Corporation";
        case 0x5143: return "Qualcomm Inc.";
        case 0x106B: return "Apple Inc.";
        default:     return a.Vendor;
      }
    }
  }
}
