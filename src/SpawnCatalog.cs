using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

internal static class SpawnCatalog
{
    internal const float DefaultMassKg = 100f;

    internal static readonly string[] Categories = { "all", "favorite", "recent", "metal", "solid", "liquid", "gas", "food",
        "seed", "egg", "equipment", "industrial", "building", "life", "other", "mod" };

    private static readonly Dictionary<Tag, string> Sources = new Dictionary<Tag, string>();
    internal sealed class Entry
    {
        internal string Id, Name, Category, Source;
        internal KPrefabID Prefab;
        internal BuildingDef Building;
        internal Element Element;
        internal bool IsModded;
        // Parts the game builds by itself, such as the pipe stubs carried by plug slugs. They are
        // listed under Other and found by searching, but do not clutter the full list.
        internal bool IsInternal;
        internal bool IsFluid => Element != null && (Element.IsLiquid || Element.IsGas);
        private string description;

        internal string Description()
        {
            if (description != null) return description;
            var lines = new List<string>();
            void Add(string text)
            {
                if (string.IsNullOrWhiteSpace(text) || text.StartsWith("MISSING.", StringComparison.OrdinalIgnoreCase)) return;
                text = STRINGS.UI.StripLinkFormatting(text).Trim();
                if (!lines.Contains(text)) lines.Add(text);
            }
            if (Building != null)
            {
                Add(Building.Effect);
                Add(Building.Desc);
            }
            else if (Element != null)
                Add(Element.Description());
            else
            {
                Add(Prefab.GetComponent<InfoDescription>()?.description);
                var element = ElementLoader.GetElement(Prefab.PrefabTag);
                if (element != null) Add(element.Description());
                if (lines.Count == 0)
                {
                    string id = Id.ToUpperInvariant();
                    foreach (string group in new[] { "CREATURES.SPECIES", "CREATURES.SPECIES.SEEDS", "ITEMS.FOOD", "ITEMS.INDUSTRIAL_PRODUCTS", "ITEMS.EQUIPMENT", "ITEMS" })
                    {
                        if (Strings.TryGet(new StringKey("STRINGS." + group + "." + id + ".DESC"), out var text)) Add(text.String);
                        if (lines.Count != 0) break;
                    }
                }
            }
            return description = string.Join("\n", lines);
        }

        internal Tuple<Sprite, Color> Icon()
        {
            if (Building != null) return new Tuple<Sprite, Color>(Building.GetUISprite(), Color.white);
            if (Element != null) return Def.GetUISprite(Element);
            if (Prefab.HasTag(GameTags.BaseMinion)) return new Tuple<Sprite, Color>(BaseMinionConfig.GetSpriteForMinionModel(Prefab.PrefabTag), Color.white);
            var anim = Prefab.GetComponent<KBatchedAnimController>();
            return anim != null && anim.AnimFiles.Length > 0 && anim.AnimFiles[0] != null ? Def.GetUISprite(Prefab.gameObject) : null;
        }
    }

    [HarmonyPatch(typeof(Assets), nameof(Assets.AddPrefab))]
    private static class TrackPrefabSource
    {
        private static readonly System.Reflection.FieldInfo SpawnCallbacks = AccessTools.Field(typeof(KPrefabID), "prefabSpawnFn");

        private static void Postfix(KPrefabID prefab)
        {
            // Entity configurations retain their registered callbacks after registration.
            if (!(SpawnCallbacks?.GetValue(prefab) is Delegate callbacks)) return;
            foreach (var method in callbacks.GetInvocationList()) Credit(prefab.PrefabTag, method.Method.DeclaringType.Assembly);
        }
    }

    [HarmonyPatch(typeof(BuildingConfigManager), nameof(BuildingConfigManager.RegisterBuilding))]
    private static class TrackBuildingSource
    {
        private static void Postfix(IBuildingConfig config, Dictionary<IBuildingConfig, BuildingDef> ___configTable)
        {
            if (config != null && ___configTable.TryGetValue(config, out var def) && def != null) Credit(def.Tag, config.GetType().Assembly);
        }
    }

