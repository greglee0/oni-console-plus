using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// The main window: title bar, tabs and the status line.
public sealed partial class ConsoleUI
{
    private const int ConsoleTab = 0, DuplicantsTab = 1, SettingsTab = 2;
    private const float TitleHeight = 54f, TabHeight = 38f, StatusHeight = 32f, Edge = 12f;
    private const float SidebarShare = .30f;
    private static readonly Vector2 FullSize = new(1392f, 846f);

    private GameObject panel;
    private TabStrip tabs;
    private TextMeshProUGUI hintLabel;
    private Vector2 canvasSize;
    // Kept between openings so the console returns to where it was left.
    private Vector2 windowPosition;
    private int lastTab = ConsoleTab;

    private void Open()
    {
        Close();
        var canvas = Overlay;
        if (canvas == null) return;
        try
        {
            UiKit.UseCurrentLanguage();
            RefreshRoster(true);
            panel = UiKit.Node("ConsolePanel", canvas, typeof(Image), typeof(OwnedWindow));
            UiKit.Paint(panel, UiTheme.Surface, UiTheme.Box);
            var window = (RectTransform)panel.transform;
            window.sizeDelta = FullSize;
            window.anchoredPosition = windowPosition;
            BuildTitleBar(window);
            BuildStatusLine(window);
            BuildTabs(window);
            FitWindow();
            tabs.Select(lastTab);
        }
        catch (Exception error)
        {
            ErrorGuard.Log("open console", error);
            Close();
        }
    }

    private void Close()
    {
        StopPlacement(false);
        debugStatus = null;
        debugPeople = null;
        debugRoster = null;
        HotkeyChoice.Cancel();
        ForgetSpawnGrid();
        ForgetDuplicantPage();
        hintLabel = null;
        tabs = null;
        if (panel == null) return;
        windowPosition = ((RectTransform)panel.transform).anchoredPosition;
        UiKit.Discard(panel);
        panel = null;
    }

    private void SetHint(string message)
    {
        if (hintLabel != null) hintLabel.text = message ?? Get("hint.default", Hotkey.Label);
    }

    private void BuildTitleBar(RectTransform window)
    {
        var bar = UiKit.Node("Header", window, typeof(Image), typeof(WindowDrag));
        UiKit.Paint(bar, UiTheme.Header, UiTheme.Box);
        UiKit.FromTop(bar, 0f, TitleHeight, 0f, 0f);
        var drag = bar.GetComponent<WindowDrag>();
        drag.target = window;
        drag.allowOutside = true;
        UiKit.Text(bar.transform, ">_   " + Get("terminal.title"), 24f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 18f, 0f, 160f, 0f);
        UiKit.Text(bar.transform, "v" + ConsoleMod.Version, 13f, UiTheme.InkMuted, TextAlignmentOptions.MidlineRight, 260f, 0f, 52f, 0f);
        var close = UiKit.Button(bar.transform, "×", Close);
        close.name = "Close";
        var corner = (RectTransform)close.transform;
        corner.anchorMin = corner.anchorMax = corner.pivot = new Vector2(1f, .5f);
        corner.sizeDelta = Vector2.one * 32f;
        corner.anchoredPosition = Vector2.left * 8f;
    }

    private void BuildStatusLine(RectTransform window)
    {
        var line = UiKit.Node("Footer", window, typeof(Image));
        UiKit.Paint(line, UiTheme.Header, UiTheme.Box);
        var rect = (RectTransform)line.transform;
        (rect.anchorMin, rect.anchorMax, rect.pivot) = (Vector2.zero, Vector2.right, new Vector2(.5f, 0f));
        rect.sizeDelta = new Vector2(0f, StatusHeight);
        hintLabel = UiKit.Shrink(UiKit.Text(line.transform, "", 13f, UiTheme.Ink, TextAlignmentOptions.Center, 10f, 2f, 10f, 2f), 10f);
        SetHint(null);
    }

    private void BuildTabs(RectTransform window)
    {
        var bar = UiKit.Row(window, TabHeight, 6f);
        bar.name = "Tabs";
        UiKit.FromTop(bar, TitleHeight + 6f, TabHeight, Edge, Edge);
        var pages = UiKit.Node("Pages", window);
        UiKit.Inset(pages, Edge, StatusHeight + 8f, Edge, TitleHeight + TabHeight + 14f);

        tabs = TabStrip.Attach(bar, pages.transform, UiKit.Mark);
        Add("ConsolePage", "terminal.console", BuildConsolePage);
        Add("DuplicantsPage", "terminal.duplicants", page => { BuildDuplicantsPage(page); RefreshRoster(true); });
        Add("SettingsPage", "prefs.settingsShort", BuildSettingsPage);
        Add("DebugPage", "debug.title", BuildDebugPage);
        tabs.Changed = OnTabChanged;

        void Add(string page, string title, System.Action<Transform> fill) => tabs.Add(page, choose =>
        {
            var button = UiKit.Button(bar.transform, Get(title), choose);
            UiKit.LabelOf(button).fontSizeMax = 17f;
            UiKit.Grow(button, TabHeight);
            return button;
        }, fill);
    }

    private void OnTabChanged(int tab)
    {
        lastTab = tab;
        HotkeyChoice.Cancel();
        CloseSpawnMenu();
        if (tab == ConsoleTab) RefreshSpawnRows();
        if (tab == DuplicantsTab) UpdateDuplicantValues();
    }

    private void BuildConsolePage(Transform page)
    {
        var side = Scrolling(Pane(page, "Actions", 0f, SidebarShare, 0f, 5f), "ActionScroll");
        SectionTitle(side, Get("tab.map"));
        BuildToolButtons(side);
        PlanningButtons(side);
        SectionTitle(side, Get("tab.gameplay"));
        BuildSwitches(side);
        BuildSpawnGrid(Pane(page, "Generator", SidebarShare, 1f, 5f, 0f));
    }

    internal static RectTransform Pane(Transform parent, string name, float from, float to, float left, float right)
    {
        var pane = UiKit.Node(name, parent, typeof(Image), typeof(HoverZone));
        UiKit.Paint(pane, UiTheme.Field, UiTheme.Box);
        var rect = UiKit.Inset(pane, left, 0f, right, 0f);
        (rect.anchorMin, rect.anchorMax) = (new Vector2(from, 0f), new Vector2(to, 1f));
        return rect;
    }

    private static Transform Scrolling(Transform parent, string name) => ScrollArea(parent, name, 8f, 8f, 8f, 8f);

    internal static Transform ScrollArea(Transform parent, string name, float left, float bottom, float right, float top) =>
        StackContent(SpawnScroll(parent, name, left, bottom, right, top));

    private static Transform StackContent(ScrollRect area)
    {
        var content = area.content.gameObject;
        UiKit.Arrange(content.AddComponent<VerticalLayoutGroup>(), 5f);
        content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        return area.content;
    }

    internal static TextMeshProUGUI SectionTitle(Transform parent, string text)
    {
        var title = UiControls.Caption(parent, text);
        title.fontSizeMax = 19f;
        title.fontStyle = FontStyles.Bold;
        title.color = UiTheme.Accent;
        UiKit.Grow(title.gameObject, 35f);
        return title;
    }

    private void FitWindow()
    {
        var window = (RectTransform)panel.transform;
        canvasSize = ((RectTransform)window.parent).rect.size;
        window.sizeDelta = Vector2.Min(FullSize, canvasSize - Vector2.one * 24f);
        WindowDrag.KeepTitleReachable(window);
        RefreshSpawnRows();
    }
}
