using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Klei.AI;
using Newtonsoft.Json;
using UnityEngine;
using Cell = TemplateClasses.Cell;
using Prefab = TemplateClasses.Prefab;
using Amount = TemplateClasses.TemplateAmountValue;
using Area = MapActions.CleanupArea;

// Slot contents are data only. Never persist scene references, absolute cells or the
// template Info (it contains Unity vectors and is recomputed by the game).
internal sealed class MapBlueprint
{
    internal const int CellLimit = 16384;
    private const int ByteLimit = 32 * 1024 * 1024;
    public int Version, Width, Height;
    public List<Cell> Cells = new();
    public List<Prefab> Buildings = new(), Items = new(), Ores = new(), Entities = new();

    private static string SlotPath(int slot) => Path.Combine(KMod.Manager.GetDirectory(), "config",
        "greglee0.ONIConsolePlus", "blueprints", "slot-" + slot + ".json");

    internal void Save(int slot) => WriteFile(SlotPath(slot));
    internal static MapBlueprint Load(int slot) => ReadFile(SlotPath(slot));

    internal void WriteFile(string path)
    {
        if (!WellFormed()) throw new InvalidDataException();
        string temp = path + ".tmp";
        string json = JsonConvert.SerializeObject(this);
        if (System.Text.Encoding.UTF8.GetByteCount(json) > ByteLimit) throw new InvalidDataException();
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(temp, json);
        if (File.Exists(path)) File.Replace(temp, path, null);
        else File.Move(temp, path);
    }

    internal static MapBlueprint ReadFile(string path)
    {
        if (!File.Exists(path)) return null;
        if (new FileInfo(path).Length > ByteLimit) throw new InvalidDataException();
        var data = JsonConvert.DeserializeObject<MapBlueprint>(File.ReadAllText(path));
        if (data == null || !data.WellFormed()) throw new InvalidDataException();
        return data;
    }

    private bool Inside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;
    private static bool Finite(float x) => x >= 0 && !float.IsInfinity(x);

    internal bool WellFormed()
    {
        if (Version != 1 || Width <= 0 || Height <= 0 || (long)Width * Height > CellLimit ||
            Cells == null || Cells.Count != Width * Height || Buildings == null || Items == null || Ores == null || Entities == null) return false;
        // Dense row order rules out holes, duplicates and off-rectangle writes.
        for (int i = 0; i < Cells.Count; i++)
        {
            var c = Cells[i];
            if (c == null || c.location_x != i % Width || c.location_y != i / Width || c.preventFoWReveal || c.element == SimHashes.Void ||
                !Finite(c.mass) || !Finite(c.temperature) || !Finite(c.backwallMass) || !Finite(c.backwallTemperature)) return false;
        }
        return Buildings.Concat(Items).Concat(Ores).Concat(Entities).All(p => p != null && !string.IsNullOrEmpty(p.id) &&
            Inside(p.location_x, p.location_y) && Finite(p.temperature) && Finite(p.units) && Enum.IsDefined(typeof(Orientation), p.rotationOrientation) &&
            (p.amounts == null || p.amounts.All(a => a != null)) && (p.other_values == null || p.other_values.All(a => a != null)));
    }

    internal static bool Visible(Area area)
    {
        if ((long)area.Width * area.Height > CellLimit) return false;
        for (int y = area.MinY; y <= area.MaxY; y++)
            for (int x = area.MinX; x <= area.MaxX; x++)
            {
                int cell = Grid.XYToCell(x, y);
                if (!MapActions.Valid(cell) || !Grid.IsVisible(cell) || Grid.Element[cell].id == SimHashes.Void) return false;
            }
        return true;
    }

