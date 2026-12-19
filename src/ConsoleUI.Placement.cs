using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Placing things from the generator: the window at the right with their options, and the clicks on the map.
public sealed partial class ConsoleUI
{
    private const int SpawnsPerFrame = 24, ShelfSize = 6;
    // A critter at 100% of its lifespan would die at once.
    private static readonly string[] PercentPresets = { "0", "50", "100" }, AgePresets = { "0", "50", "90" };

    private Coroutine batchPlacement;
    private RectTransform placementBar;
    private TextMeshProUGUI placementLabel;
    private SpawnCatalog.Entry spawnSelection;
    private SpawnOptions spawnOptions;
    // Options stay as they were left until another colony is loaded.
    private readonly Dictionary<string, SpawnOptions> keptOptions = new Dictionary<string, SpawnOptions>();
    // Recently used entries, as they were when placing began, so the buttons do not move while switching.
    private readonly List<string> shelf = new List<string>();

    private void ChooseSpawnTile(SpawnCatalog.Entry item)
    {
        if (item == null) return;
        if (placementBar != null && spawnSelection != null) StopPlacement(true);
        Preferences.RememberSpawn(item.Id);
        if (item.Building?.BuildingPreview != null && Preferences.Current.DefaultBuildingBrush) StartBuildingPlacement(item);
        else StartPlacement(item, 1);
    }

    private void StartPlacement(SpawnCatalog.Entry item, int quantity)
    {
        if (panel == null || item == null || placementBar != null) return;
        TakeDefaultTool();
        Select(item);
        spawnOptions.Quantity = quantity.ToString();
        OpenToolWindow("PlacementBar", item.Name, "", FillShelf, settings => BuildSpawnOptions(settings, false));
        UpdatePlacementHint();
    }

    private void StartBuildingPlacement(SpawnCatalog.Entry item)
    {
        if (panel == null || placementBar != null || item?.Building == null) return;
        Select(item);
        if (!TakeBrush(item.Building, spawnOptions.Materials))
        {
            spawnSelection = null;
            SetHint(Get("hint.noPreview", item.Name));
            return;
        }
        OpenToolWindow("PlacementBar", item.Name, Get("terminal.buildingBrush", item.Name, GameUtil.GetActionString(Action.RotateBuilding)),
            FillShelf, settings => BuildSpawnOptions(settings, true));
    }

    private void Select(SpawnCatalog.Entry item)
    {
        spawnSelection = item;
        if (!keptOptions.TryGetValue(item.Id, out spawnOptions)) keptOptions[item.Id] = spawnOptions = SpawnOptions.For(item);
        if (shelf.Contains(item.Id)) return;
        shelf.Clear();
        shelf.AddRange(Preferences.Current.RecentSpawns.Where(id => spawnCatalog.Any(entry => entry.Id == id)).Take(ShelfSize));
        if (!shelf.Contains(item.Id)) shelf.Insert(0, item.Id);
        if (shelf.Count > ShelfSize) shelf.RemoveAt(ShelfSize);
    }

    private void FillShelf(Transform row)
    {
        for (int i = 0; i < ShelfSize; i++)
        {
            var entry = i < shelf.Count ? spawnCatalog.FirstOrDefault(item => item.Id == shelf[i]) : null;
            if (entry == null)
            {
                UiKit.Grow(UiKit.Node("ShelfSpace", row), 34f);
                continue;
            }
            var button = UiKit.Button(row, "", () => SwitchTo(entry));
            button.name = "Shelf:" + entry.Id;
            UiKit.Grow(button, 34f);
            UiKit.Mark(button, entry == spawnSelection);
            Square(UiKit.Icon(button.transform, "ShelfIcon", SpawnIcon(entry)), 28f);
            HoverCard.Attach(button, entry.Name, near: true);
        }
    }

    private static void Square(Image icon, float size)
    {
        var rect = icon.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = Vector2.one * size;
    }

    private void SwitchTo(SpawnCatalog.Entry item)
    {
        if (item == spawnSelection || panel == null) return;
        StopPlacement(false);
        ChooseSpawnTile(item);
        if (placementBar == null) panel.SetActive(true);
    }

