using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klei.CustomSettings;
using Newtonsoft.Json;
using HarmonyLib;

internal sealed class Preferences
{
    internal const float DefaultQuickBuildSeconds = 1f, DefaultSpawnDescriptionDelay = .5f;
    internal const int RecentLimit = 40;
    internal static readonly string[] Languages = { "auto", "zh-Hans", "zh-Hant", "en", "de", "ru", "ko" };
    internal static Preferences Current { get; private set; } = new Preferences();

    // Raised when a saved value needs converting. Files from before 3.4.0 have none.
    public int Format;
    public int BatchSize = 10;
    public bool DefaultBuildingBrush = true;
    public bool FastBlueprintPrinting = true;
    public bool FreeBuildDirectPlacement;
    public bool AllowNeutroniumDestruction;
    public bool SmoothTerrain;
    public bool ChooseStartingDuplicants, ChoosePrintingPod;
    public float QuickBuildSeconds = DefaultQuickBuildSeconds;
    public float SpawnDescriptionDelay = DefaultSpawnDescriptionDelay;
    public bool SpawnDescriptionsEnabled = true;
    public float? LauncherX, LauncherY;
    public string Language = "auto";
    public string ToggleKey = Hotkey.Default.ToString();
    public List<string> FavoriteSpawns = new List<string>();
    public List<string> RecentSpawns = new List<string>();
    public Dictionary<string, string> NewColonies = new Dictionary<string, string>();

    private static string SettingsPath => Path.Combine(KMod.Manager.GetDirectory(), "config", "greglee0.ONIConsolePlus.json");

    internal static bool ValidSeconds(float seconds) => seconds >= .1f && seconds <= 60f;

    internal static void Load()
    {
        string path = SettingsPath;
        try
        {
            // Replace collections instead of appending to the defaults above.
            var settings = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
            if (File.Exists(path))
                Current = JsonConvert.DeserializeObject<Preferences>(File.ReadAllText(path), settings) ?? new Preferences();
        }
        catch (Exception error)
        {
            ErrorGuard.Log("preferences load", error);
            // The next save replaces the file. Keep the unreadable one so its settings can be recovered by hand.
            try { File.Copy(path, path + ".bad", true); }
            catch (Exception copyError) { ErrorGuard.Log("preferences backup", copyError); }
        }
        Current.Repair();
        Hotkey.Use(Current.ToggleKey);
    }

    private void Repair()
    {
        // Two seconds was the old default, chosen when the description covered the list.
        if (Format < 1 && SpawnDescriptionDelay == 2f) SpawnDescriptionDelay = DefaultSpawnDescriptionDelay;
        Format = 1;
        BatchSize = Math.Max(1, BatchSize);
        if (!ValidSeconds(QuickBuildSeconds)) QuickBuildSeconds = DefaultQuickBuildSeconds;
        if (!ValidSeconds(SpawnDescriptionDelay)) SpawnDescriptionDelay = DefaultSpawnDescriptionDelay;
        if (!Languages.Contains(Language)) Language = "auto";
        FavoriteSpawns ??= new List<string>();
        RecentSpawns ??= new List<string>();
        NewColonies ??= new Dictionary<string, string>();
    }

    internal static void Save()
    {
        string path = SettingsPath;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonConvert.SerializeObject(Current, Formatting.Indented));
        if (File.Exists(path))
            File.Replace(temporary, path, null);
        else
            File.Move(temporary, path);
    }

    // Applies a value and writes it to disk, or puts the old one back and returns false.
    internal static bool TryChange<T>(Func<T> read, System.Action<T> write, T value)
    {
        T previous = read();
        if (Equals(previous, value)) return true;
        write(value);
        if (TrySave()) return true;
        write(previous);
        return false;
    }

    // Back to the defaults, except for lists the player built up by hand.
    internal static bool TryReset()
    {
        var previous = Current;
        Current = new Preferences { Format = 1, FavoriteSpawns = previous.FavoriteSpawns, RecentSpawns = previous.RecentSpawns, NewColonies = previous.NewColonies };
        bool saved = TrySave();
        if (!saved) Current = previous;
        Hotkey.Use(Current.ToggleKey);
        return saved;
    }

    internal static bool TrySave()
    {
        try
        {
            Save();
            return true;
        }
        catch (Exception error)
        {
            ErrorGuard.Log("preferences save", error);
            return false;
        }
    }

    internal static bool IsFavorite(string id) => Current.FavoriteSpawns.Contains(id);

    internal static bool ToggleFavorite(string id)
    {
        var list = Current.FavoriteSpawns;
        int index = list.IndexOf(id);
        if (index >= 0) list.RemoveAt(index);
        else list.Add(id);
        if (TrySave()) return true;
        if (index >= 0) list.Insert(index, id);
        else list.Remove(id);
        return false;
    }

    internal static void RememberSpawn(string id)
    {
        var list = Current.RecentSpawns;
        if (list.Count > 0 && list[0] == id) return;
        list.Remove(id);
        list.Insert(0, id);
        if (list.Count > RecentLimit) list.RemoveRange(RecentLimit, list.Count - RecentLimit);
        TrySave();
    }

    internal static IEnumerable<SettingConfig> Difficulty => new[]
    {
        CustomGameSettingConfigs.ImmuneSystem, CustomGameSettingConfigs.CalorieBurn, CustomGameSettingConfigs.Morale,
        CustomGameSettingConfigs.Durability, CustomGameSettingConfigs.MeteorShowers, CustomGameSettingConfigs.Stress,
        CustomGameSettingConfigs.StressBreaks, CustomGameSettingConfigs.Radiation, CustomGameSettingConfigs.BionicWattage,
        CustomGameSettingConfigs.DemoliorDifficulty, CustomGameSettingConfigs.SandboxMode, CustomGameSettingConfigs.FastWorkersMode
    };

    // Expose only this requested debug-only option without enabling debug mode.
    internal static bool ShowDifficulty(SettingConfig config) => config.ShowInUI() ||
        (config == CustomGameSettingConfigs.FastWorkersMode && !config.deprecated && !config.hide_in_ui &&
            DlcManager.IsAllContentSubscribed(config.required_content));
}

[HarmonyPatch(typeof(WorldGenScreen), "OnSpawn")]
internal static class NewColonyDefaults
{
    private static void Prefix()
    {
        var settings = CustomGameSettings.Instance;
        if (settings == null || Preferences.Current.NewColonies.Count == 0)
            return;
        var cluster = settings.GetCurrentClusterLayout();
        foreach (var config in Preferences.Difficulty)
        {
            if (Preferences.Current.NewColonies.TryGetValue(config.id, out string id) &&
                Preferences.ShowDifficulty(config) && config.IsAvailableForCluster(cluster) && config.GetLevels().Any(level => level.id == id))
                settings.SetQualitySetting(config, id);
        }
    }
}
