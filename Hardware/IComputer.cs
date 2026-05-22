/* Курсовий проєкт: Сидорук А.В., КІ-304 */

namespace VMViewer.Hardware {

  public delegate void HardwareEventHandler(IHardware hardware);

  public interface IComputer : IElement {

    IHardware[] Hardware { get; }

    // Video-only profile (КП Сидорук А.В., КІ-304): only GPU/Display
    // hardware is enumerated. CPU/Mainboard/RAM/HDD/Fan flags were
    // removed together with the corresponding hardware groups.
    bool GPUEnabled { get; }

    string GetReport();

    event HardwareEventHandler HardwareAdded;
    event HardwareEventHandler HardwareRemoved;
  }
}
