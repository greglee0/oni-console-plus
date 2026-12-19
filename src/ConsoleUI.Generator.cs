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
    private TextMeshProUGUI spawnCountLabel, spawnEmptyLabel;
    private ScrollRect spawnScroll;
    private List<SpawnCatalog.Entry> spawnCatalog;
    private List<SpawnCatalog.Entry> filteredSpawn = new List<SpawnCatalog.Entry>();
    private string spawnCategory = "all", spawnQuery = "";
    private (int first, int columns, int count, float width, float height) spawnLayout;
    private bool spawnEscapeDown;
    private readonly List<SpawnTile> spawnRows = new List<SpawnTile>();
    private readonly Dictionary<string, Tuple<Sprite, Color>> spawnIcons = new Dictionary<string, Tuple<Sprite, Color>>();
    private readonly Dictionary<string, GameObject> spawnFilters = new Dictionary<string, GameObject>();

    private sealed class SpawnTile
    {
        internal RectTransform Rect;
        internal Image Icon;
        internal TextMeshProUGUI Title;
        internal GameObject Star;
        internal HoverCard Card;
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
        HoverCard.Attach(chip, title, near: true);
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
        tile.Card = box.AddComponent<HoverCard>();
        tile.Card.Allowed = () => Preferences.Current.SpawnDescriptionsEnabled;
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
        tile.Card.Describe(item.Name, Get("category." + item.Category) + "  ·  " + item.Source, item.Description(), item.Id);
        UiKit.SetIcon(tile.Icon, icon);
    }

    private void BindSpawnTile(SpawnTile tile, SpawnCatalog.Entry item) => BindSpawnTile(tile, item, SpawnIcon(item));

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
        if (spawnMenuOverlay != null) CloseSpawnMenu();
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
