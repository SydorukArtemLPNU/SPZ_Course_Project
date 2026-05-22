/*
  Heuristic GPU codename / architecture / fab process inference from adapter
  names. Mirrors the "Architecture" section AIDA64 shows for each GPU
  (e.g. "AMD VLIW5", "NVIDIA Ampere, TSMC 8 nm"). The lookup is name-based
  rather than device-ID-based, which trades some precision for portability
  (no need for a large bundled DB) but still covers the vast majority of
  consumer hardware shipped over the last decade.
  КП Сидорук А.В., КІ-304.
*/

using System;

namespace VMViewer.Hardware.Display {

  public class GpuArchInfo {
    public string Codename { get; set; }
    public string Architecture { get; set; }
    public string FabProcess { get; set; }
    public string Family { get; set; }
  }

  public static class GpuArchLookup {

    public static GpuArchInfo Resolve(string adapterName, uint vendorId) {
      if (string.IsNullOrEmpty(adapterName)) return null;
      string n = adapterName.ToUpperInvariant();

      switch (vendorId) {
        case 0x10DE: return ResolveNvidia(n);
        case 0x1002: return ResolveAmd(n);
        case 0x8086: return ResolveIntel(n);
        default:     return null;
      }
    }

    private static GpuArchInfo ResolveNvidia(string n) {
      // RTX 40-series (Ada Lovelace, TSMC 4N).
      if (Contains(n, "RTX 50") || Contains(n, "RTX5"))
        return Make("Blackwell GB20x", "NVIDIA Blackwell", "TSMC 4NP", "GeForce RTX 50");
      if (Contains(n, "RTX 40") || Contains(n, "RTX4"))
        return Make("Ada AD10x", "NVIDIA Ada Lovelace", "TSMC 4N (5 nm)", "GeForce RTX 40");
      if (Contains(n, "RTX 30") || Contains(n, "RTX3"))
        return Make("Ampere GA10x", "NVIDIA Ampere", "Samsung 8 nm", "GeForce RTX 30");
      if (Contains(n, "RTX 20") || Contains(n, "RTX2"))
        return Make("Turing TU10x", "NVIDIA Turing", "TSMC 12 nm FFN", "GeForce RTX 20");
      if (Contains(n, "GTX 16") || Contains(n, "GTX16"))
        return Make("Turing TU11x", "NVIDIA Turing", "TSMC 12 nm FFN", "GeForce GTX 16");
      if (Contains(n, "GTX 10") || Contains(n, "GTX10") || Contains(n, "TITAN X (PASCAL)"))
        return Make("Pascal GP10x", "NVIDIA Pascal", "TSMC 16 nm FF+", "GeForce GTX 10");
      if (Contains(n, "GTX 9") || Contains(n, "TITAN X (MAXWELL)") || Contains(n, "TITAN X"))
        return Make("Maxwell GM20x", "NVIDIA Maxwell 2.0", "TSMC 28 nm", "GeForce GTX 9");
      if (Contains(n, "GTX 7") || Contains(n, "GTX TITAN"))
        return Make("Kepler GK11x", "NVIDIA Kepler", "TSMC 28 nm", "GeForce GTX 7");
      if (Contains(n, "GTX 6"))
        return Make("Kepler GK10x", "NVIDIA Kepler", "TSMC 28 nm", "GeForce GTX 6");
      if (Contains(n, "GTX 5"))
        return Make("Fermi 2.0 GF11x", "NVIDIA Fermi 2.0", "TSMC 40 nm", "GeForce GTX 5");
      if (Contains(n, "GTX 4"))
        return Make("Fermi GF10x", "NVIDIA Fermi", "TSMC 40 nm", "GeForce GTX 4");
      if (Contains(n, "MX") && Contains(n, "GEFORCE"))
        return Make("Pascal/Turing GP108/TU117", "NVIDIA Pascal/Turing", "TSMC 14–16 nm", "GeForce MX");
      if (Contains(n, "QUADRO RTX"))
        return Make("Turing TU10x", "NVIDIA Turing", "TSMC 12 nm FFN", "Quadro RTX");
      if (Contains(n, "RTX A"))
        return Make("Ampere GA10x", "NVIDIA Ampere", "Samsung 8 nm", "RTX A-series");
      if (Contains(n, "QUADRO"))
        return Make("Quadro", "NVIDIA Quadro", "—", "Quadro");
      if (Contains(n, "TESLA"))
        return Make("Tesla", "NVIDIA Tesla", "—", "Tesla");
      if (Contains(n, "GEFORCE"))
        return Make("GeForce", "NVIDIA GeForce", "—", "GeForce");
      return null;
    }

