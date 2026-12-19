using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

// Flips a colony switch and brings the screens that cache its effect up to date.
internal static class ColonyToggles
{
    // Any of these may disappear in a game update. Refreshing is cosmetic, so a missing one is skipped.
    private static readonly MethodInfo RefreshBuildableStates = AccessTools.Method(typeof(PlanScreen), "RefreshBuildableStates");
    private static readonly MethodInfo RefreshCategories = AccessTools.Method(typeof(PlanScreen), "ForceUpdateAllCategoryToggles");
    private static readonly MethodInfo RefreshButtonResearch = AccessTools.Method(typeof(PlanBuildingToggle), "CheckResearch");
    private static readonly FieldInfo ResearchedDefs = AccessTools.Field(typeof(PlanScreen), "_researchedDefs");
    private static readonly FieldInfo CategoryEntries = AccessTools.Field(typeof(PlanScreen), "toggleEntries");
    private static readonly FieldInfo BuildingButtons = AccessTools.Field(typeof(PlanScreen), "allBuildingToggles");
    private static readonly Type CategoryEntry = AccessTools.Inner(typeof(PlanScreen), "ToggleEntry");
    private static readonly FieldInfo EntryTech = AccessTools.Field(typeof(ResearchEntry), "targetTech");
    private static readonly FieldInfo EntryColor = AccessTools.Field(typeof(ResearchEntry), "defaultColor");

    internal static void Flip(Cheat cheat)
    {
        if (!FeaturePatches.IsSupported(cheat)) return;
        ColonyCheats.Set(cheat, !ColonyCheats.IsOn(cheat));
        try
        {
            switch (cheat)
            {
                case Cheat.FreeBuild: RefreshConstruction(); break;
                case Cheat.InstantResearch: FinishCurrentResearch(); RefreshResearch(); RefreshConstruction(); break;
                case Cheat.AllResearch: RefreshResearch(); RefreshConstruction(true); break;
                case Cheat.GodMode: GodMode.OnSwitched(); break;
                case Cheat.FreePower: RefreshPower(); break;
            }
        }
        // The switch itself has taken effect; only a screen refresh can fail here.
        catch (Exception error) { ErrorGuard.Log("refresh after " + cheat, error); }
    }

    private static void FinishCurrentResearch()
    {
        if (ColonyCheats.InstantResearch && Research.Instance != null && Research.Instance.GetTargetResearch() is TechInstance target)
            Research.Instance.SetActiveResearch(target.tech);
    }

    private static void RefreshPower()
    {
        foreach (EnergyConsumer consumer in Components.EnergyConsumers)
        {
            if (consumer == null || !consumer.isSpawned) continue;
            if (ColonyCheats.FreePower) consumer.GetComponent<Operational>()?.SetFlag(EnergyConsumer.PoweredFlag, true);
            else if (!consumer.IsConnected) consumer.SetConnectionStatus(CircuitManager.ConnectionStatus.NotConnected);
            // Update the exact native status item even while the simulation is paused.
            if (consumer.TryGetComponent<RequireInputs>(out var inputs) && inputs.isSpawned && inputs.RequiresPower)
                inputs.Sim200ms(0f);
        }
    }

    private static void RefreshResearch()
    {
        if (EntryTech == null) return;
        var queue = Research.Instance?.GetResearchQueue();
        foreach (var screen in UnityEngine.Object.FindObjectsByType<ResearchScreen>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (var entry in screen.GetComponentsInChildren<ResearchEntry>(true))
            {
                if (entry == screen.entryPrefab || !(EntryTech.GetValue(entry) is Tech tech)) continue;
                // Queue changes repaint the entry and would otherwise lose its idle colour.
                var color = EntryColor?.GetValue(entry);
                entry.QueueStateChanged(queue != null && queue.Any(candidate => candidate.tech == tech));
                if (color != null) EntryColor.SetValue(entry, color);
                entry.UpdateProgressBars();
            }
    }

    private static void RefreshConstruction(bool forgetResearch = false)
    {
        var plan = PlanScreen.Instance;
        if (plan == null || !plan.isSpawned) return;
        if (forgetResearch)
        {
            (ResearchedDefs?.GetValue(plan) as IDictionary)?.Clear();
            var available = AccessTools.Field(CategoryEntry, "_areAnyRequiredTechItemsAvailable");
            var refresh = AccessTools.Method(CategoryEntry, "Refresh");
            foreach (var entry in CategoryEntries?.GetValue(plan) as IEnumerable ?? Array.Empty<object>())
            {
                available?.SetValue(entry, false);
                refresh?.Invoke(entry, null);
            }
        }
        // The native plan caches both requirements and per-button visibility.
        if (BuildingButtons?.GetValue(plan) is Dictionary<string, PlanBuildingToggle> buttons)
            foreach (var button in buttons.Values) RefreshButtonResearch?.Invoke(button, new object[] { null });
        var product = plan.ProductInfoScreen;
        var def = product?.currentDef;
        var before = def != null ? plan.GetBuildableState(def) : PlanScreen.RequirementsState.Invalid;
        RefreshBuildableStates?.Invoke(plan, new object[] { true });
        plan.Refresh();
        RefreshCategories?.Invoke(plan, new object[] { null });
        plan.ForceRefreshAllBuildingToggles();
        // The game reconfigures the selected recipe on a requirements-state change.
        // If only the usable materials changed, reselect them here without changing the facade.
        if (def != null && product.isActiveAndEnabled && plan.GetBuildableState(def) == before)
        {
            product.materialSelectionPanel.ClearMaterialToggles();
            product.SetMaterials(def);
        }
    }
}

[HarmonyPatch(typeof(ProductInfoScreen), nameof(ProductInfoScreen.MaterialsMet)), RequiredFor(Cheat.FreeBuild)]
internal static class FreeConstructionAvailability
{
    private static bool Prefix(Recipe recipe, ref bool __result)
    {
        if (!ColonyCheats.FreeBuild || recipe == null)
            return true;
        __result = true;
        return false;
    }
}

[HarmonyPatch(typeof(MaterialSelector), nameof(MaterialSelector.AllowInsufficientMaterialBuild)), RequiredFor(Cheat.FreeBuild)]
internal static class FreeConstructionSelection
{
    private static void Postfix(ref bool __result) => __result |= ColonyCheats.FreeBuild;
}

[HarmonyPatch(typeof(EnergyConsumer), nameof(EnergyConsumer.SetConnectionStatus)), RequiredFor(Cheat.FreePower)]
internal static class FreePowerStatus
{
    private static bool Prefix(Operational ___operational)
    {
        if (!ColonyCheats.FreePower) return true;
        ___operational?.SetFlag(EnergyConsumer.PoweredFlag, true);
        return false;
    }
}

[HarmonyPatch(typeof(EnergyConsumer), nameof(EnergyConsumer.EnergySim200ms)), RequiredFor(Cheat.FreePower)]
internal static class FreePowerTick
{
    private static void Postfix(Operational ___operational)
    {
        if (ColonyCheats.FreePower) ___operational?.SetFlag(EnergyConsumer.PoweredFlag, true);
    }
}
