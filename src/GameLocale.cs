using System;
using System.IO;

internal static class GameLocale
{
    internal static void Apply()
    {
        if (Preferences.Current.Language != "auto")
        {
            Texts.UseLocale(Preferences.Current.Language, "en");
            return;
        }
        string loadedCode = Localization.GetLocale()?.Code;
        switch (Localization.GetSelectedLanguageType())
        {
            case Localization.SelectedLanguageType.Preinstalled:
                Texts.UseLocale(Localization.GetCurrentLanguageCode(), loadedCode);
                break;
            case Localization.SelectedLanguageType.UGC:
                Texts.UseLocale(WorkshopChineseCode(loadedCode), loadedCode);
                break;
            default:
                Texts.UseLocale(loadedCode, "en");
                break;
        }
    }

    internal static TMPro.TMP_FontAsset Font(string language = null)
    {
        string selected = language ?? Preferences.Current.Language;
        string font = selected switch
        {
            "zh-Hans" or "zh-Hant" => "NotoSansCJKsc-Regular",
            "ko" => "NotoSansCJKkr-Regular",
            "ru" or "en" or "de" => "RobotoCondensed-Regular",
            _ => null
        };
        return (font == null ? null : Localization.GetFont(font)) ?? Localization.FontAsset ?? TMPro.TMP_Settings.defaultFontAsset;
    }

    // Klei canonicalizes Chinese Workshop packs to "zh". Read the PO header
    // to retain the original script or region when the translator specified it.
    private static string WorkshopChineseCode(string code)
    {
        if (!string.Equals(code, "zh", StringComparison.OrdinalIgnoreCase))
            return code;

        string modId = LanguageOptionsScreen.GetSavedLanguageMod();
        var mod = Global.Instance?.modManager.mods.Find(candidate => candidate.label.id == modId);
        if (mod == null || string.IsNullOrEmpty(mod.ContentPath))
            return code;

        try
        {
            using (var reader = new StreamReader(Path.Combine(mod.ContentPath, "strings.po")))
            {
                for (int index = 0; index < 100; index++)
                {
                    string line = reader.ReadLine()?.Trim();
                    if (line == null || line.StartsWith("msgctxt ", StringComparison.Ordinal))
                        break;
                    const string field = "\"Language:";
                    if (line.StartsWith(field, StringComparison.Ordinal))
                        return line.Substring(field.Length).Replace("\\n", "").Trim(' ', '"');
                }
            }
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            ErrorGuard.Log("GameLocale.WorkshopChineseCode", error);
        }
        return code;
    }
}
