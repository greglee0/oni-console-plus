using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;

internal static class Texts
{
    private static readonly Dictionary<string, Dictionary<string, string>> Catalogs =
        new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

    private static string current = "en";

    internal static void UseLocale(string gameCode, string loadedCode)
    {
        current = ResolveLocale(string.IsNullOrWhiteSpace(gameCode) ? loadedCode : gameCode);
    }

    internal static string ResolveLocale(string code)
    {
        string[] parts = (code ?? "").Trim().ToLowerInvariant().Replace('_', '-').Split('-');
        switch (parts[0])
        {
            case "zh":
                if (Array.IndexOf(parts, "hans") >= 0)
                    return "zh-Hans";
                foreach (string part in parts)
                    if (part == "hant" || part == "tw" || part == "hk" || part == "mo")
                        return "zh-Hant";
                return "zh-Hans";
            case "ru":
                return "ru";
            case "ko":
                return "ko";
            case "de":
                return "de";
            default:
                return "en";
        }
    }

    internal static string Get(string key, params object[] args)
    {
        return Translate(current, key, args);
    }

    internal static string Translate(string locale, string key, params object[] args)
    {
        string text;
        if (!Load(locale).TryGetValue(key, out text) || string.IsNullOrEmpty(text))
        {
            if (!Load("en").TryGetValue(key, out text))
                text = key;
        }
        return args.Length == 0 ? text : string.Format(CultureInfo.InvariantCulture, text, args);
    }

    private static Dictionary<string, string> Load(string locale)
    {
        if (!Catalogs.TryGetValue(locale, out var catalog))
        {
            using (Stream stream = typeof(Texts).Assembly.GetManifestResourceStream("OniConsolePlus.translations." + locale + ".json"))
            using (StreamReader reader = stream == null ? null : new StreamReader(stream))
            {
                catalog = reader == null
                    ? new Dictionary<string, string>()
                    : JsonConvert.DeserializeObject<Dictionary<string, string>>(reader.ReadToEnd());
            }
            Catalogs.Add(locale, catalog);
        }
        return catalog;
    }
}
