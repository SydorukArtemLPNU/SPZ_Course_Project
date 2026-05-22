/*
  3-letter EISA / PNP manufacturer code → vendor name lookup. The full PnP-ID
  registry has ~3000 entries; this list covers the ~120 codes that account for
  >99% of consumer monitors and graphics adapters.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;

namespace VMViewer.Hardware.Display {

  public static class PnpVendorLookup {

    private static readonly IDictionary<string, string> Map =
      new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        // --- monitor / panel manufacturers ---
        { "ACI", "Asus" },
        { "ACR", "Acer" },
        { "AIC", "AG Neovo" },
        { "AOC", "AOC" },
        { "API", "Acer America" },
        { "APP", "Apple" },
        { "AUO", "AU Optronics" },
        { "BBY", "Insignia (Best Buy)" },
        { "BEN", "BenQ" },
        { "BNQ", "BenQ" },
        { "BOE", "BOE Display" },
        { "CHI", "Chi Mei Optoelectronics" },
        { "CMI", "Chi Mei Optoelectronics" },
        { "CMN", "Chimei Innolux" },
        { "CMO", "Chi Mei Optoelectronics" },
        { "CPL", "Compal" },
        { "CPQ", "Compaq" },
        { "CTL", "CTL" },
        { "CTX", "CTX" },
        { "DEL", "Dell" },
        { "DGC", "Digital" },
        { "DON", "Daewoo" },
        { "DTL", "Digital" },
        { "ELE", "Element" },
        { "ENC", "Eizo" },
        { "EIZ", "Eizo" },
        { "EMA", "eMachines" },
        { "EPI", "Envision Peripherals" },
        { "FUS", "Fujitsu Siemens" },
        { "GBT", "Gigabyte" },
        { "GSM", "LG (GoldStar)" },
        { "GWY", "Gateway" },
        { "HEC", "Hyundai ImageQuest" },
        { "HEI", "Hyundai" },
        { "HIQ", "Hyundai ImageQuest" },
        { "HIT", "Hitachi" },
        { "HKC", "HKC" },
        { "HPN", "HP" },
        { "HSD", "Hannspree" },
        { "HSL", "Hansol" },
        { "HSP", "Hannspree" },
        { "HTC", "Hitachi" },
        { "HWP", "HP" },
        { "IBM", "IBM" },
        { "ICB", "Sanyo" },
        { "IFS", "InFocus" },
        { "INX", "Innolux" },
        { "INL", "InnoLux Display" },
        { "IQT", "Hyundai ImageQuest" },
        { "IVM", "Iiyama" },
        { "IVO", "InfoVision" },
        { "JEN", "Acer" },
        { "JVC", "JVC" },
        { "KOA", "Konka" },
        { "LCD", "Toshiba" },
        { "LEN", "Lenovo" },
        { "LGD", "LG Display" },
        { "LGE", "LG Electronics" },
        { "LNX", "Lanix" },
        { "LPL", "LG.Philips LCD" },
        { "LTN", "Lite-On" },
        { "MAX", "Belinea" },
        { "MEI", "Panasonic" },
        { "MED", "Medion" },
        { "MEL", "Mitsubishi" },
        { "MIR", "miro" },
        { "MJI", "Marantz" },
        { "MOM", "Mag InnoVision" },
        { "MSI", "MSI" },
        { "MTC", "Mitac" },
        { "MTS", "Microtek" },
        { "NAN", "Nanao" },
        { "NEC", "NEC" },
        { "NOK", "Nokia" },
        { "ONK", "Onkyo" },
        { "PCK", "Packard Bell" },
        { "PHL", "Philips" },
        { "PNS", "Panasonic" },
        { "PTS", "Plus" },
        { "QDS", "Quanta Display" },
        { "QMX", "Gateway" },
        { "RAT", "Rational Tech." },
        { "REL", "Relisys" },
        { "RJT", "Sun (Ricoh)" },
        { "ROW", "Goldstar" },
        { "RTK", "Realtek" },
        { "SAM", "Samsung" },
        { "SDC", "Samsung Display" },
        { "SEC", "Seiko Epson" },
        { "SEM", "Samsung" },
        { "SHP", "Sharp" },
        { "SII", "Silicon Image" },
        { "SKY", "Sky" },
        { "SMC", "Samsung" },
        { "SNI", "Siemens Nixdorf" },
        { "SNY", "Sony" },
        { "SPT", "Sceptre" },
        { "SRC", "Shamrock" },
        { "STD", "STD" },
        { "STN", "Samtron" },
        { "SUN", "Sun Microsystems" },
        { "TAT", "Tatung" },
        { "TBD", "TBD" },
        { "TOS", "Toshiba" },
        { "TSB", "Toshiba" },
        { "UNK", "Unknown" },
        { "VIZ", "Vizio" },
        { "VSC", "ViewSonic" },
        { "WAC", "Wacom" },
        { "XER", "Xerox" },
        // --- graphics adapter PCI vendor codes (for completeness) ---
        { "PCI\\VEN_10DE", "NVIDIA" },
        { "PCI\\VEN_1002", "AMD/ATI" },
        { "PCI\\VEN_8086", "Intel" },
        { "PCI\\VEN_15AD", "VMware" },
        { "PCI\\VEN_1414", "Microsoft" }
      };

    public static string Resolve(string code) {
      if (string.IsNullOrWhiteSpace(code)) return null;
      string trimmed = code.Trim().ToUpperInvariant();
      string name;
      return Map.TryGetValue(trimmed, out name) ? name : null;
    }

    public static string ResolveOrCode(string code) {
      string name = Resolve(code);
      return name ?? code;
    }
  }
}
