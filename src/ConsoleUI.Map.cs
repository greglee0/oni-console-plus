using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static MapActions;

public sealed partial class ConsoleUI
{
    private enum MapTool { Fill, Sample, Temperature, Clean, Destroy, Reveal, Paint, Blueprint }

    // The icons are the ones the game uses for its own sandbox tools.
    private static readonly (MapTool tool, string title, string icon)[] MapTools =
    {
        (MapTool.Fill, "map.Fill", "flood"), (MapTool.Sample, "map.Sample", "sample"), (MapTool.Temperature, "map.Temperature", "temperature"),
        (MapTool.Clean, "map.Clean", "clear_floor"), (MapTool.Destroy, "map.Destroy", "destroy"), (MapTool.Reveal, "map.reveal", "reveal"),
        (MapTool.Paint, "map.Paint", "brush"), (MapTool.Blueprint, "map.Blueprint", "copy")
    };

    private bool fillByCount = true;
    private CleanMode cleanupMode;
    private Layer destroyLayers = Layer.Terrain;
    private Element fillElement;
    private string fillValue = "25", fillMass = "100", targetTemperature = "20", radiusText = "1";
    private string mapQuery = "";
    private int mapPage;
    private float toolReadyAt;

    private void BuildToolButtons(Transform parent)
    {
        for (int start = 0; start < MapTools.Length; start += 2)
        {
            var row = UiKit.Row(parent, 40f, 6f).transform;
            for (int index = start; index < start + 2; index++) AddToolButton(row, index, true);
        }
    }

    private GameObject AddToolButton(Transform parent, int index, bool labelled)
    {
        var (tool, title, icon) = MapTools[index];
        var sprite = Assets.GetSprite(icon);
        var button = UiKit.Button(parent, labelled || sprite == null ? Get(title) : "", () => UseTool(tool));
        button.name = "Tool:" + tool;
        UiKit.Grow(button, labelled ? 40f : 34f);
        HoverCard.Attach(button, Get(title), labelled ? Get("help.tool." + tool) : null, near: !labelled);
        if (sprite == null) return button;
        var image = UiKit.Icon(button.transform, "ToolIcon", new Tuple<Sprite, Color>(sprite, Color.white)).rectTransform;
        image.anchorMin = image.anchorMax = image.pivot = new Vector2(labelled ? 0f : .5f, .5f);
        image.anchoredPosition = new Vector2(labelled ? 10f : 0f, 0f);
        image.sizeDelta = Vector2.one * 26f;
        if (labelled) UiKit.Inset(UiKit.LabelOf(button).gameObject, 40f, 0f, 6f, 0f);
        return button;
    }

    // Starts a tool at once, from the console or straight from another tool.
    private void UseTool(MapTool tool)
    {
        if (panel == null) return;
        StopPlacement(false);
        mapQuery = "";
        mapPage = 0;
        bool started = tool switch
        {
            MapTool.Fill => StartMapPick(MapPick.Fill, Get("map.armed", Get("map.Fill"))),
            MapTool.Sample => StartMapPick(MapPick.Sample, Get("map.sampleClick")),
            MapTool.Temperature => StartMapPick(MapPick.Temperature, Get("map.brushArmed", Get("map.Temperature"))),
            MapTool.Destroy => StartMapPick(MapPick.Destroy, Get("map.brushArmed", Get("map.Destroy"))),
            MapTool.Reveal => StartMapPick(MapPick.Reveal, Get("map.preview")),
            MapTool.Paint => StartMapPick(MapPick.Paint, Get(PaintHint)),
            MapTool.Blueprint => StartBlueprint(),
            _ => StartCleanupSelection()
        };
        if (!started) panel.SetActive(true);
    }

    private MapTool CurrentTool => mapPick switch
    {
        MapPick.Fill => MapTool.Fill, MapPick.Sample => MapTool.Sample, MapPick.Temperature => MapTool.Temperature,
        MapPick.Destroy => MapTool.Destroy, MapPick.Reveal => MapTool.Reveal, MapPick.Paint => MapTool.Paint,
        MapPick.Blueprint => MapTool.Blueprint, _ => MapTool.Clean
    };

    private static void NumberField(Transform parent, string key, string value, System.Action<string> change, bool integer)
    {
        var row = UiKit.Row(parent, 38f, 5f).transform;
        string label = Get(key);
        UiControls.Caption(row, label);
        var field = UiControls.Input(row, label, value, change, integer);
        field.name = "Input:" + key;
        if (integer) field.characterLimit = 0;
    }