    private static void Credit(Tag id, System.Reflection.Assembly author)
    {
        if (author != typeof(Assets).Assembly && author != typeof(KPrefabID).Assembly && author != typeof(SpawnCatalog).Assembly)
            Sources[id] = author.GetName().Name;
    }

    private static string Source(KPrefabID prefab)
    {
        if (Sources.TryGetValue(prefab.PrefabTag, out string mod))
            return mod;
        var dlc = prefab.GetRequiredDlcIds();
        return dlc == null || dlc.Length == 0 ? Texts.Get("map.game") : string.Join(" + ", dlc.Select(DlcManager.GetDlcTitleNoFormatting));
    }

    internal static List<Entry> Read()
    {
        var entries = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        foreach (var building in Assets.BuildingDefs)
        {
            if (building.BuildingComplete == null || building.Deprecated || !Game.IsCorrectDlcActiveForCurrentSave(building))
                continue;
            var prefab = building.BuildingComplete.GetComponent<KPrefabID>();
            if (prefab != null && !prefab.HasTag(GameTags.HideFromSpawnTool))
                entries[building.PrefabID] = new Entry { Id = building.PrefabID, Name = DisplayName(building.Name, building.PrefabID), Category = building.ShowInBuildMenu && !building.DebugOnly ? "building" : "other",
                    IsInternal = !building.ShowInBuildMenu || building.DebugOnly, Prefab = prefab, Building = building, Source = Source(prefab), IsModded = Sources.ContainsKey(prefab.PrefabTag) };
        }
        foreach (var prefab in Assets.Prefabs)
        {
            if (prefab == null || !prefab.PrefabTag.IsValid || prefab.HasTag(GameTags.HideFromSpawnTool) ||
                prefab.HasTag(GameTags.DeprecatedContent) || !Game.IsCorrectDlcActiveForCurrentSave(prefab) || entries.ContainsKey(prefab.PrefabTag.Name))
                continue;
            // The game registers a second copy of each compostable item for its "marked for compost" state.
            if (prefab.TryGetComponent<Compostable>(out var compost) && compost.isMarkedForCompost) continue;
            var element = ElementLoader.GetElement(prefab.PrefabTag);
            string category = prefab.HasTag(GameTags.BaseMinion) || prefab.HasTag(GameTags.CreatureBrain) ? "life" :
                prefab.GetComponent<Pickupable>() != null ? ItemCatalog.Classify(prefab) :
                prefab.GetComponent<Uprootable>() != null ? "life" : null;
            if (element != null || category == null || prefab.GetComponent<Building>() != null)
                continue;
            string name = prefab.GetProperName();
            string id = prefab.PrefabTag.Name;
            entries[id] = new Entry { Id = id, Name = DisplayName(name, id), Category = category, Prefab = prefab, Source = Source(prefab), IsModded = Sources.ContainsKey(prefab.PrefabTag) };
        }
        foreach (var (element, name, category) in ItemCatalog.Elements())
        {
            bool modded = Sources.ContainsKey(element.tag) || !Enum.IsDefined(typeof(SimHashes), element.id);
            string source = Sources.TryGetValue(element.tag, out var owner) ? owner : Texts.Get(modded ? "category.mod" : "map.game");
            entries[element.tag.Name] = new Entry { Id = element.tag.Name, Name = name, Category = category, Element = element, Source = source, IsModded = modded };
        }
        return entries.Values.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(item => item.Id).ToList();
    }

    private static string DisplayName(string name, string id) => string.IsNullOrWhiteSpace(name) ||
        name.StartsWith("MISSING.", StringComparison.OrdinalIgnoreCase) ? id : STRINGS.UI.StripLinkFormatting(name);

