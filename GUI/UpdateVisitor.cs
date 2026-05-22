/* Курсовий проєкт: Сидорук А.В., КІ-304 */

using System;
using System.Collections.Generic;
using VMViewer.Hardware;

namespace VMViewer.GUI {
  public class UpdateVisitor : IVisitor {
    public void VisitComputer(IComputer computer) {
      computer.Traverse(this);
    }

    public void VisitHardware(IHardware hardware) {
      hardware.Update();
      foreach (IHardware subHardware in hardware.SubHardware)
        subHardware.Accept(this);
    }

    public void VisitSensor(ISensor sensor) { }

    public void VisitParameter(IParameter parameter) { }
  }
}
