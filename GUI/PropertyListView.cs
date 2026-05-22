/*
  AIDA64-style property list: Field / Value rows grouped under bold section
  headers. Built on a stock WinForms ListView in Details view with native
  group support (Windows ComCtl32 v6).
  КП Сидорук А.В., КІ-304.
*/
using System;
using System.Drawing;
using System.Windows.Forms;

namespace VMViewer.GUI {

  public class PropertyListView : ListView {

    private readonly ColumnHeader fieldColumn;
    private readonly ColumnHeader valueColumn;

    public PropertyListView() {
      View = View.Details;
      FullRowSelect = true;
      GridLines = true;
      HeaderStyle = ColumnHeaderStyle.Nonclickable;
      MultiSelect = false;
      ShowGroups = true;
      UseCompatibleStateImageBehavior = false;
      OwnerDraw = false;
      BorderStyle = BorderStyle.FixedSingle;
      Font = new Font("Segoe UI", 9f);

      fieldColumn = new ColumnHeader {
        Text = "Field",
        TextAlign = HorizontalAlignment.Left,
        Width = 280
      };
      valueColumn = new ColumnHeader {
        Text = "Value",
        TextAlign = HorizontalAlignment.Left,
        Width = 400
      };
      Columns.Add(fieldColumn);
      Columns.Add(valueColumn);
    }

    public ColumnHeader FieldColumn { get { return fieldColumn; } }
    public ColumnHeader ValueColumn { get { return valueColumn; } }

    /// <summary>
    /// Begins a new section (AIDA64 calls them "category headers"). The string
    /// is shown as the ListView group title in semibold by ComCtl32 v6.
    /// </summary>
    public ListViewGroup AddSection(string header) {
      var group = new ListViewGroup(header) { HeaderAlignment = HorizontalAlignment.Left };
      Groups.Add(group);
      return group;
    }

    /// <summary>
    /// Adds a "Field : Value" row inside the last-added section, or at the
    /// top level if no section is active. <paramref name="indent"/> visually
    /// shifts the field right; AIDA64 uses this for nested attributes (e.g.
    /// Architecture → Compute Units).
    /// </summary>
    public ListViewItem AddRow(ListViewGroup group, string field, string value,
      int indent = 0) {
      string prefix = indent > 0 ? new string(' ', indent * 4) : string.Empty;
      var item = new ListViewItem(prefix + (field ?? string.Empty));
      item.SubItems.Add(value ?? string.Empty);
      if (group != null) item.Group = group;
      Items.Add(item);
      return item;
    }

    public ListViewItem AddRow(ListViewGroup group, string field, string value,
      Color valueColor) {
      var item = AddRow(group, field, value);
      item.UseItemStyleForSubItems = false;
      item.SubItems[1].ForeColor = valueColor;
      return item;
    }

    public void ResetContent() {
      Items.Clear();
      Groups.Clear();
    }

    /// <summary>
    /// Sizes columns like AIDA64: a bounded "Field" column (not more than ~330 px)
    /// so values stay relatively close to labels; remainder goes to "Value".
    /// </summary>
    public void AdjustColumnWidths() {
      int total = ClientSize.Width;
      if (total <= 0) return;
      const int minField = 200;
      const int maxField = 330;
      const int minValue = 96;
      // Aim for ~38% to field, but cap maxField so wide windows don't create a huge empty band.
      int field = (int)(total * 0.38);
      if (field < minField) field = Math.Min(minField, total - minValue - 4);
      if (field > maxField) field = maxField;
      int valueW = total - field - 8;
      if (valueW < minValue) {
        valueW = minValue;
        field = Math.Max(120, total - valueW - 8);
      }
      fieldColumn.Width = field;
      valueColumn.Width = Math.Max(minValue, valueW);
    }

    protected override void OnSizeChanged(System.EventArgs e) {
      base.OnSizeChanged(e);
      AdjustColumnWidths();
    }
  }
}