    private void BuildSpawnOptions(Transform list, bool brush)
    {
        var options = spawnOptions;
        if (!brush) AddField("SpawnQuantity", "spawn.placeQuantity", options.Quantity, text => options.Quantity = text);
        foreach (var number in options.Numbers)
        {
            var field = AddField(number.Key, number.Key, number.Text, text => number.Text = text);
            if (number.Percent) AddPresets(number, field);
        }
        for (int i = 0; i < options.Parts.Count; i++) AddMaterials(i);
        if (options.Mutations.Count != 0)
            AddChoices("spawn.mutation", options.Mutations.Select(mutation => (mutation.Id, STRINGS.UI.StripLinkFormatting(mutation.Name), mutation.desc))
                .Prepend((null, Get("spawn.noMutation"), null)), () => options.Mutation, id => options.Mutation = id);
        if (options.CanBeTame)
            AddChoices("spawn.temper", new[] { ("wild", Get("spawn.wild"), (string)null), ("tame", Get("spawn.tame"), null) },
                () => options.Tame ? "tame" : "wild", id => options.Tame = id == "tame");
        if (options.IsDuplicant) AddDuplicant();

        TMP_InputField AddField(string name, string key, string value, System.Action<string> change)
        {
            var row = UiKit.Row(list, 36f, 5f).transform;
            UiControls.Caption(row, Get(key));
            var field = UiControls.Input(row, Get(key), value, text => { change(text); UpdatePlacementHint(); });
            field.name = name;
            field.characterLimit = 0;
            UiKit.Fixed(field.gameObject, 112f, 34f);
            return field;
        }

        void AddPresets(SpawnOptions.Number number, TMP_InputField field)
        {
            var row = UiKit.Row(list, 28f, 5f).transform;
            foreach (string text in number.Key == SpawnOptions.Age ? AgePresets : PercentPresets)
            {
                // A plant's growth reads better as a stage than as a number.
                string caption = number.Key == SpawnOptions.Maturity ? Get("spawn.stage" + text) : text + "%";
                var button = UiKit.Button(row, caption, () => field.text = text);
                button.name = number.Key + ":" + text;
                UiKit.Grow(button, 28f);
            }
        }

        void AddMaterials(int index)
        {
            var part = options.Parts[index];
            var caption = UiControls.Caption(list, "");
            ShowChoice();
            var flow = UiControls.Flow(list, "Materials:" + index).GetComponent<FlowLayout>();
            (flow.RowHeight, flow.Gap) = (36f, 4f);
            var buttons = new Dictionary<Tag, GameObject>();
            foreach (var material in part.Choices)
            {
                var button = UiKit.Button(flow.transform, "", () =>
                {
                    options.Materials[index] = material;
                    foreach (var pair in buttons) UiKit.Mark(pair.Value, pair.Key == material);
                    ShowChoice();
                    if (!brush) return;
                    // The build tool takes its materials when it is picked up.
                    DropBrush();
                    if (!TakeBrush(spawnSelection.Building, options.Materials)) StopPlacement(true);
                });
                button.name = "Material:" + material.Name;
                buttons[material] = button;
                UiKit.Fixed(button, 40f, 36f);
                UiKit.Mark(button, options.Materials[index] == material);
                Square(UiKit.Icon(button.transform, "MaterialIcon", MaterialIcon(material)), 28f);
                HoverCard.Attach(button, STRINGS.UI.StripLinkFormatting(material.ProperName()), near: true);
            }

            void ShowChoice() => caption.text = STRINGS.UI.StripLinkFormatting(
                TUNING.MATERIALS.GetMaterialString(part.Category) + " " + GameUtil.GetFormattedMass(part.Mass) + " · " + options.Materials[index].ProperName());
        }

        void AddChoices(string key, IEnumerable<(string id, string name, string help)> choices, Func<string> read, System.Action<string> write)
        {
            UiControls.Caption(list, Get(key));
            var flow = UiControls.Flow(list, key);
            var marks = new List<System.Action>();
            foreach (var (id, name, help) in choices)
            {
                var chip = UiControls.FlowChip(flow, name, () =>
                {
                    write(id);
                    foreach (var mark in marks) mark();
                }, read() == id);
                chip.name = key + ":" + (id ?? "none");
                marks.Add(() => UiKit.Mark(chip, read() == id));
                if (!string.IsNullOrEmpty(help)) HoverCard.Attach(chip, name, help);
            }
        }

        void AddDuplicant()
        {
            var who = UiControls.Caption(list, "");
            GameObject random = null;
            var choose = UiKit.Button(list, Get("spawn.chooseDuplicant"), () => DuplicantDesigner.Open(Overlay,
                options.Design ?? DuplicantDesign.Random(spawnSelection.Prefab.PrefabTag), design => { options.Design = design; Show(); }));
            choose.name = "ChooseDuplicant";
            UiKit.Grow(choose, 34f);
            random = UiKit.Button(list, Get("spawn.randomDuplicant"), () => { options.Design = null; Show(); });
            random.name = "RandomDuplicant";
            UiKit.Grow(random, 34f);
            Show();

            void Show()
            {
                if (who == null) return;
                who.text = options.Design == null ? Get("spawn.duplicantRandom") : Get("spawn.duplicantChosen", options.Design.Name);
                UiKit.Enable(random.GetComponent<Button>(), options.Design != null);
            }
        }
    }