    private static GpuArchInfo ResolveAmd(string n) {
      if (Contains(n, "RX 9000") || Contains(n, "RX 9070") || Contains(n, "RX 9060"))
        return Make("Navi 4x (RDNA4)", "AMD RDNA 4", "TSMC 4 nm", "Radeon RX 9000");
      if (Contains(n, "RX 7000") || Contains(n, "RX 7900") || Contains(n, "RX 7800") ||
          Contains(n, "RX 7700") || Contains(n, "RX 7600"))
        return Make("Navi 3x (RDNA3)", "AMD RDNA 3", "TSMC 5 nm + 6 nm", "Radeon RX 7000");
      if (Contains(n, "RX 6") || Contains(n, "RX6"))
        return Make("Navi 2x (RDNA2)", "AMD RDNA 2", "TSMC 7 nm", "Radeon RX 6000");
      if (Contains(n, "RX 5") || Contains(n, "RX5"))
        return Make("Navi 1x (RDNA)", "AMD RDNA", "TSMC 7 nm", "Radeon RX 5000");
      if (Contains(n, "VEGA") || Contains(n, "RADEON VII"))
        return Make("Vega 10/20", "AMD GCN 5 (Vega)", "GlobalFoundries 14 nm / TSMC 7 nm", "Radeon Vega");
      if (Contains(n, "RX 580") || Contains(n, "RX 570") || Contains(n, "RX 560") ||
          Contains(n, "RX 550") || Contains(n, "RX 480") || Contains(n, "RX 470") ||
          Contains(n, "RX 460"))
        return Make("Polaris 10/11/12", "AMD GCN 4 (Polaris)", "GlobalFoundries 14 nm LPP", "Radeon RX 400/500");
      if (Contains(n, "R9 FURY") || Contains(n, "FURY"))
        return Make("Fiji", "AMD GCN 3 (Fiji)", "TSMC 28 nm", "Radeon R9 Fury");
      if (Contains(n, "R9 ") || Contains(n, "R7 ") || Contains(n, "R5 "))
        return Make("Hawaii / Tonga / Bonaire", "AMD GCN 2/3", "TSMC 28 nm", "Radeon R-series");
      if (Contains(n, "HD 7"))
        return Make("Tahiti / Pitcairn / Cape Verde", "AMD GCN 1.0", "TSMC 28 nm", "Radeon HD 7000");
      if (Contains(n, "HD 6"))
        return Make("Cayman / Barts / Turks", "AMD VLIW4 / VLIW5", "TSMC 40 nm", "Radeon HD 6000");
      if (Contains(n, "HD 5"))
        return Make("Cypress / Juniper / Redwood", "AMD VLIW5", "TSMC 40 nm", "Radeon HD 5000");
      if (Contains(n, "HD 4"))
        return Make("RV7xx", "AMD VLIW5", "TSMC 55/40 nm", "Radeon HD 4000");
      if (Contains(n, "RADEON"))
        return Make("Radeon", "AMD Radeon", "—", "Radeon");
      return null;
    }

    private static GpuArchInfo ResolveIntel(string n) {
      if (Contains(n, "ARC B"))
        return Make("Battlemage", "Intel Xe2-HPG", "TSMC 5 nm", "Arc B-series");
      if (Contains(n, "ARC A"))
        return Make("Alchemist DG2", "Intel Xe-HPG", "TSMC 6 nm", "Arc A-series");
      if (Contains(n, "IRIS XE") || Contains(n, "IRIS PLUS"))
        return Make("Xe-LP", "Intel Xe-LP", "10 nm SuperFin", "Iris Xe");
      if (Contains(n, "UHD GRAPHICS 7"))
        return Make("Xe-LP iGPU", "Intel Xe-LP (Gen 12)", "Intel 10 nm SuperFin", "UHD Graphics 7xx");
      if (Contains(n, "UHD GRAPHICS 6"))
        return Make("Gen 9.5", "Intel Gen 9.5", "Intel 14 nm++", "UHD Graphics 6xx");
      if (Contains(n, "UHD GRAPHICS"))
        return Make("UHD Graphics", "Intel UHD Graphics", "—", "UHD Graphics");
      if (Contains(n, "HD GRAPHICS 4") || Contains(n, "HD GRAPHICS 5"))
        return Make("Ivy/Haswell iGPU", "Intel Gen 7/7.5", "22 nm", "HD Graphics 4xxx/5xxx");
      if (Contains(n, "HD GRAPHICS"))
        return Make("HD Graphics", "Intel HD Graphics", "—", "HD Graphics");
      if (Contains(n, "GRAPHICS"))
        return Make("Intel iGPU", "Intel Graphics", "—", "Intel Graphics");
      return null;
    }

    private static bool Contains(string haystack, string needle) {
      return haystack.IndexOf(needle, StringComparison.Ordinal) >= 0;
    }

    private static GpuArchInfo Make(string codename, string architecture,
      string fabProcess, string family) {
      return new GpuArchInfo {
        Codename = codename,
        Architecture = architecture,
        FabProcess = fabProcess,
        Family = family
      };
    }
  }
}
