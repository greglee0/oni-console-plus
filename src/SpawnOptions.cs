using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Klei.AI;
using UnityEngine;

// What can be chosen for one kind of thing before placing it: material, temperature, how far a
// plant has grown, and so on. Only what applies to the thing is offered.
internal sealed class SpawnOptions
{
    internal const string Mass = "spawn.placeMassPerUnit", Temperature = "spawn.placeTemperature", Maturity = "spawn.maturity",
        Age = "spawn.age", Incubation = "spawn.incubation", Freshness = "spawn.freshness", Condition = "spawn.condition";

    internal sealed class Number
    {
        internal readonly string Key;
        internal readonly bool Percent;
        internal string Text;

        internal Number(string key, float value, bool percent)
        {
            (Key, Percent) = (key, percent);
            Text = value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        internal bool TryRead(out float value) =>
            float.TryParse(Text?.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value) && Valid(value);

        private bool Valid(float value) => Percent ? value >= 0f && value <= 100f :
            Key == Mass ? value > 0f && !float.IsInfinity(value) : value + Celsius >= 1f && value + Celsius <= 9999f;

        internal string Problem => Percent ? "spawn.invalidPercent" : Key == Mass ? "spawn.placeInvalidMass" : "spawn.placeInvalidTemperature";
    }

    internal sealed class Part
    {
        internal string Category;
        internal float Mass;
        internal Tag[] Choices;
    }

    private const float Celsius = 273.15f;

    internal string Quantity = "1";
    internal readonly List<Number> Numbers = new List<Number>();
    internal readonly List<Part> Parts = new List<Part>();
    internal Tag[] Materials = System.Array.Empty<Tag>();
    internal readonly List<PlantMutation> Mutations = new List<PlantMutation>();
    internal string Mutation;
    internal bool CanBeTame, Tame;
    internal bool IsDuplicant;
    internal DuplicantDesign Design;

    internal static SpawnOptions For(SpawnCatalog.Entry item)
    {
        var made = new SpawnOptions();
        if (item.Building != null) made.AddMaterials(item.Building);
        else if (item.Element != null)
        {
            made.Numbers.Add(new Number(Mass, SpawnCatalog.DefaultMassKg, false));
            made.Numbers.Add(new Number(Temperature, Degrees(item.Element.defaultValues.temperature), false));
        }
        else made.AddFor(item.Prefab);
        return made;
    }

    private static float Degrees(float kelvin) => Mathf.Round((kelvin - Celsius) * 1000f) / 1000f;

    private void AddMaterials(BuildingDef def)
    {
        for (int i = 0; i < def.MaterialCategory.Length; i++)
        {
            var choices = MaterialSelector.GetValidMaterials(def.MaterialCategory[i], true).ToArray();
            if (choices.Length == 0) continue;
            Parts.Add(new Part { Category = def.MaterialCategory[i], Mass = def.Mass[i], Choices = choices });
        }
        Materials = Parts.Select(part => part.Choices[0]).ToArray();
    }

    private void AddFor(KPrefabID prefab)
    {
        var go = prefab.gameObject;
        IsDuplicant = prefab.HasTag(GameTags.BaseMinion);
        if (IsDuplicant) return;
        if (go.TryGetComponent<Growing>(out _)) Numbers.Add(new Number(Maturity, 100f, true));
        if (go.TryGetComponent<MutantPlant>(out _) && DlcManager.FeaturePlantMutationsEnabled())
            Mutations.AddRange(Db.Get().PlantMutations.resources.Where(mutation => !mutation.originalMutation && Suits(mutation, go)));
        if (go.GetDef<AgeMonitor.Def>() != null) Numbers.Add(new Number(Age, 25f, true));
        CanBeTame = go.GetDef<WildnessMonitor.Def>() != null;
        if (go.GetDef<IncubationMonitor.Def>() != null) Numbers.Add(new Number(Incubation, 0f, true));
        if (go.GetDef<Rottable.Def>() != null) Numbers.Add(new Number(Freshness, 100f, true));
        if (go.TryGetComponent<Durability>(out _)) Numbers.Add(new Number(Condition, 100f, true));
        if (go.TryGetComponent<Pickupable>(out _) && !prefab.HasTag(GameTags.Creature) && go.TryGetComponent<PrimaryElement>(out var material))
            Numbers.Add(new Number(Temperature, Degrees(material.InternalTemperature > 1f ? material.InternalTemperature : 293.15f), false));
    }

