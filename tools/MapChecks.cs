using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Reflection;
using Newtonsoft.Json;
using TemplateClasses;
using UnityEngine;

// Standalone process, not a game plugin. Uses ONI's actual template types and managed visibility arrays.
internal static class MapChecks
{
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += (_, e) =>
        {
            string path = Path.Combine(args[0], new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        string path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".json");
        try
        {
            Blueprint(path);
            Fog();
            Protection();
            Planning();
            return 0;
        }
        catch (Exception error)
        {
            for (; error != null; error = error.InnerException) Console.Error.WriteLine(error.GetType().Name + ": " + error.Message);
            return 1;
        }
        finally
        {
            File.Delete(path);
            File.Delete(path + ".tmp");
        }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine("PASS " + name);
    }

    private static void Protection()
    {
        var prefs = Preferences.Current;
        Check(!prefs.AllowNeutroniumDestruction && MapActions.Protected(SimHashes.Unobtanium), "protect neutronium by default");
        Check(!JsonConvert.DeserializeObject<Preferences>("{}").AllowNeutroniumDestruction, "old settings enable protection");
        Check(!MapActions.Protected(SimHashes.Granite) && !MapActions.Protected(SimHashes.Oxygen), "other materials unaffected");
        prefs.AllowNeutroniumDestruction = true;
        Check(!MapActions.Protected(SimHashes.Unobtanium), "explicit opt-in allows neutronium removal");
        Check(JsonConvert.DeserializeObject<Preferences>(JsonConvert.SerializeObject(prefs)).AllowNeutroniumDestruction, "persist opt-in");
        prefs.AllowNeutroniumDestruction = false;
        Check(MapActions.Protected(SimHashes.Unobtanium), "switching off restores protection");
    }

