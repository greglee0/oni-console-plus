using System;
using System.Collections.Generic;
using System.Linq;
using Klei.AI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private MinionIdentity editedDuplicant;
    private MinionIdentity observedSelection;
    private GameObject quickEdit;
    private Transform rosterRoot;
    private Transform currentTraitRoot;
    private Transform availableTraitRoot;
    private TextMeshProUGUI duplicantTitle;
    private TextMeshProUGUI traitEmptyLabel;
    private TextMeshProUGUI availableEmptyLabel;
    private string traitQuery = "";
    private List<MinionIdentity> roster = new List<MinionIdentity>();
    private MinionIdentity pinnedRecipient;
    private float nextRosterRefresh;

    private static MinionIdentity MapSelection()
    {
        var selected = SelectTool.Instance?.selected;
        return selected != null ? selected.GetComponent<MinionIdentity>() : null;
    }

    private void UpdateSelection()
    {
        if (!running || Game.Instance == null)
        {
            if (quickEdit != null)
                Destroy(quickEdit);
            quickEdit = null;
            observedSelection = null;
            if (Game.Instance == null)
            {
                editedDuplicant = null;
                pinnedRecipient = null;
                roster.Clear();
            }
            return;
        }

        MinionIdentity selected = MapSelection();
        if (selected != observedSelection)
        {
            observedSelection = selected;
            if (selected != null)
                EditDuplicant(selected, false);
        }
        if (selected != null && quickEdit == null)
            BuildQuickEdit();
        if (quickEdit != null)
            quickEdit.SetActive(selected != null && panel == null && !FullscreenMenuOpen);

        if (panel != null && Time.unscaledTime >= nextRosterRefresh)
        {
            nextRosterRefresh = Time.unscaledTime + 0.5f;
            RefreshRoster(false);
        }
    }

    private void BuildQuickEdit()
    {
        var canvas = Overlay;
        if (canvas == null) return;
        UiKit.UseCurrentLanguage();
        quickEdit = UiKit.Button(canvas, Get("traits.quickEdit"), () => EditDuplicant(MapSelection(), true));
        quickEdit.name = "EditSelectedDuplicant";
        quickEdit.AddComponent<OwnedWindow>();
        var rect = (RectTransform)quickEdit.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(18f, 100f);
        rect.sizeDelta = new Vector2(188f, 36f);
    }

    private void EditDuplicant(MinionIdentity minion, bool openPanel)
    {
        if (minion == null || minion.GetComponent<Traits>() == null)
            return;
        bool changed = editedDuplicant != minion;
        editedDuplicant = minion;
        if (openPanel && panel == null)
        {
            lastTab = DuplicantsTab;
            Open();
        }
        else if (openPanel) tabs.Select(DuplicantsTab);
        if (changed)
        {
            RefreshTraitLists();
            RebuildDuplicantVitals();
        }
    }

    private static List<MinionIdentity> LiveDuplicants() => Components.LiveMinionIdentities
        .Where(minion => minion != null && minion.isActiveAndEnabled)
        .OrderBy(minion => minion.GetProperName(), StringComparer.CurrentCultureIgnoreCase)
        .ThenBy(minion => minion.GetInstanceID())
        .ToList();

    private void RefreshRoster(bool force)
    {
        var live = LiveDuplicants();
        if (!force && roster.SequenceEqual(live))
            return;
        roster = live;
        if (!roster.Contains(editedDuplicant))
            editedDuplicant = roster.Contains(MapSelection()) ? MapSelection() : roster.FirstOrDefault();
        if (!roster.Contains(pinnedRecipient))
            pinnedRecipient = null;
        RefreshTraitLists();
        RebuildDuplicantVitals();
    }

    private const float DuplicantRosterFraction = .31f;

    private void BuildDuplicantsPage(Transform parent)
    {
        var people = Pane(parent, "Duplicants", 0f, DuplicantRosterFraction, 0f, 5f);
        var editor = Pane(parent, "DuplicantEditor", DuplicantRosterFraction, 1f, 5f, 0f);
        var list = Scrolling(people, "RosterScroll");
        SectionTitle(list, Get("terminal.duplicants"));
        rosterRoot = UiKit.Column(list, "DuplicantRoster").transform;
        parent = Scrolling(editor, "EditorScroll");
        duplicantTitle = SectionTitle(parent, "");
        duplicantTitle.richText = false;
        duplicantVitals = UiKit.Column(parent, "Vitals").transform;
        SectionTitle(parent, Get("terminal.traits"));
        UiControls.Caption(parent, Get("traits.remove"));
        currentTraitRoot = UiControls.Flow(parent, "CurrentTraits");
        traitEmptyLabel = UiControls.Caption(parent, "");
        UiControls.Caption(parent, Get("traits.add"));
        UiControls.Input(parent, Get("traits.search"), traitQuery, text =>
        {
            traitQuery = text;
            RebuildAvailableTraits();
        });
        availableTraitRoot = UiControls.Flow(parent, "AvailableTraits");
        availableEmptyLabel = UiControls.Caption(parent, "");
    }

    private void ForgetDuplicantPage()
    {
        rosterRoot = currentTraitRoot = availableTraitRoot = duplicantVitals = null;
        duplicantTitle = traitEmptyLabel = availableEmptyLabel = null;
        displayedVitals.Clear();
    }

    private void RefreshTraitLists()
    {
        if (duplicantTitle == null)
            return;
        RebuildDuplicantRoster();

        UiControls.Clear(currentTraitRoot);
        Traits traits = editedDuplicant != null ? editedDuplicant.GetComponent<Traits>() : null;
        traitEmptyLabel.gameObject.SetActive(traits != null && traits.TraitList.Count == 0);
        traitEmptyLabel.text = Get("traits.empty");
        if (traits != null)
            foreach (Trait trait in traits.TraitList.OrderBy(NameOf))
                TraitChip(currentTraitRoot, trait, false);
        RebuildAvailableTraits();
    }

    private void RebuildDuplicantRoster()
    {
        if (rosterRoot == null) return;
        UiControls.Clear(rosterRoot);
        duplicantTitle.text = editedDuplicant != null ? editedDuplicant.GetProperName() : Get("traits.noDuplicants");
        foreach (var minion in roster)
        {
            var card = UiKit.Button(rosterRoot, minion.GetProperName(), () => EditDuplicant(minion, false));
            card.name = "Duplicant:" + minion.GetInstanceID();
            UiKit.Grow(card, 74f);
            UiKit.Mark(card, minion == editedDuplicant);
            var label = UiKit.LabelOf(card);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSizeMax = 18f;
            label.richText = false;
            UiKit.Inset(label.gameObject, 82f, 3f, 8f, 3f);
            AddPortrait(card.transform, minion);
        }
    }

    private static void AddPortrait(Transform parent, MinionIdentity minion)
    {
        var sprite = Db.Get().Personalities.TryGet(minion.personalityResourceId)?.GetMiniIcon() ?? BaseMinionConfig.GetSpriteForMinionModel(minion.model);
        var rect = UiKit.Icon(parent, "Portrait", new Tuple<Sprite, Color>(sprite, Color.white)).rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, .5f);
        rect.sizeDelta = new Vector2(61f, 61f);
        rect.anchoredPosition = new Vector2(8f, 0f);
    }

    private void RebuildAvailableTraits()
    {
        if (availableTraitRoot == null || availableEmptyLabel == null)
            return;
        UiControls.Clear(availableTraitRoot);
        Traits traits = editedDuplicant != null ? editedDuplicant.GetComponent<Traits>() : null;
        var available = traits == null ? new List<Trait>() : Db.Get().traits.resources
            .Where(trait => trait.ShouldSave && Game.IsCorrectDlcActiveForCurrentSave(trait) && !traits.HasTrait(trait.Id))
            .Where(trait => ItemCatalog.Matches(NameOf(trait), trait.Id, traitQuery))
            .OrderByDescending(trait => trait.PositiveTrait).ThenBy(NameOf).ToList();
        availableEmptyLabel.gameObject.SetActive(available.Count == 0);
        availableEmptyLabel.text = Get(traits == null ? "hint.pickFirst" :
            string.IsNullOrWhiteSpace(traitQuery) ? "traits.noneLeft" : "traits.noResults");
        foreach (var trait in available)
            TraitChip(availableTraitRoot, trait, true);
    }

    private void TraitChip(Transform parent, Trait trait, bool add)
    {
        string name = NameOf(trait);
        GameObject chip = UiControls.FlowChip(parent, (add ? "+ " : "− ") + name, () => ChangeTrait(trait, add));
        UiKit.LabelOf(chip).color = trait.PositiveTrait ? UiTheme.Positive : UiTheme.Negative;
        string detail = trait.GetTooltip();
        UiControls.Tooltip(chip, string.IsNullOrWhiteSpace(detail) ? name : name + "\n" + detail);
    }

    private static string NameOf(Trait trait)
    {
        string name = trait.GetName();
        return string.IsNullOrWhiteSpace(name) ? trait.Id : STRINGS.UI.StripLinkFormatting(name);
    }

    private void ChangeTrait(Trait trait, bool add)
    {
        Traits traits = editedDuplicant != null ? editedDuplicant.GetComponent<Traits>() : null;
        if (traits == null || add == traits.HasTrait(trait.Id))
            return;
        try
        {
            if (add)
                traits.Add(trait);
            else
                traits.Remove(trait);
            if (DetailsScreen.Instance != null && MapSelection() == editedDuplicant)
                DetailsScreen.Instance.OnRefreshData(null);
            SetHint(Get(add ? "traits.added" : "traits.removed", NameOf(trait), editedDuplicant.GetProperName()));
        }
        catch (Exception error)
        {
            ErrorGuard.Log("change trait " + trait.Id, error);
        }
        RefreshTraitLists();
    }
}
