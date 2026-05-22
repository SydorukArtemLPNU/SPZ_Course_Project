/* Курсовий проєкт: Сидорук А.В., КІ-304 */

using System;
using System.Collections.Generic;

namespace VMViewer.Collections {

  public interface IReadOnlyArray<T> : IEnumerable<T> {

    T this[int index] { get; }

    int Length { get; }
    
  }
}
