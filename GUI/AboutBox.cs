/* Курсовий проєкт: Сидорук А.В., КІ-304 */

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;

namespace VMViewer.GUI {
  public partial class AboutBox : Form {
    public AboutBox() {
      InitializeComponent();
      this.Font = SystemFonts.MessageBoxFont;
      this.label3.Text = "Version " + 
        System.Windows.Forms.Application.ProductVersion;

      projectLinkLabel.Visible = false;
      LoadApplicationIcon();
    }

    private void LoadApplicationIcon() {
      using (var stream = typeof(AboutBox).Assembly
          .GetManifestResourceStream("VMViewer.Resources.smallicon.ico")) {
        if (stream == null)
          return;
        using (var icon = new Icon(stream, 48, 48))
          pictureBox1.Image = icon.ToBitmap();
      }
    }

    private void linkLabel_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e) {
      // Посилання приховано; обробник залишено для сумісності з Designer.
    }

  }
}