    private static void Planning()
    {
        Check(PlanningGrid.FitSize(256, 384, 1.8f) >= 192 && PlanningGrid.FitSize(400, 100, .5f) >= 400,
            "whole world fits landscape and portrait viewports");
        Check(PlanningGrid.GridStep(5, 30, 600) == 5 && PlanningGrid.GridStep(5, .5f, 600) == 20,
            "grid thins at overview zoom and preserves alignment");
        Check(BorderPlan.Slice(1, 4, false) == (1, 4), "protected border can fill three missing layers");
        Check(BorderPlan.Slice(5, 2, false) == (0, 0), "protected border never trims");
        Check(BorderPlan.Slice(5, 2, true) == (2, 5), "opt-in trims only excess depth");
        Check(BorderPlan.Slice(0, 3, true) == (0, 0) && BorderPlan.Slice(9, 2, true) == (0, 0), "skip missing rims and deep veins");
        for (int run = 0; run <= 10; run++)
            for (int depth = 1; depth <= 6; depth++)
            {
                var (start, end) = BorderPlan.Slice(run, depth, true);
                if (start < end && start < 1) throw new Exception("outer rim would be edited");
            }
        Console.WriteLine("PASS outermost rim retained at all depths");
        var preview = new BorderPlan();
        var fresh = new BorderPlan();
        preview.Changes.Add((12, SimHashes.Granite));
        fresh.Changes.Add((12, SimHashes.Granite));
        Check(preview.Matches(fresh), "accept unchanged preview");
        fresh.Changes[0] = (12, SimHashes.Unobtanium);
        Check(!preview.Matches(fresh), "reject stale preview");
        var vertices = new List<Vector3>();
        var uv = new List<Vector2>();
        var indices = new List<int>();
        StraightTerrain.Square(6, 8, vertices, uv, indices);
        StraightTerrain.Square(7, 8, vertices, uv, indices);
        Check(vertices.Count == 8 && uv.Count == 8 && indices.Count == 12 && vertices[1].x == vertices[4].x &&
            vertices[3].y == vertices[6].y && indices.Min() == 0 && indices.Max() == 7, "square mesh joins adjacent cells");
        var chunk = typeof(GroundRenderer).GetNestedType("ElementChunk", BindingFlags.NonPublic);
        var data = chunk?.GetNestedType("RenderData", BindingFlags.NonPublic);
        Check(chunk?.GetMethod("Build") != null && data?.GetField("uv") != null && data.GetField("pos") != null &&
            data.GetField("indices") != null && new[] { "opaque", "alpha", "element" }.All(name =>
                chunk.GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) != null), "installed renderer hook and buffers found");
    }

    private static void Blueprint(string path)
    {
        var data = new MapBlueprint { Version = 1, Width = 2, Height = 1 };
        data.Cells.Add(new Cell(0, 0, SimHashes.Unobtanium, 300f, 1000f, null, 0, false, SimHashes.Granite, 100f, 290f));
        data.Cells.Add(new Cell(1, 0, SimHashes.Oxygen, 290f, 1.5f, null, 0));
        var wire = new Prefab("Wire", Prefab.Type.Building, 1, 0, SimHashes.Copper, 300f, 1f, null, 0, Orientation.R90,
            null, new[] { new TemplateAmountValue("joulesAvailable", 37) }, 3);
        wire.AssignStorage(new StorageItem("Dirt", 1, 300f, SimHashes.Dirt, null, 0, true));
        data.Buildings.Add(wire);
        data.WriteFile(path);
        var copy = MapBlueprint.ReadFile(path);
        Check(copy.WellFormed(), "2x1 blueprint disk round trip");
        var cell = copy.Cells[0];
        var building = copy.Buildings[0];
        Check(cell.element == SimHashes.Unobtanium && cell.backwallElement == SimHashes.Granite &&
            cell.backwallTemperature == 290f && copy.Cells[1].mass == 1.5f, "neutronium, wall, temperature and gas mass");
        Check(building.rotationOrientation == Orientation.R90 && building.connections == 3 &&
            building.storage[0].element == SimHashes.Dirt && building.other_values[0].value == 37, "rotation, connections, inventory and state");
        building.location_x = 2;
        Check(!copy.WellFormed(), "reject entity outside rectangle");
        building.location_x = 1;
        cell.location_x = 1;
        Check(!copy.WellFormed(), "reject duplicate cell");
        cell.location_x = 0;
        cell.mass = float.NaN;
        Check(!copy.WellFormed(), "reject nonfinite mass");
        cell.mass = 4;
        copy.Version = 2;
        Check(!copy.WellFormed(), "reject unsupported format");
        copy.Version = 1;
        copy.Width = copy.Height = int.MaxValue;
        Check(!copy.WellFormed(), "reject overflowing area");
        var large = new MapBlueprint { Version = 1, Width = 128, Height = 128 };
        for (int i = 0; i < MapBlueprint.CellLimit; i++)
            large.Cells.Add(new Cell(i % 128, i / 128, SimHashes.Oxygen, 293f, 1f, null, 0));
        large.WriteFile(path);
        Check(MapBlueprint.ReadFile(path).Cells.Count == 16384, "replace slot with 128x128 map and reload");
        try { copy.WriteFile(path); throw new Exception("accepted invalid slot"); }
        catch (InvalidDataException) { Check(MapBlueprint.ReadFile(path).Width == 128, "failed write preserves previous slot"); }
    }

    private static void Fog()
    {
        Grid.Visible = new byte[] { 127 };
        Grid.Spawnable = new byte[] { 255 };
        Grid.VisMasks = new[] { Grid.VisFlags.Revealed };
        var before = new FogPreview.State(0);
        var undo = new MapUndo(false);
        Check(FogPreview.Paint(0, true, undo) && Grid.Visible[0] == 0 && !Grid.Revealed[0] &&
            Grid.Spawnable[0] == 255 && !undo.IsEmpty, "hide without rearming worldgen");
        Check(!FogPreview.Paint(0, true, undo), "skip unchanged fog");
        before.Restore(0);
        Check(Grid.Visible[0] == 127 && Grid.Revealed[0], "restore partial visibility and reveal flag");
        Check(FogPreview.Paint(0, false, new MapUndo(false)) && Grid.Visible[0] == 255, "clear fog");
    }
}