    private static Tuple<Sprite, Color> MaterialIcon(Tag material)
    {
        try { return Def.GetUISprite(material); }
        catch (Exception error) { ErrorGuard.Log("material icon " + material.Name, error); return null; }
    }

    private void UpdatePlacementHint()
    {
        if (spawnSelection == null || placementLabel == null || batchPlacement != null || brushTool != null) return;
        string problem = spawnOptions.Check(out int count);
        placementLabel.text = problem == null ? Get("terminal.placing", spawnSelection.Name, count) : Get(problem);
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
        PlaceSelection(Grid.PosToCell(PlayerController.GetCursorPos(KInputManager.GetMousePos())));
        return true;
    }

    private void PlaceSelection(int cell)
    {
        if (spawnSelection == null || placementLabel == null || batchPlacement != null) return;
        if (!MapActions.Valid(cell)) { placementLabel.text = Get("map.invalidCell"); return; }
        if (spawnSelection.Building == null && Grid.Solid[cell]) { placementLabel.text = Get("spawn.blocked"); return; }
        var item = spawnSelection;
        string problem = spawnOptions.Check(out int requested);
        // Fluids go in as one message, so the total has to be a number the simulation can hold.
        if (problem == null && item.IsFluid && (double)spawnOptions.MassKg * requested > float.MaxValue) problem = "spawn.placeInvalidMass";
        if (problem != null) { placementLabel.text = Get(problem); return; }
        if (item.IsFluid)
        {
            try
            {
                bool placed = SpawnCatalog.SpawnFluid(cell, item, spawnOptions.MassKg * requested, spawnOptions.Kelvin(item.Element.defaultValues.temperature));
                ReportPlacement(item, placed ? requested : 0, requested);
            }
            catch (Exception error) { PlacementError(error); }
            return;
        }
        if (requested <= SpawnsPerFrame)
        {
            int count = 0;
            try { SpawnCatalog.SpawnBatch(cell, item, requested, spawnOptions, ref count); }
            catch (Exception error) { PlacementError(error); if (count == 0) return; }
            ReportPlacement(item, count, requested);
        }
        else batchPlacement = StartCoroutine(PlaceOverFrames(cell, item, requested, spawnOptions));
    }

    private IEnumerator PlaceOverFrames(int cell, SpawnCatalog.Entry item, int requested, SpawnOptions options)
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
            try { if (SpawnCatalog.Spawn(target, item, options)) count++; }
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
        ErrorGuard.Log("placement", error);
        placementLabel.text = Get("map.failed");
    }

    private void ReportPlacement(SpawnCatalog.Entry item, int count, int requested)
    {
        if (count == 0) { placementLabel.text = Get("spawn.blocked"); return; }
        var result = Get("terminal.placed", item.Name, count, requested);
        SetHint(result);
        placementLabel.text = result + " · " + Get("terminal.spawnAgain");
    }
}
