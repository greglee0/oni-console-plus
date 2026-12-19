using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private const float TileHeight = 92f;
    private static readonly Color Tile = new Color32(226, 214, 182, 255);
    private static readonly Color TileInk = new Color32(32, 43, 43, 255);
    private static readonly Dictionary<string, string> CategoryIcons = new Dictionary<string, string>
    {
        ["metal"] = "IronOre", ["solid"] = "Sandstone", ["liquid"] = "Water", ["gas"] = "Oxygen", ["food"] = "MushBar",
        ["seed"] = "BasicSingleHarvestPlantSeed", ["egg"] = "HatchEgg", ["equipment"] = "AtmoSuit", ["industrial"] = "BasicBooster",
        ["building"] = "Ladder", ["life"] = "Hatch"
    };
    private const int SpawnsPerFrame = 24;
    private Coroutine batchPlacement;
    private RectTransform placementBar;
    private TextMeshProUGUI placementLabel, spawnCountLabel, spawnEmptyLabel;
    private ScrollRect spawnScroll;
    private List<SpawnCatalog.Entry> spawnCatalog;
    private List<SpawnCatalog.Entry> filteredSpawn = new List<SpawnCatalog.Entry>();
    private SpawnCatalog.Entry spawnSelection;
    private string spawnCategory = "all", spawnQuery = "";
    private (int first, int columns, int count, float width, float height) spawnLayout;
    private bool spawnEscapeDown;
    private int spawnQuantity;
    private TMP_InputField spawnQuantityInput, spawnMassInput, spawnTemperatureInput;
    private readonly List<SpawnTile> spawnRows = new List<SpawnTile>();
    private readonly Dictionary<string, Tuple<Sprite, Color>> spawnIcons = new Dictionary<string, Tuple<Sprite, Color>>();
    private readonly Dictionary<string, GameObject> spawnFilters = new Dictionary<string, GameObject>();

    private sealed class SpawnTile
    {
        internal RectTransform Rect;
        internal Image Icon;
        internal TextMeshProUGUI Title;
        internal GameObject Star;
        internal SpawnTooltip Tooltip;
        internal SpawnCatalog.Entry Item;
    }

    private void BuildSpawnGrid(Transform parent)
    {
        spawnCatalog ??= SpawnCatalog.Read();
        var search = UiControls.Input(parent, Get("spawn.search"), spawnQuery, value => { spawnQuery = value; RefilterSpawn(); });
        UiKit.FromTop(search.gameObject, 8f, 38f, 8f, 8f);

        var categoryBox = UiKit.Node("SpawnCategories", parent);
        UiKit.FromTop(categoryBox, 52f, 76f, 8f, 8f);
        const int perRow = 8;
        for (int start = 0; start < SpawnCatalog.Categories.Length; start += perRow)
        {
            var row = UiKit.Row(categoryBox.transform, 36f, 4f);
            UiKit.FromTop(row, start / perRow * 40f, 36f, 0f, 0f);
            foreach (string category in SpawnCatalog.Categories.Skip(start).Take(perRow)) AddCategory(row.transform, category);
        }

        var count = UiKit.Node("CatalogStatus", parent);
        UiKit.FromTop(count, 133f, 23f, 8f, 8f);
        spawnCountLabel = UiKit.Text(count.transform, "", 13f, UiTheme.Ink, TextAlignmentOptions.MidlineRight, 1f, 0f, 2f);
        var spawnControls = UiKit.Text(count.transform, Get("terminal.spawnMenu"), 13f, UiTheme.Accent, TextAlignmentOptions.MidlineLeft, 1f, 0f, 116f);
        UiKit.Shrink(spawnControls, 9f);
        spawnScroll = SpawnScroll(parent, "SpawnGrid", 8f, 8f, 8f, 158f);
        spawnScroll.onValueChanged.AddListener(_ => RefreshSpawnRows());
        spawnEmptyLabel = UiKit.Text(spawnScroll.viewport, Get("catalog.noItems"), 16f, UiTheme.Ink, TextAlignmentOptions.Center, 4f, 0f, 4f);
        RefilterSpawn();
    }

    private void AddCategory(Transform row, string category)
    {
        string title = Get("category." + category);
        var chip = UiKit.Button(row, title, () => { spawnCategory = category; RefilterSpawn(); });
        chip.name = "Category:" + category;
        UiKit.Grow(chip, 36f);
        spawnFilters[category] = chip;
        UiControls.Tooltip(chip, title);
        if (!CategoryIcons.TryGetValue(category, out string example)) return;
        var item = spawnCatalog.FirstOrDefault(entry => entry.Id == example) ?? spawnCatalog.FirstOrDefault(entry => entry.Category == category);
        if (item == null || SpawnIcon(item)?.first == null) return;
        var icon = UiKit.Icon(chip.transform, "CategoryIcon", SpawnIcon(item)).rectTransform;
        icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0f, .5f);
        icon.anchoredPosition = new Vector2(4f, 0f);
        icon.sizeDelta = new Vector2(22f, 22f);
        UiKit.Inset(UiKit.LabelOf(chip).gameObject, 28f, 0f, 3f, 0f);
    }

    private IEnumerable<SpawnCatalog.Entry> SpawnsInCategory(bool searching)
    {
        switch (spawnCategory)
        {
            case "all": return spawnCatalog.Where(item => searching || !item.IsInternal);
            case "mod": return spawnCatalog.Where(item => item.IsModded);
            case "favorite": return Listed(Preferences.Current.FavoriteSpawns);
            case "recent": return Listed(Preferences.Current.RecentSpawns);
            default: return spawnCatalog.Where(item => item.Category == spawnCategory);
        }

        // Saved lists keep their own order, and may name items from a mod or DLC that is now off.
        IEnumerable<SpawnCatalog.Entry> Listed(List<string> ids)
        {
            var known = spawnCatalog.ToDictionary(item => item.Id, StringComparer.OrdinalIgnoreCase);
            return ids.Where(known.ContainsKey).Select(id => known[id]);
        }
    }

    private void RefilterSpawn()
    {
        if (spawnScroll == null) return;
        string query = spawnQuery.Trim();
        filteredSpawn = SpawnsInCategory(query.Length != 0).Where(item => ItemCatalog.Matches(item.Name, item.Id, query) ||
            item.Source.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0).ToList();
        foreach (var filter in spawnFilters) UiKit.Mark(filter.Value, filter.Key == spawnCategory);
        spawnCountLabel.text = Get("spawn.total", filteredSpawn.Count);
        spawnEmptyLabel.text = Get(query.Length == 0 && spawnCategory == "favorite" ? "spawn.noFavorites" :
            query.Length == 0 && spawnCategory == "recent" ? "spawn.noRecent" : "catalog.noItems");
        spawnEmptyLabel.gameObject.SetActive(filteredSpawn.Count == 0);
        spawnScroll.StopMovement();
        spawnScroll.content.anchoredPosition = Vector2.zero;
        RefreshSpawnRows(true);
    }

    // Only the tiles in view exist. Scrolling within a row moves them with the content, so there
    // is nothing to do until another row comes into view.
    private void RefreshSpawnRows(bool listChanged = false)
    {
        if (spawnScroll == null || !spawnScroll.gameObject.activeInHierarchy) return;
        var content = spawnScroll.content;
        var view = spawnScroll.viewport.rect;
        int columns = Mathf.Max(1, Mathf.FloorToInt(view.width / 89f));
        int rows = (filteredSpawn.Count + columns - 1) / columns;
        int count = Mathf.Min(filteredSpawn.Count, (Mathf.CeilToInt(view.height / TileHeight) + 2) * columns);
        int first = Mathf.Clamp(Mathf.FloorToInt(content.anchoredPosition.y / TileHeight), 0, Mathf.Max(0, rows - 1)) * columns;
        var layout = (first, columns, count, view.width, view.height);
        if (!listChanged && layout == spawnLayout) return;
        spawnLayout = layout;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(0f, rows * TileHeight - 4f));
        while (spawnRows.Count < count) spawnRows.Add(MakeSpawnTile(content));
        for (int index = 0; index < spawnRows.Count; index++)
        {
            var tile = spawnRows[index];
            int position = first + index;
            bool visible = index < count && position < filteredSpawn.Count;
            tile.Rect.gameObject.SetActive(visible);
            if (!visible) continue;
            var item = filteredSpawn[position];
            if (!ReferenceEquals(tile.Item, item)) BindSpawnTile(tile, item);
            tile.Star.SetActive(Preferences.IsFavorite(item.Id));
            int column = position % columns;
            tile.Rect.anchorMin = new Vector2((float)column / columns, 1f);
            tile.Rect.anchorMax = new Vector2((float)(column + 1) / columns, 1f);
            tile.Rect.sizeDelta = new Vector2(-5f, TileHeight - 5f);
            tile.Rect.anchoredPosition = new Vector2(0f, -(position / columns) * TileHeight);
        }
    }

    private SpawnTile MakeSpawnTile(Transform parent)
    {
        var box = UiKit.Node("SpawnTile", parent, typeof(Image), typeof(Button), typeof(RightClick));
        UiKit.Paint(box, Tile, UiTheme.Box);
        var tile = new SpawnTile { Rect = (RectTransform)box.transform };
        tile.Rect.pivot = Vector2.up;
        var button = box.GetComponent<Button>();
        button.targetGraphic = box.GetComponent<Image>();
        button.onClick.AddListener(() => ChooseSpawnTile(tile.Item));
        box.GetComponent<RightClick>().OnRightClick = pointer => OpenSpawnMenu(tile.Item, pointer);
        tile.Icon = UiKit.Icon(box.transform, "Icon", null);
        var rect = tile.Icon.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -5f);
        rect.sizeDelta = new Vector2(52f, 52f);
        // A drawn bar, since not every game font has a star.
        tile.Star = UiKit.Node("Favorite", box.transform, typeof(Image));
        UiKit.Paint(tile.Star, UiTheme.ButtonActive).raycastTarget = false;
        UiKit.FromTop(tile.Star, 1f, 4f, 3f, 3f);
        tile.Title = UiKit.Text(box.transform, "", 13f, TileInk, TextAlignmentOptions.Center, 3f, 1f, 3f, 59f);
        tile.Title.richText = false;
        UiKit.Shrink(tile.Title, 10f);
        tile.Tooltip = box.AddComponent<SpawnTooltip>();
        tile.Tooltip.SizingSetting = ToolTip.ToolTipSizeSetting.MaxWidthWrapContent;
        tile.Tooltip.WrapWidth = 360f;
        return tile;
    }

    private Tuple<Sprite, Color> SpawnIcon(SpawnCatalog.Entry item)
    {
        if (!spawnIcons.TryGetValue(item.Id, out var icon))
        {
            try { icon = item.Icon(); }
            catch (Exception error) { ErrorGuard.Log("ONI Console+ item icon", error); }
            spawnIcons[item.Id] = icon;
        }
        return icon;
    }

    private static void BindSpawnTile(SpawnTile tile, SpawnCatalog.Entry item, Tuple<Sprite, Color> icon)
    {
        tile.Item = item;
        tile.Title.text = item.Name;
        string description = item.Description();
        string category = Get("category." + item.Category);
        tile.Tooltip.SetDescription(item.Name + (description.Length == 0 ? "" : "\n\n" + description) +
            "\n\n" + category + "  ·  " + item.Source + "\n" + item.Id);
        UiKit.SetIcon(tile.Icon, icon);
    }

    private void BindSpawnTile(SpawnTile tile, SpawnCatalog.Entry item) => BindSpawnTile(tile, item, SpawnIcon(item));

    private void ChooseSpawnTile(SpawnCatalog.Entry item)
    {
        if (item == null) return;
        if (placementBar != null && spawnSelection != null) StopPlacement(true);
        Preferences.RememberSpawn(item.Id);
        if (item.Building != null && Preferences.Current.DefaultBuildingBrush &&
            item.Building.BuildingPreview != null) StartBuildingPlacement(item);
        else StartPlacement(item, 1);
    }

    private void StartPlacement(SpawnCatalog.Entry item, int quantity)
    {
        if (panel == null || item == null || placementBar != null) return;
        TakeDefaultTool();
        spawnSelection = item;
        spawnQuantity = quantity;
        OpenPlacementBar(Get("terminal.placing", item.Name, quantity));
        BuildPlacementParameters(item, quantity);
    }

    private void BuildPlacementParameters(SpawnCatalog.Entry item, int quantity)
    {
        // Keep the same bottom margin as the smaller map-action prompt.
        placementBar.sizeDelta = new Vector2(placementBar.sizeDelta.x, 98f);
        placementBar.anchoredPosition += new Vector2(0f, 16f);
        UiKit.Inset(placementLabel.gameObject, 12f, 55f, 99f, 3f);
        var group = UiKit.Node("PlacementParameters", placementBar);
        UiKit.Inset(group, 12f, 8f, 99f, 46f);
        spawnQuantityInput = Add("SpawnQuantity", "spawn.placeQuantity", quantity.ToString(CultureInfo.InvariantCulture), 0);
        spawnQuantityInput.characterLimit = 0;
        if (item.IsFluid)
        {
            // Round-trip the native float before converting units so common values show as, e.g., 20, not 19.99999.
            string nativeKelvin = item.Element.defaultValues.temperature.ToString("R", CultureInfo.InvariantCulture);
            double celsius = double.Parse(nativeKelvin, CultureInfo.InvariantCulture) - 273.15d;
            spawnMassInput = Add("SpawnMassPerUnit", "spawn.placeMassPerUnit", SpawnCatalog.DefaultFluidMassKg.ToString(CultureInfo.InvariantCulture), 1);
            spawnTemperatureInput = Add("SpawnTemperatureCelsius", "spawn.placeTemperature", celsius.ToString("0.########", CultureInfo.InvariantCulture), 2);
        }

        TMP_InputField Add(string name, string labelKey, string value, int column)
        {
            string caption = Get(labelKey);
            var field = UiControls.Input(group.transform, caption, value, _ => UpdatePlacementParameterHint());
            field.name = name;
            UiControls.Tooltip(field.gameObject, caption);
            var label = UiKit.Text(group.transform, caption, 13f, UiTheme.Accent, TextAlignmentOptions.MidlineLeft);
            label.name = name + "Label";
            UiKit.Shrink(label, 10f);
            Position((RectTransform)field.transform, 0f, -17f);
            Position(label.rectTransform, 27f, 0f);
            return field;

            void Position(RectTransform rect, float bottom, float top)
            {
                rect.anchorMin = new Vector2(column / 3f, 0f);
                rect.anchorMax = new Vector2((column + 1) / 3f, 1f);
                rect.offsetMin = new Vector2(0f, bottom);
                rect.offsetMax = new Vector2(-8f, top);
            }
        }
    }

    private void UpdatePlacementParameterHint()
    {
        if (spawnSelection == null || placementLabel == null || batchPlacement != null) return;
        placementLabel.text = TryReadPlacementParameters(spawnSelection, out int count, out _, out _, out string error)
            ? Get("terminal.placing", spawnSelection.Name, count) : Get(error);
    }

    private bool TryReadPlacementParameters(SpawnCatalog.Entry item, out int count, out float massKg, out float kelvin, out string error)
    {
        massKg = kelvin = 0f;
        error = "spawn.placeInvalidQuantity";
        if (!int.TryParse(spawnQuantityInput?.text?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out count) || count <= 0)
            return false;
        if (item.IsFluid)
        {
            error = "spawn.placeInvalidMass";
            if (!TryDecimal(spawnMassInput?.text, out double perUnit)) return false;
            double total = perUnit * count;
            if (!(total > 0d) || total > float.MaxValue || (massKg = (float)total) <= 0f) return false;

            error = "spawn.placeInvalidTemperature";
            if (!TryDecimal(spawnTemperatureInput?.text, out double celsius)) return false;
            kelvin = (float)(celsius + 273.15d);
            if (!(kelvin >= 1f && kelvin <= 9999f)) return false;
        }
        error = null;
        return true;

        static bool TryDecimal(string text, out double value) =>
            double.TryParse(text?.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
    }

    private void OpenPlacementBar(string instruction)
    {
        var bar = UiKit.Node("PlacementBar", panel.transform.parent, typeof(Image), typeof(OwnedWindow));
        placementBar = (RectTransform)bar.transform;
        placementBar.anchorMin = placementBar.anchorMax = placementBar.pivot = new Vector2(.5f, .5f);
        var bounds = ((RectTransform)placementBar.parent).rect;
        placementBar.sizeDelta = new Vector2(Mathf.Min(630f, bounds.width - 12f), 66f);
        placementBar.anchoredPosition = new Vector2(0f, -bounds.height * .5f + 49f);
        UiKit.Paint(bar, UiTheme.Surface, UiTheme.Box);
        placementLabel = UiKit.Text(bar.transform, instruction, 16f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 12f, 2f, 99f, 2f);
        UiKit.Shrink(placementLabel, 12f);
        WindowDrag.AttachTitle(placementLabel, placementBar);
        var back = UiKit.Button(bar.transform, Get("spawn.back"), () => StopPlacement(true));
        var rect = (RectTransform)back.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, .5f);
        rect.anchoredPosition = new Vector2(-8f, 0f);
        rect.sizeDelta = new Vector2(84f, 42f);
        panel.SetActive(false);
    }

    private void StopPlacement(bool showPanel)
    {
        if (placementBar == null) return;
        if (batchPlacement != null)
        {
            StopCoroutine(batchPlacement);
            batchPlacement = null;
        }
        DropBrush();
        UiKit.Discard(placementBar.gameObject);
        placementBar = null;
        placementLabel = null;
        spawnSelection = null;
        spawnQuantityInput = spawnMassInput = spawnTemperatureInput = null;
        ResetMapPick();
        if (showPanel && panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();
            FitWindow();
        }
    }

    private bool HandleSpawnerClick()
    {
        if (brushTool != null || placementBar == null || spawnSelection == null || Game.Instance == null || Camera.main == null ||
            CameraController.Instance == null || CameraController.Instance.DisableUserCameraControl ||
            FullscreenMenuOpen || UnityEngine.EventSystems.EventSystem.current?.IsPointerOverGameObject() == true)
            return false;
        int cell = Grid.PosToCell(PlayerController.GetCursorPos(KInputManager.GetMousePos()));
        PlaceSelection(cell);
        return true;
    }

    private void PlaceSelection(int cell)
    {
        if (spawnSelection == null || placementLabel == null || batchPlacement != null) return;
        if (!MapActions.Valid(cell)) { placementLabel.text = Get("map.invalidCell"); return; }
        if (spawnSelection.Building == null && Grid.Solid[cell]) { placementLabel.text = Get("spawn.blocked"); return; }
        var item = spawnSelection;
        if (!TryReadPlacementParameters(item, out int requested, out float massKg, out float kelvin, out string errorKey))
        { placementLabel.text = Get(errorKey); return; }
        spawnQuantity = requested;
        if (item.IsFluid)
        {
            try { ReportPlacement(item, SpawnCatalog.SpawnFluidWithParameters(cell, item, massKg, kelvin) ? requested : 0, requested); }
            catch (Exception error) { PlacementError(error); }
            return;
        }
        if (requested <= SpawnsPerFrame)
        {
            int count = 0;
            try { SpawnCatalog.SpawnBatch(cell, item, requested, ref count); }
            catch (Exception error) { PlacementError(error); if (count == 0) return; }
            ReportPlacement(item, count, requested);
        }
        else batchPlacement = StartCoroutine(PlaceOverFrames(cell, item, requested));
    }

    private IEnumerator PlaceOverFrames(int cell, SpawnCatalog.Entry item, int requested)
    {
        // Yield before entering the loop so the coroutine handle is established even on a quick failure.
        placementLabel.text = Get("terminal.spawningProgress", 0, requested);
        int world = Grid.WorldIdx[cell];
        yield return null;
        int count = 0, frameAttempts = 0;
        bool failed = false;
        foreach (int target in SpawnCatalog.PlacementCells(cell, item, requested))
        {
            if (ClusterManager.Instance.activeWorldId != world) break;
            try { if (SpawnCatalog.Spawn(target, item)) count++; }
            catch (Exception error) { PlacementError(error); failed = true; break; }
            if (count == requested) break;
            if (++frameAttempts < SpawnsPerFrame) continue;
            frameAttempts = 0;
            placementLabel.text = Get("terminal.spawningProgress", count, requested);
            yield return null;
        }
        batchPlacement = null;
        // With nothing placed, the error is the result; do not cover it with "blocked".
        if (!failed || count > 0) ReportPlacement(item, count, requested);
    }

    private void PlacementError(Exception error)
    {
        ErrorGuard.Log("ONI Console+ placement", error);
        placementLabel.text = Get("map.failed");
    }

    private void ReportPlacement(SpawnCatalog.Entry item, int count, int requested)
    {
        if (count == 0) { placementLabel.text = Get("spawn.blocked"); return; }
        var result = Get("terminal.placed", item.Name, count, requested);
        SetHint(result);
        placementLabel.text = result + " · " + Get("terminal.spawnAgain");
    }

    internal bool HandleSpawnerEscape(bool down)
    {
        if (!down)
        {
            bool consumed = spawnEscapeDown;
            spawnEscapeDown = false;
            return consumed;
        }
        if (spawnEscapeDown) return true;
        if (placementBar == null && spawnMenuOverlay == null &&
            (panel == null || !panel.activeInHierarchy)) return false;
        spawnEscapeDown = true;
        // Unity's input field also receives Escape; don't close its parent underneath it.
        if (InputGate.Editing()) return true;
        if (choosingHotkey) ChooseHotkey(false);
        else if (spawnMenuOverlay != null) CloseSpawnMenu();
        else if (placementBar != null) StopPlacement(true);
        else Close();
        return true;
    }

    private static ScrollRect SpawnScroll(Transform parent, string name, float left, float bottom, float right, float top)
    {
        var root = UiKit.Node(name, parent, typeof(ScrollRect));
        UiKit.Inset(root, left, bottom, right, top);
        var view = UiKit.Node("Viewport", root.transform, typeof(Image), typeof(RectMask2D));
        view.GetComponent<Image>().color = Color.clear;
        var content = UiKit.Node("Content", view.transform);
        var scrollArea = root.GetComponent<ScrollRect>();
        scrollArea.viewport = UiKit.Inset(view, 0f, 0f, 12f, 0f);
        scrollArea.content = (RectTransform)content.transform;
        scrollArea.content.anchorMin = Vector2.up;
        scrollArea.content.anchorMax = Vector2.one;
        scrollArea.content.pivot = new Vector2(.5f, 1f);
        scrollArea.content.sizeDelta = Vector2.zero;
        scrollArea.content.anchoredPosition = Vector2.zero;
        scrollArea.horizontal = false;
        scrollArea.vertical = true;
        scrollArea.inertia = false;
        scrollArea.scrollSensitivity = 55f;
        scrollArea.movementType = ScrollRect.MovementType.Clamped;

        var track = UiKit.Node("Track", root.transform, typeof(Image), typeof(Scrollbar));
        var trackRect = (RectTransform)track.transform;
        trackRect.anchorMin = Vector2.right;
        trackRect.anchorMax = Vector2.one;
        trackRect.offsetMin = new Vector2(-7f, 0f);
        trackRect.offsetMax = Vector2.zero;
        track.GetComponent<Image>().color = UiTheme.ScrollTrack;
        var slideArea = UiKit.Node("Slide Area", track.transform);
        UiKit.Inset(slideArea, 0f, 1f, 0f, 1f);
        var thumb = UiKit.Node("Thumb", slideArea.transform, typeof(Image));
        var image = thumb.GetComponent<Image>();
        image.color = UiTheme.ButtonActive;
        var scrollbar = track.GetComponent<Scrollbar>();
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.handleRect = UiKit.Inset(thumb, 0f, 0f, 0f, 0f);
        scrollbar.targetGraphic = image;
        scrollArea.verticalScrollbar = scrollbar;
        scrollArea.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scrollArea;
    }

    private void ForgetSpawnGrid()
    {
        CloseSpawnMenu();
        spawnLayout = default;
        spawnScroll = null;
        spawnRows.Clear();
        spawnFilters.Clear();
    }
}

internal sealed class RightClick : MonoBehaviour, IPointerClickHandler
{
    internal System.Action<PointerEventData> OnRightClick;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Right) OnRightClick?.Invoke(eventData);
    }
}