    private void BuildFill(Transform parent, System.Action refresh)
    {
        fillElement ??= ElementLoader.FindElementByHash(SimHashes.Water);
        var choices = UiControls.TextFlow(parent, "FillUnits");
        UiControls.TextOption(choices, Get("map.byCount"), () => { fillByCount = true; refresh(); }, fillByCount);
        UiControls.TextOption(choices, Get("map.byMass"), () => { fillByCount = false; refresh(); }, !fillByCount);
        NumberField(parent, fillByCount ? "map.cells" : "map.mass", fillByCount ? fillValue : fillMass,
            value => { if (fillByCount) fillValue = value; else fillMass = value; }, fillByCount);
        NumberField(parent, "map.celsius", targetTemperature, value => targetTemperature = value, false);
        UiControls.Caption(parent, Get("map.selected", ElementName(fillElement)));
        BuildMapSearch(parent, refresh);
    }

    private void BuildMapSearch(Transform parent, System.Action refresh)
    {
        Transform results = null;
        UiControls.Input(parent, Get("catalog.search"), mapQuery, text => { mapQuery = text; mapPage = 0; RebuildMapResults(results, refresh); });
        results = UiKit.Column(parent, "MapResults").transform;
        RebuildMapResults(results, refresh);
    }

    private void RebuildMapResults(Transform results, System.Action refresh)
    {
        if (results == null) return;
        UiControls.Clear(results);
        const int columns = 2, pageSize = columns * 3;
        var entries = new List<(string name, string detail, Func<Tuple<Sprite, Color>> icon, System.Action choose)>();
        bool painting = mapPick == MapPick.Paint;
        if (painting && paintMode == PaintMode.Geyser)
        {
            foreach (var vent in Geysers().Where(p => ItemCatalog.Matches(VentName(p), p.PrefabTag.Name, mapQuery)))
                entries.Add((VentName(vent), vent.PrefabTag.Name, () => Def.GetUISprite(vent.gameObject), () => { geyser = vent; refresh(); }));
        }
        else
        {
            foreach (var element in ElementLoader.elements.Where(element => !element.disabled && element.id != SimHashes.Void &&
                (element.id == SimHashes.Unobtanium || !element.HasTag(GameTags.HideFromSpawnTool)) &&
                (!painting || paintMode != PaintMode.Wall || element.IsSolid) &&
                ItemCatalog.Matches(ElementName(element), element.tag.Name, mapQuery)).OrderBy(ElementName))
                entries.Add((ElementName(element), element.tag.Name, () => Def.GetUISprite(element), () =>
                {
                    if (!painting) fillElement = element;
                    else if (paintMode == PaintMode.Wall) wallMaterial = element;
                    else paintMaterial = element;
                    refresh();
                }));
        }
        int pages = Math.Max(1, (entries.Count + pageSize - 1) / pageSize);
        mapPage = Mathf.Clamp(mapPage, 0, pages - 1);
        for (int index = mapPage * pageSize; index < Math.Min(entries.Count, (mapPage + 1) * pageSize); index += columns)
        {
            var row = UiKit.Row(results, 68f, 5f).transform;
            foreach (var entry in entries.Skip(index).Take(Math.Min(columns, Math.Min(entries.Count, (mapPage + 1) * pageSize) - index)))
            {
                Tuple<Sprite, Color> icon = null;
                try { icon = entry.icon(); } catch (Exception error) { ErrorGuard.Log("ONI Console+ map icon", error); }
                var tile = UiKit.Clickable("Tile", row, entry.choose);
                UiKit.Grow(tile, 68f);
                UiKit.Inset(UiKit.Icon(tile.transform, "Icon", icon).gameObject, 14f, 26f, 14f, 6f);
                UiKit.Shrink(UiKit.Text(tile.transform, entry.name, 12f, UiTheme.Ink, TextAlignmentOptions.Center, 4f, 2f, 4f, 42f), 9f);
                HoverCard.Attach(tile, entry.name, near: true).Footer = entry.detail;
            }
        }
        var page = UiKit.Row(results, 32f, 5f).transform;
        Turn("traits.previous", -1, mapPage > 0);
        UiControls.Caption(page, entries.Count == 0 ? Get("catalog.noItems") : Get("catalog.page", mapPage + 1, pages, entries.Count));
        Turn("traits.next", 1, mapPage + 1 < pages);

        void Turn(string caption, int by, bool possible) => UiKit.Enable(
            UiKit.Button(page, Get(caption), () => { mapPage += by; RebuildMapResults(results, refresh); }).GetComponent<Button>(), possible);
    }

