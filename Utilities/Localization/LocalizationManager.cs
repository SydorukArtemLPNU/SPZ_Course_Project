/*
  Centralized localization control. Persists the user's culture choice via
  PersistentSettings and applies it to the current thread before any UI is
  built. Raises a LanguageChanged event so open forms can re-apply resources.
  КП Сидорук А.В., КІ-304.
*/

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;

namespace VMViewer.Utilities.Localization {

  public static class LocalizationManager {

    public const string SettingKey = "ui.culture";
    private const string DefaultCulture = "en-US";

    public static event EventHandler LanguageChanged;

    public static IList<CultureInfo> SupportedCultures {
      get {
        return new[] {
          new CultureInfo("en-US"),
          new CultureInfo("uk-UA")
        };
      }
    }

    public static CultureInfo CurrentCulture {
      get { return Thread.CurrentThread.CurrentUICulture; }
    }

    public static void ApplyFromSettings(PersistentSettings settings) {
      string code = settings != null
        ? settings.GetValue(SettingKey, DefaultCulture)
        : DefaultCulture;
      try {
        var culture = new CultureInfo(code);
        Thread.CurrentThread.CurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Strings.Culture = culture;
      } catch (CultureNotFoundException) {
        Thread.CurrentThread.CurrentUICulture = new CultureInfo(DefaultCulture);
      }
    }

    public static void SetCulture(string code, PersistentSettings settings) {
      if (string.IsNullOrEmpty(code)) return;
      try {
        var culture = new CultureInfo(code);
        Thread.CurrentThread.CurrentUICulture = culture;
        Thread.CurrentThread.CurrentCulture = culture;
        Strings.Culture = culture;
        if (settings != null) {
          settings.SetValue(SettingKey, code);
        }
        var handler = LanguageChanged;
        if (handler != null) handler(null, EventArgs.Empty);
      } catch (CultureNotFoundException) {
        // ignore, keep current culture
      }
    }
  }
}