    internal static void SpawnBatch(int cell, Entry item, int quantity, SpawnOptions options, ref int count)
    {
        foreach (int target in PlacementCells(cell, item, quantity))
        {
            if (Spawn(target, item, options)) count++;
            if (count == quantity) return;
        }
    }

    internal static IEnumerable<int> PlacementCells(int cell, Entry item, int quantity) =>
        item.Building == null || quantity == 1 ? Enumerable.Repeat(cell, quantity) : BuildingPlacementCells(cell);

    private static IEnumerable<int> BuildingPlacementCells(int cell)
    {
        var nearby = new HashSet<int>(MapActions.BrushCells(cell, 12));
        foreach (int target in nearby.OrderBy(candidate => Grid.GetCellDistance(cell, candidate))) yield return target;
        foreach (int target in MapActions.BrushCells(cell, int.MaxValue).Where(candidate => !nearby.Contains(candidate))
            .OrderBy(candidate => Grid.GetCellDistance(cell, candidate))) yield return target;
    }

    // Fluids have no pickupable prefab. One native simulation message can add a whole batch.
    internal static bool SpawnFluid(int cell, Entry item, float massKg, float temperatureKelvin)
    {
        if (Grid.Solid[cell] || !item.IsFluid || !(massKg > 0f) || float.IsInfinity(massKg) ||
            !(temperatureKelvin > 0f) || float.IsInfinity(temperatureKelvin)) return false;
        SimMessages.AddRemoveSubstance(cell, item.Element.id, CellEventLogger.Instance.ElementEmitted,
            massKg, temperatureKelvin, byte.MaxValue, 0, do_vertical_solid_displacement: false);
        return true;
    }

    internal static bool Spawn(int cell, Entry item, SpawnOptions options)
    {
        if (item.Building != null)
        {
            if (!item.Building.IsValidPlaceLocation(null, cell, Orientation.Neutral, out _)) return false;
            // A building must not be placed hotter than its material can stand.
            float limit = ElementLoader.GetMinMeltingPointAmongElements(options.Materials) - 10f;
            item.Building.Build(cell, Orientation.Neutral, null, options.Materials, Mathf.Min(298.15f, limit));
            return true;
        }
        if (Grid.Solid[cell]) return false;
        if (item.Element != null)
        {
            float kelvin = options.Kelvin(item.Element.defaultValues.temperature);
            if (item.IsFluid) return SpawnFluid(cell, item, options.MassKg, kelvin);
            item.Element.substance.SpawnResource(Grid.CellToPosCBC(cell, Grid.SceneLayer.Ore), options.MassKg, kelvin, byte.MaxValue, 0);
            return true;
        }
        var prefab = item.Prefab.gameObject;
        if (item.Prefab.HasTag(GameTags.BaseMinion))
        {
            var minion = Util.KInstantiate(prefab, Grid.CellToPosCBC(cell, Grid.SceneLayer.Move));
            Immigration.Instance.ApplyDefaultPersonalPriorities(minion);
            minion.SetActive(true);
            (options.Design?.Create() ?? new MinionStartingStats(item.Prefab.PrefabTag, is_starter_minion: false)).Apply(minion);
            minion.GetMyWorld().SetDupeVisited();
            return true;
        }
        var anim = prefab.GetComponent<KBatchedAnimController>();
        var layer = anim != null ? anim.sceneLayer : Grid.SceneLayer.Creatures;
        var position = Grid.CellToPosCBC(cell, layer);
        if (prefab.GetComponent<Pickupable>() != null && !item.Prefab.HasTag(GameTags.Creature)) position.y += Grid.CellSizeInMeters / 3f;
        var created = GameUtil.KInstantiate(prefab, position, layer);
        if (created.GetComponent<ElementChunk>() != null && created.TryGetComponent<PrimaryElement>(out var primary))
        {
            primary.Mass = DefaultMassKg;
            primary.Temperature = primary.Element.defaultValues.temperature;
        }
        options.BeforeStart(created);
        created.SetActive(true);
        options.ApplyWhenReady(created);
        return true;
    }
}