    private void BuildCleanup(Transform parent, System.Action refresh)
    {
        var actions = UiControls.TextFlow(parent, "CleanupActions");
        foreach (CleanMode mode in Enum.GetValues(typeof(CleanMode)))
            UiControls.TextOption(actions, Get("map.clean." + mode), () => { if (cleanupMode != mode) { cleanupMode = mode; refresh(); } }, cleanupMode == mode);
        var target = UiControls.TextFlow(parent, "CleanupTargets");
        AddCleanupTarget(target, CleanupTarget.Single, "map.cleanSingle", refresh);
        AddCleanupTarget(target, CleanupTarget.Cell, "map.cleanCell", refresh);
        AddCleanupTarget(target, CleanupTarget.Rectangle, "map.cleanRectangle", refresh);
    }

    private void AddCleanupTarget(Transform parent, CleanupTarget target, string key, System.Action refresh) =>
        UiControls.TextOption(parent, Get(key), () => { if (cleanTarget != target) { cleanTarget = target; refresh(); } }, cleanTarget == target).name = "Cleanup" + target;

    private void BuildDestroy(Transform parent, System.Action refresh)
    {
        if (!Preferences.Current.AllowNeutroniumDestruction) SettingsPages.Note(parent, Get("map.protected"));
        var filters = UiControls.TextFlow(parent, "DestroyLayers");
        foreach (Layer layer in Enum.GetValues(typeof(Layer)))
            UiControls.TextOption(filters, Get("map.layer." + layer), () => { destroyLayers ^= layer; refresh(); }, destroyLayers.HasFlag(layer)).name = "Destroy:" + layer;
    }

    private void BuildReveal(Transform parent, System.Action refresh)
    {
        UiKit.Button(parent, Get("map.revealWorld"), () => MapStatus(Get("map.affected", FogPreview.RevealWorld())));
        UiKit.Button(parent, Get("map.restoreWorld"), () => MapStatus(Get("map.affected", FogPreview.RestoreWorld())));
        if (ClusterGrid.Instance == null || !DlcManager.FeatureClusterSpaceEnabled()) return;
        UiControls.Caption(parent, Get("map.planets"));
        var flow = UiControls.TextFlow(parent, "PlanetList");
        foreach (var planet in ClusterGrid.Instance.cellContents.Values.SelectMany(items => items).OfType<AsteroidGridEntity>().OrderBy(planet => planet.Name))
            UiControls.TextOption(flow, planet.Name, () => { FogPreview.TogglePlanet(planet.Location); refresh(); }, FogPreview.IsPreviewed(planet.Location));
        UiKit.Button(parent, Get("map.restorePlanets"), () => { FogPreview.RestorePlanets(); refresh(); });
    }

    private static string ElementName(Element element) => STRINGS.UI.StripLinkFormatting(element.name ?? element.tag.Name);

    internal bool HandleMapClick() => placementBar != null &&
        (mapPick != MapPick.None ? HandleMapPickClick() : HandleSpawnerClick());

    private void MapStatus(string message)
    {
        if (mapPick != MapPick.None && placementLabel != null) placementLabel.text = message;
        else SetHint(message);
    }

    private void Sample(int cell)
    {
        fillElement = Grid.Element[cell];
        targetTemperature = (Grid.Temperature[cell] - 273.15f).ToString("0.##", CultureInfo.InvariantCulture);
        fillMass = Grid.Mass[cell].ToString("0.##", CultureInfo.InvariantCulture);
        UseTool(MapTool.Fill);
        // A double click on the sample must not fill the map with it.
        toolReadyAt = Time.unscaledTime + .35f;
        MapStatus(Get("map.sampled", ElementName(fillElement), fillMass, targetTemperature) + " · " + Get("map.armed", Get("map.Fill")));
    }

    private void ApplyFill(int cell)
    {
        int limit = int.MaxValue;
        float mass = 0f;
        bool valid = fillElement != null && TryTemperature(out _) && (fillByCount
            ? int.TryParse(fillValue, NumberStyles.None, CultureInfo.InvariantCulture, out limit) && limit > 0
            : TryPositive(fillMass, out mass));
        if (!valid || !TryTemperature(out float temperature)) { MapStatus(Get("map.badNumber")); return; }
        if (fillByCount) mass = Mathf.Max(.001f, fillElement.defaultValues.mass);
        mapUndo = new MapUndo(temperatureOnly: false);
        ReportStroke(Fill(cell, fillElement, mass, temperature, limit, mapUndo));
    }

    private bool TryTemperature(out float kelvin)
    {
        if (!float.TryParse(targetTemperature.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float celsius) ||
            float.IsNaN(celsius) || float.IsInfinity(celsius)) { kelvin = 0; return false; }
        kelvin = celsius + 273.15f;
        return kelvin >= 1f && kelvin <= 9999f;
    }

    private static bool TryPositive(string value, out float number) =>
        float.TryParse(value.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out number) && number > 0 && !float.IsInfinity(number);
}
