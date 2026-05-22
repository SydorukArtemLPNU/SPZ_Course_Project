/* Курсовий проєкт: Сидорук А.В., КІ-304 */

namespace VMViewer.Hardware {
  
  public interface IElement {
    // accept visitor on this element
    void Accept(IVisitor visitor);

    // call accept(visitor) on all child elements (called only from visitors)
    void Traverse(IVisitor visitor);
  }

}