    internal static MapBlueprint Capture(Area area)
    {
        var data = new MapBlueprint { Version = 1, Width = area.Width, Height = area.Height };
        for (int y = 0; y < data.Height; y++)
            for (int x = 0; x < data.Width; x++)
                data.Cells.Add(new Cell(x, y, Grid.XYToCell(area.MinX + x, area.MinY + y)) { preventFoWReveal = false });

        foreach (var b in Components.BuildingCompletes.Items)
        {
            if (b == null || !area.Contains(Grid.PosToCell(b)) || !b.PlacementCells.All(area.Contains) ||
                !b.Def.ShowInBuildMenu || b.Def.DebugOnly || b.gameObject.HasTag(GameTags.ExcludeFromTemplate)) continue;
            var building = Describe(b.gameObject, Prefab.Type.Building);
            if (b.TryGetComponent<IHaveUtilityNetworkMgr>(out var utility))
                building.connections = (int)utility.GetNetworkManager().GetConnections(Grid.PosToCell(b), true);
            if (b.TryGetComponent<BuildingFacade>(out var facade)) building.facadeId = facade.CurrentFacade;
            if (b.TryGetComponent<Battery>(out var battery)) building.other_values = new[] { new Amount("joulesAvailable", battery.JoulesAvailable) };
            if (b.TryGetComponent<LogicSwitch>(out var toggle)) building.other_values = new[] { new Amount("switchSetting", toggle.IsSwitchedOn ? 1 : 0) };
            if (b.TryGetComponent<Storage>(out var storage))
                foreach (var item in storage.items)
                {
                    if (item == null || Excluded(item) || !item.TryGetComponent<PrimaryElement>(out var primary)) continue;
                    var entry = new TemplateClasses.StorageItem(item.PrefabID().Name, primary.Units, primary.Temperature,
                        primary.ElementID, Disease(primary), primary.DiseaseCount, item.GetComponent<ElementChunk>() != null);
                    entry.rottable.rotAmount = item.GetSMI<Rottable.Instance>()?.RotValue ?? 0f;
                    building.AssignStorage(entry);
                }
            data.Buildings.Add(building);
        }

        var seen = new HashSet<GameObject>();
        foreach (var pickup in Components.Pickupables.Items)
        {
            if (pickup == null || !pickup.isActiveAndEnabled || !area.Contains(Grid.PosToCell(pickup))) continue;
            var obj = pickup.gameObject;
            if (Excluded(obj) || obj.HasTag(GameTags.Stored) || obj.HasTag(GameTags.Equipped) || !seen.Add(obj)) continue;
            if (obj.GetComponent<ElementChunk>() != null) data.Ores.Add(Describe(obj, Prefab.Type.Ore));
            else data.Items.Add(Describe(obj, Prefab.Type.Pickupable));
        }
        foreach (var plant in Components.Uprootables.Items)
            if (plant != null) AddEntity(plant.gameObject);
        foreach (var vent in UnityEngine.Object.FindObjectsByType<Geyser>(FindObjectsSortMode.None)) AddEntity(vent.gameObject);
        foreach (var brain in Components.Brains.Items)
            if (brain != null && brain.gameObject.HasTag(GameTags.Creature)) AddEntity(brain.gameObject);
        return data;

        void AddEntity(GameObject obj)
        {
            int root = Grid.PosToCell(obj);
            if (!area.Contains(root) || Excluded(obj) || obj.HasTag(GameTags.Stored) || !seen.Add(obj)) return;
            if (obj.TryGetComponent<OccupyArea>(out var occupied) && occupied.OccupiedCellsOffsets.Any(o => !area.Contains(Grid.OffsetCell(root, o)))) return;
            data.Entities.Add(Describe(obj, Prefab.Type.Other));
        }

        Prefab Describe(GameObject obj, Prefab.Type kind)
        {
            var pos = Grid.CellToXY(Grid.PosToCell(obj));
            var p = obj.GetComponent<PrimaryElement>();
            var entry = new Prefab(obj.PrefabID().Name, kind, pos.x - area.MinX, pos.y - area.MinY, p?.ElementID ?? SimHashes.Vacuum,
                p?.Temperature ?? 293.15f, p?.Units ?? 1f, p == null ? null : Disease(p), p?.DiseaseCount ?? 0,
                obj.GetComponent<Rotatable>()?.GetOrientation() ?? Orientation.Neutral);
            if (kind == Prefab.Type.Pickupable) entry.rottable = new TemplateClasses.Rottable { rotAmount = obj.GetSMI<Rottable.Instance>()?.RotValue ?? 0f };
            if (kind == Prefab.Type.Building || kind == Prefab.Type.Other)
                entry.amounts = obj.GetAmounts()?.ModifierList.Select(a => new Amount(a.amount.Id, a.value)).ToArray();
            return entry;
        }
    }

    private static string Disease(PrimaryElement p) => p.DiseaseIdx == byte.MaxValue ? null : Db.Get().Diseases[p.DiseaseIdx].Id;
    private static bool Excluded(GameObject obj) => obj.HasTag(GameTags.BaseMinion) || obj.GetComponent<MinionIdentity>() != null ||
        obj.HasTag(GameTags.ExcludeFromTemplate);

    private bool Fits(Prefab p, CellOffset[] offsets) => offsets != null && offsets.All(offset =>
    {
        var rotated = Rotatable.GetRotatedCellOffset(offset, p.rotationOrientation);
        return Inside(p.location_x + rotated.x, p.location_y + rotated.y);
    });

