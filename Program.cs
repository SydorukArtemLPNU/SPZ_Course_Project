/* Курсовий проєкт: Сидорук А.В., КІ-304 */

using System;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

using VMViewer.GUI;
using VMViewer.Utilities;
using VMViewer.Utilities.Localization;

namespace VMViewer {
  public static class Program {

    [STAThread]
    public static void Main() {
      // Wire up unhandled-exception handlers in BOTH Debug and Release builds.
      // Without these, an exception thrown from MainForm's constructor falls
      // through to the default Windows crash dialog ("Прекращена работа
      // программы…"), giving the user no diagnostic information at all.
      Application.ThreadException +=
        new ThreadExceptionEventHandler(Application_ThreadException);
      Application.SetUnhandledExceptionMode(
        UnhandledExceptionMode.CatchException);

      AppDomain.CurrentDomain.UnhandledException +=
        new UnhandledExceptionEventHandler(CurrentDomain_UnhandledException);

      if (!AllRequiredFilesAvailable() || !IsNetFramework45Installed())
        Environment.Exit(0);

      // Bootstrap culture + theme from persisted settings before any UI is built.
      var settings = new PersistentSettings();
      settings.Load(Path.ChangeExtension(Application.ExecutablePath, ".config"));
      LocalizationManager.ApplyFromSettings(settings);
      ThemeManager.ApplyFromSettings(settings);

      Application.EnableVisualStyles();
      Application.SetCompatibleTextRenderingDefault(false);

      using (var form = new MainForm(settings)) {
        form.FormClosed += delegate { Application.Exit(); };
        Application.Run(form);
      }
    }

    private static bool IsFileAvailable(string fileName) {
      string path = Path.GetDirectoryName(Application.ExecutablePath) +
        Path.DirectorySeparatorChar;

      if (!File.Exists(path + fileName)) {
        MessageBox.Show("The following file could not be found: " + fileName +
          "\nPlease extract all files from the archive.", "Error",
           MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
      }
      return true;
    }

    private static bool AllRequiredFilesAvailable() {
      // Video-only profile: the GUI now uses only stock WinForms controls,
      // so the bundled third-party DLLs (Aga.Controls, OxyPlot) are gone.
      return IsFileAvailable("VMViewerLib.dll");
    }

    private static bool IsNetFramework45Installed() {
      try {
        return TryGetDefaultDllImportSearchPathsAttributeType() != null;
      } catch (TypeLoadException) {
        MessageBox.Show(
          "This application requires the .NET Framework 4.5 or a later version.\n" +
          "Please install the latest .NET Framework. For more information, see\n\n" +
          "https://dotnet.microsoft.com/download/dotnet-framework",
          "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        return false;
      }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static Type TryGetDefaultDllImportSearchPathsAttributeType() {
      return typeof(DefaultDllImportSearchPathsAttribute);
    }

    private static void ReportException(Exception e) {
      // Лише локальне вікно з деталями; зовнішні звіти про збої не надсилаються.
      Version version = typeof(Program).Assembly.GetName().Version;
      string report =
        "Version: " + version + Environment.NewLine +
        "OS: " + Environment.OSVersion + Environment.NewLine +
        "Process Type: " + (IntPtr.Size == 4 ? "32-Bit" : "64-Bit") +
        Environment.NewLine + Environment.NewLine +
        (e == null ? "(no exception)" : e.ToString());

      MessageBox.Show(report, "V&M Viewer — Unhandled Exception",
        MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void Application_ThreadException(object sender,
      ThreadExceptionEventArgs e) {
      try {
        ReportException(e.Exception);
      } catch { } finally {
        Application.Exit();
      }
    }

    public static void CurrentDomain_UnhandledException(object sender,
      UnhandledExceptionEventArgs args) {
      try {
        if (args.ExceptionObject is Exception e) ReportException(e);
      } catch { } finally {
        Environment.Exit(0);
      }
    }
  }
}
