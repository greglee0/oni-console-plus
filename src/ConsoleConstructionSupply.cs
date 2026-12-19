using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

internal static class ConsoleConstructionSupply
{
    [HarmonyPatch(typeof(FetchList2), nameof(FetchList2.Submit))]
    [RequiredFor(Cheat.FreeBuild)]
    private static class SupplyBlueprint
    {
        private static readonly FieldInfo ActiveFetch = AccessTools.Field(typeof(Constructable), "fetchList");

        private static void Prefix(FetchList2 __instance, bool __1)
        {
            var target = __instance.Destination;
            if (!ColonyCheats.FreeBuild || !__1 || target == null || __instance.FetchOrders.Count == 0 ||
                !target.TryGetComponent<Constructable>(out var blueprint) ||
                !ReferenceEquals(ActiveFetch?.GetValue(blueprint), __instance))
                return;

            // Keep the building recipe and its accounting intact. Simulate
            // only missing deliveries, before the stock fetch checks run.
            var missing = __instance.GetRemainingMinimum();
            var totals = new Dictionary<Tag, float>();
            foreach (var ingredient in blueprint.Recipe.GetAllIngredients(blueprint.SelectedElementsTags))
            {
                totals.TryGetValue(ingredient.tag, out float total);
                totals[ingredient.tag] = total + ingredient.amount;
            }

            var deliveries = new List<(Element material, float mass)>(missing.Count);
            foreach (var entry in missing)
            {
                totals.TryGetValue(entry.Key, out float total);
                float required = Math.Max(entry.Value, total - target.GetAmountAvailable(entry.Key));
                if (required <= 0f)
                    continue;
                var element = ElementLoader.GetElement(entry.Key);
                if (element == null || element.disabled || float.IsNaN(required) || float.IsInfinity(required) ||
                    (!element.IsSolid && !element.IsLiquid && !element.IsGas))
                    return; // Unsupported material: let the normal fetch run.
                deliveries.Add((element, required));
            }

            foreach (var delivery in deliveries)
                target.AddElement(delivery.material.id, delivery.mass, delivery.material.defaultValues.temperature,
                    byte.MaxValue, 0, keep_zero_mass: false, do_disease_transfer: false);
            // Native Submit performs the completion callback, need tracking,
            // build chore scheduling, and construction prerequisite checks.
        }
    }

    [HarmonyPatch(typeof(PlanScreen), nameof(PlanScreen.GetBuildingPriority))]
    [RequiredFor(Cheat.FreeBuild)]
    private static class UninitializedPlanPriority
    {
        private static readonly PrioritySetting DeferredPriority = new(PriorityScreen.PriorityClass.basic, -1);

        private static bool Prefix(PlanScreen __instance, ref PrioritySetting __result)
        {
            var recipePanel = __instance.ProductInfoScreen;
            var selection = recipePanel == null ? null : recipePanel.materialSelectionPanel;
            if (selection != null && selection.PriorityScreen != null)
                return true;
            __result = DeferredPriority;
            return false;
        }
    }
}
