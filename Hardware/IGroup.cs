/* Курсовий проєкт: Сидорук А.В., КІ-304 */

namespace VMViewer.Hardware {

  internal interface IGroup {

    IHardware[] Hardware { get; }

    string GetReport();

    void Close();
  }

}