    private static bool Suits(PlantMutation mutation, GameObject plant)
    {
        string id = plant.GetComponent<MutantPlant>().SpeciesID.Name;
        return (mutation.requiredPrefabIDs.Count == 0 || mutation.requiredPrefabIDs.Contains(id)) && !mutation.restrictedPrefabIDs.Contains(id);
    }

    // Returns the text key of the first problem, or null.
    internal string Check(out int quantity)
    {
        if (!int.TryParse(Quantity?.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out quantity) || quantity <= 0) return "spawn.placeInvalidQuantity";
        foreach (var number in Numbers)
            if (!number.TryRead(out _)) return number.Problem;
        return null;
    }

    internal bool TryGet(string key, out float value)
    {
        value = 0f;
        return Numbers.FirstOrDefault(number => number.Key == key)?.TryRead(out value) == true;
    }

    internal float MassKg => TryGet(Mass, out float value) ? value : SpawnCatalog.DefaultMassKg;

    internal float Kelvin(float otherwise) => TryGet(Temperature, out float value) ? value + Celsius : otherwise;

    // These are read while the object starts up, so they have to be there first.
    internal void BeforeStart(GameObject made)
    {
        if (TryGet(Temperature, out float celsius) && made.TryGetComponent<PrimaryElement>(out var element)) element.Temperature = celsius + Celsius;
        if (Mutation != null && made.TryGetComponent<MutantPlant>(out var plant)) plant.SetSubSpecies(new List<string> { Mutation });
    }

    // Everything else belongs to objects the game creates on start, one frame after placing.
    internal void ApplyWhenReady(GameObject made)
    {
        if ((Numbers.Count != 0 || CanBeTame || Mutation != null) && ConsoleUI.Active != null) ConsoleUI.Active.StartCoroutine(Finish(made));
    }

    private IEnumerator Finish(GameObject made)
    {
        for (int frame = 0; frame < 30 && made != null && !made.GetComponent<KPrefabID>().isSpawned; frame++) yield return null;
        if (made == null) yield break;
        try { Apply(made); }
        catch (System.Exception error) { ErrorGuard.Log("apply options to " + made.name, error); }
    }

    private void Apply(GameObject made)
    {
        var amounts = Db.Get().Amounts;
        if (Share(Maturity, out float grown)) made.GetComponent<Growing>()?.OverrideMaturityLevel(grown);
        if (Share(Age, out float age)) Fill(amounts.Age, age);
        if (Share(Incubation, out float incubation)) Fill(amounts.Incubation, incubation);
        if (CanBeTame) Fill(amounts.Wildness, Tame ? 0f : 1f);
        if (Share(Freshness, out float fresh) && made.GetSMI<Rottable.Instance>() is Rottable.Instance food) food.RotValue = food.def.spoilTime * fresh;
        if (Share(Condition, out float condition) && made.TryGetComponent<Durability>(out var wear))
            HarmonyLib.AccessTools.Field(typeof(Durability), "durability")?.SetValue(wear, condition);
        if (Mutation != null && made.TryGetComponent<MutantPlant>(out var plant))
        {
            // The player picked the mutation by name, so the colony knows it: otherwise the plant is
            // shown as unknown and its seeds cannot be planted.
            plant.Analyze();
            PlantSubSpeciesCatalog.Instance.IdentifySubSpecies(plant.SubSpeciesID);
        }

        bool Share(string key, out float share)
        {
            bool found = TryGet(key, out share);
            share /= 100f;
            return found;
        }

        void Fill(Amount amount, float share)
        {
            var instance = amount.Lookup(made);
            if (instance != null) instance.SetValue(instance.GetMax() * share);
        }
    }
}
