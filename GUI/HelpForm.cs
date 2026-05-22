/*
  Help viewer — loads the embedded HTML help file matching the current
  UI culture into a WebBrowser control.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

using VMViewer.Utilities.Localization;

namespace VMViewer.GUI {

  public class HelpForm : Form {

    public HelpForm() {
      Text = Strings.HelpTitle ?? "Help";
      Width = 900;
      Height = 700;
      StartPosition = FormStartPosition.CenterParent;
      MinimizeBox = false;
      MaximizeBox = true;
      ShowIcon = false;

      MinimumSize = new Size(560, 400);

      var bottom = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(8) };
      var close = new Button {
        Text = Strings.HelpClose ?? "Close",
        DialogResult = DialogResult.OK,
        Width = 100,
        Dock = DockStyle.Right
      };
      close.Click += (s, e) => Close();
      bottom.Controls.Add(close);
      Controls.Add(bottom);

      var browser = new WebBrowser {
        Dock = DockStyle.Fill,
        ScriptErrorsSuppressed = true,
        WebBrowserShortcutsEnabled = false,
        IsWebBrowserContextMenuEnabled = false,
        AllowWebBrowserDrop = false
      };
      Controls.Add(browser);

      AcceptButton = close;
      CancelButton = close;

      string html = LoadLocalizedHelp();
      browser.DocumentText = html;

      ThemeManager.Apply(this);
    }

    private static string LoadLocalizedHelp() {
      bool ukrainian = Thread.CurrentThread.CurrentUICulture != null &&
        Thread.CurrentThread.CurrentUICulture.Name.StartsWith("uk",
          StringComparison.OrdinalIgnoreCase);

      string resourceName = ukrainian
        ? "VMViewer.Resources.help.help_uk.html"
        : "VMViewer.Resources.help.help_en.html";

      try {
        var asm = Assembly.GetExecutingAssembly();
        using (Stream stream = asm.GetManifestResourceStream(resourceName)) {
          if (stream == null) return "<html><body><p>Help resource not found.</p></body></html>";
          using (var reader = new StreamReader(stream, Encoding.UTF8)) {
            return reader.ReadToEnd();
          }
        }
      } catch (Exception ex) {
        return "<html><body><pre>" + ex.Message + "</pre></body></html>";
      }
    }
  }
}