    private static bool Available(SimHashes id) => ElementLoader.FindElementByHash(id)?.disabled == false;
    private static GameObject Resolve(string id)
    {
        var obj = Assets.GetPrefab(new Tag(id));
        return obj != null && !Excluded(obj) && Game.IsCorrectDlcActiveForCurrentSave(obj.GetComponent<KPrefabID>()) ? obj : null;
    }

    // Stamp clears pickups and Health components; check the entire target again at confirmation.
    internal string Problem(Area area, bool plans)
    {
        if (area.Width != Width || area.Height != Height || !Visible(area)) return "bp.bounds";
        if (plans && Buildings.Count == 0) return "bp.noBuildings";
        foreach (var p in Buildings)
        {
            var def = Assets.GetBuildingDef(p.id);
            if (def == null || def.BuildingComplete == null || def.Deprecated || def.DebugOnly || !def.ShowInBuildMenu || !Game.IsCorrectDlcActiveForCurrentSave(def) ||
                !Available(p.element) || !Fits(p, def.PlacementOffsets) || def.DefaultElements().Count == 0) return "bp.incompatible";
            // The native loader marks the unrotated building first, then applies its rotation.
            if (!plans && def.PlacementOffsets.Any(o => !Inside(p.location_x + o.x, p.location_y + o.y))) return "bp.incompatible";
            if (!plans && p.storage != null && (def.BuildingComplete.GetComponent<Storage>() == null ||
                p.storage.Any(s => s == null || !Finite(s.units) || !Finite(s.temperature) || (s.isOre ? !Available(s.element) :
                    s.rottable == null || Resolve(s.id)?.GetComponent<PrimaryElement>() == null))))
                return "bp.incompatible";
        }
        if (plans) return null;
        // Native stamps overwrite both layers. Reject the entire operation before any writes.
        if (!Preferences.Current.AllowNeutroniumDestruction)
            foreach (var c in Cells)
            {
                int target = Grid.XYToCell(area.MinX + c.location_x, area.MinY + c.location_y);
                if (MapActions.Protected(Grid.Element[target].id) || MapActions.ProtectedWall(target)) return "map.protected";
            }
        if (Cells.Any(c => !Available(c.element) || !Available(c.backwallElement) ||
            (c.backwallElement != SimHashes.Vacuum && !ElementLoader.FindElementByHash(c.backwallElement).IsSolid)) ||
            Ores.Any(p => !Available(p.element)) || Items.Any(p => p.rottable == null)) return "bp.incompatible";
        foreach (var p in Items.Concat(Entities))
        {
            var prefab = Resolve(p.id);
            if (prefab == null || (prefab.TryGetComponent<OccupyArea>(out var occupy) && !Fits(p, occupy.OccupiedCellsOffsets))) return "bp.incompatible";
        }
        foreach (var minion in Components.LiveMinionIdentities)
            if (minion != null && (area.Contains(Grid.PosToCell(minion)) || area.Contains(Grid.CellAbove(Grid.PosToCell(minion))))) return "bp.occupied";
        foreach (var health in Components.Health.Items)
            if (health != null && area.Contains(Grid.PosToCell(health))) return "bp.occupied";
        foreach (var pickup in Components.Pickupables.Items)
            if (pickup != null && area.Contains(Grid.PosToCell(pickup)) && !MapActions.IsFloorDebris(pickup)) return "bp.occupied";
        foreach (var plant in Components.Uprootables.Items)
            if (plant != null && area.Contains(Grid.PosToCell(plant))) return "bp.occupied";
        foreach (var layer in Grid.ObjectLayers)
            if (layer != null && layer.Any(kv => area.Contains(kv.Key) && kv.Value != null &&
                (kv.Value.GetComponent<Building>() != null || kv.Value.GetComponent<OccupyArea>() != null))) return "bp.occupied";
        return null;
    }

    internal int Plan(int root)
    {
        int count = 0;
        foreach (var p in Buildings.OrderBy(p => p.location_y))
        {
            var def = Assets.GetBuildingDef(p.id);
            int cell = Grid.OffsetCell(root, p.location_x, p.location_y);
            if (def.BuildingUnderConstruction == null || !def.IsValidPlaceLocation(null, cell, p.rotationOrientation, out _)) continue;
            var materials = def.DefaultElementsWithPrimary(ElementLoader.FindElementByHash(p.element).tag);
            if (def.TryPlace(null, Grid.CellToPosCBC(cell, Grid.SceneLayer.Building), p.rotationOrientation, materials) != null) count++;
        }
        return count;
    }

    internal void Stamp(int root, System.Action completed)
    {
        var template = new TemplateContainer();
        template.Init(Cells, Buildings, Items, Ores, Entities);
        var pos = Grid.CellToXY(root);
        TemplateLoader.Stamp(template, new Vector2(pos.x, pos.y), completed);
    }
}
