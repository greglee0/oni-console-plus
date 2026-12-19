using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private const int MaxPieces = 25;
    private RectTransform spawnMenuOverlay;

    private void OpenSpawnMenu(SpawnCatalog.Entry item, PointerEventData pointer)
    {
        if (placementBar != null && spawnSelection != null) StopPlacement(true);
        if (panel == null || !panel.activeInHierarchy || item == null || placementBar != null) return;
        var deliverable = ItemCatalog.ForDelivery(item);
        bool hasBuilding = item.Building != null;
        int quantity = Preferences.Current.BatchSize;
        int actions = 2 + (deliverable != null ? 1 : 0) + (hasBuilding ? 1 : 0);
        var menu = OpenSpawnOverlay("SpawnMenu", new Vector2(260f, 47f + actions * 40f), false);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(spawnMenuOverlay, pointer.position, pointer.pressEventCamera, out var position);
        Rect bounds = spawnMenuOverlay.rect;
        Vector2 size = menu.sizeDelta;
        menu.anchoredPosition = new Vector2(
            Mathf.Clamp(position.x, bounds.xMin + 6f, bounds.xMax - size.x - 6f) + size.x * .5f,
            Mathf.Clamp(position.y, bounds.yMin + size.y + 6f, bounds.yMax - 6f) - size.y * .5f);

        var options = UiKit.Column(menu, "Actions");
        UiKit.Inset(options, 8f, 7f, 8f, 6f);
        var title = UiControls.Caption(options.transform, item.Name);
        title.richText = false;
        title.fontStyle = FontStyles.Bold;
        title.color = UiTheme.Accent;
        WindowDrag.AttachTitle(title, menu);
        SpawnMenuButton(options.transform, "ActionBatch", Get("terminal.spawnBatch", quantity), () =>
        {
            CloseSpawnMenu();
            Preferences.RememberSpawn(item.Id);
            StartPlacement(item, quantity);
        });
        if (deliverable != null)
            SpawnMenuButton(options.transform, "ActionDistribute", Get("terminal.spawnDistribute"), () => OpenSpawnDelivery(deliverable));
        if (hasBuilding)
            SpawnMenuButton(options.transform, "ActionBuild", Get("terminal.spawnBuild"), () =>
            {
                CloseSpawnMenu();
                Preferences.RememberSpawn(item.Id);
                StartBuildingPlacement(item);
            });
        SpawnMenuButton(options.transform, "ActionFavorite", Get(Preferences.IsFavorite(item.Id) ? "spawn.unfavorite" : "spawn.favorite"), () =>
        {
            CloseSpawnMenu();
            SetHint(Preferences.ToggleFavorite(item.Id) ? null : Get("prefs.failed"));
            if (spawnCategory == "favorite") RefilterSpawn();
            else RefreshSpawnRows(true);
        });
    }

    private RectTransform OpenSpawnOverlay(string name, Vector2 size, bool centered)
    {
        CloseSpawnMenu();
        var overlay = UiKit.Node("SpawnMenuOverlay", panel.transform, typeof(Image), typeof(Button), typeof(RightClick));
        spawnMenuOverlay = UiKit.Inset(overlay, 0f, 0f, 0f, 0f);
        overlay.GetComponent<Image>().color = new Color(0f, 0f, 0f, centered ? .52f : 0f);
        overlay.GetComponent<Button>().transition = Selectable.Transition.None;
        overlay.GetComponent<Button>().onClick.AddListener(CloseSpawnMenu);
        overlay.GetComponent<RightClick>().OnRightClick = _ => CloseSpawnMenu();

        var popup = UiKit.Node(name, overlay.transform, typeof(Image), typeof(RightClick));
        var rect = (RectTransform)popup.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = Vector2.Min(size, spawnMenuOverlay.rect.size - new Vector2(12f, 12f));
        UiKit.Paint(popup, UiTheme.Surface, UiTheme.Box);
        var outline = popup.AddComponent<Outline>();
        outline.effectColor = UiTheme.Accent;
        outline.effectDistance = new Vector2(1f, -1f);
        return rect;
    }

    private void CloseSpawnMenu()
    {
        if (spawnMenuOverlay == null) return;
        UiKit.Discard(spawnMenuOverlay.gameObject);
        spawnMenuOverlay = null;
    }

    private static Button SpawnMenuButton(Transform parent, string name, string label, System.Action action)
    {
        var control = UiKit.Button(parent, label, action);
        control.name = name;
        UiKit.Grow(control, 34f);
        return control.GetComponent<Button>();
    }

    private void OpenSpawnDelivery(ItemCatalog.Entry item)
    {
        var dialog = OpenSpawnOverlay("SpawnDelivery", new Vector2(470f, 410f), true);
        var label = UiKit.Text(dialog, item.Name, 20f, UiTheme.Ink, TextAlignmentOptions.MidlineLeft, 12f, 0f, 12f);
        label.richText = false;
        label.fontStyle = FontStyles.Bold;
        label.rectTransform.anchorMin = new Vector2(0f, 1f);
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = new Vector2(12f, -44f);
        label.rectTransform.offsetMax = new Vector2(-12f, -8f);
        WindowDrag.AttachTitle(label, dialog);

        Transform recipients = StackContent(SpawnScroll(dialog, "Recipient", 12f, 106f, 12f, 50f));
        var roster = LiveDuplicants().Where(minion => minion.GetComponent<Storage>() != null).ToList();
        if (roster.Count == 0) UiControls.Caption(recipients, Get("traits.noDuplicants"));

        var footer = UiKit.Column(dialog, "DeliveryControls");
        var footerRect = (RectTransform)footer.transform;
        footerRect.anchorMin = Vector2.zero;
        footerRect.anchorMax = Vector2.right;
        footerRect.offsetMin = new Vector2(12f, 8f);
        footerRect.offsetMax = new Vector2(-12f, 98f);
        var fields = UiKit.Row(footer.transform, 36f, 6f).transform;
        string amountLabel = Get(item.UsesCount ? "catalog.pieces" : "catalog.kg");
        UiControls.Caption(fields, amountLabel);
        var amount = UiControls.Input(fields, amountLabel, item.UsesCount ? "1" : "100", _ => { }, true);
        var buttons = UiKit.Row(footer.transform, 36f, 6f).transform;
        SpawnMenuButton(buttons, "Close", Get("prefs.close"), CloseSpawnMenu);
        var rows = new Dictionary<MinionIdentity, Image>();
        MinionIdentity recipient = roster.Contains(pinnedRecipient) ? pinnedRecipient : null;
        var send = SpawnMenuButton(buttons, "Send", Get("catalog.give"), Deliver);
        foreach (var minion in roster.OrderBy(minion => minion != pinnedRecipient))
        {
            string name = minion == pinnedRecipient ? Get("catalog.pinned", minion.GetProperName()) : minion.GetProperName();
            var row = SpawnMenuButton(recipients, "Recipient:" + minion.GetInstanceID(), name, () =>
            {
                recipient = minion;
                UpdateRecipient();
            });
            var text = UiKit.LabelOf(row.gameObject);
            text.richText = false;
            text.alignment = TextAlignmentOptions.MidlineLeft;
            rows.Add(minion, row.GetComponent<Image>());
        }
        amount.onValueChanged.AddListener(_ => UpdateRecipient());
        UpdateRecipient();

        bool TryGetAmount(out int value) => int.TryParse(amount.text, NumberStyles.None, CultureInfo.InvariantCulture, out value) &&
            value >= 1 && value <= (item.UsesCount ? MaxPieces : 10000);

        void UpdateRecipient()
        {
            foreach (var row in rows)
                row.Value.color = row.Key == recipient ? UiTheme.ButtonActive : UiTheme.ButtonIdle;
            UiKit.Enable(send, recipient != null && TryGetAmount(out _));
        }

        void Deliver()
        {
            if (recipient == null || !recipient.isActiveAndEnabled || !LiveDuplicants().Contains(recipient) || !TryGetAmount(out int value)) return;
            try
            {
                if (ItemCatalog.Deliver(item, recipient, value))
                {
                    CloseSpawnMenu();
                    SetHint(Get("catalog.delivered", item.Name, value, 1, Get(item.UsesCount ? "catalog.unitCount" : "catalog.unitKg")));
                    return;
                }
            }
            catch (Exception error) { ErrorGuard.Log("ONI Console+ delivery " + item.Id, error); }
            SetHint(Get("catalog.failed"));
        }
    }
}
