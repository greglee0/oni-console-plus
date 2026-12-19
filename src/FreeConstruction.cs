using System.Collections.Generic;
using System.Linq;
using HarmonyLib;

[HarmonyPatch(typeof(PlanScreen), "IsDefResearched")]
[RequiredFor(Cheat.FreeBuild, Cheat.AllResearch)]
internal static class FreeConstructionResearch
{
    private static bool Prefix(ref bool __result)
    {
        if (!ColonyCheats.FreeBuild && !ColonyCheats.AllResearch)
            return true;
        // This is the plan menu's check, not a purchase. Other requirements still run.
        __result = true;
        return false;
    }
}

[HarmonyPatch(typeof(PlanBuildingToggle), "CheckResearch")]
[RequiredFor(Cheat.FreeBuild)]
internal static class FreeConstructionButton
{
    private static void Postfix(ref bool ___researchComplete) => ___researchComplete |= ColonyCheats.FreeBuild;
}

[HarmonyPatch(typeof(BuildMenu), nameof(BuildMenu.BuildableState))]
[RequiredFor(Cheat.FreeBuild)]
internal static class AlternateBuildMenu
{
    private static void Postfix(BuildingDef def, ref PlanScreen.RequirementsState __result)
    {
        if (ColonyCheats.FreeBuild && __result == PlanScreen.RequirementsState.Tech && def.IsAvailable() && Game.IsCorrectDlcActiveForCurrentSave(def))
            __result = PlanScreen.RequirementsState.Complete;
    }
}

[HarmonyPatch(typeof(MaterialSelector), nameof(MaterialSelector.RefreshToggleContents))]
[RequiredFor(Cheat.FreeBuild)]
internal static class FreeConstructionMaterials
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var discovered = AccessTools.Method(typeof(DiscoveredResources), nameof(DiscoveredResources.IsDiscovered), new[] { typeof(Tag) });
        var visible = AccessTools.Method(typeof(FreeConstructionMaterials), nameof(IsVisible));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(discovered))
            {
                instruction.opcode = System.Reflection.Emit.OpCodes.Call;
                instruction.operand = visible;
            }
            yield return instruction;
        }
    }

    private static bool IsVisible(DiscoveredResources resources, Tag material) => resources.IsDiscovered(material) ||
        (ColonyCheats.FreeBuild && ElementLoader.GetElement(material)?.disabled != true);
}

[HarmonyPatch(typeof(MaterialSelector), "AutoSelectAvailableMaterialInternal")]
[RequiredFor(Cheat.FreeBuild)]
internal static class FreeConstructionAutoSelect
{
    private static void Postfix(MaterialSelector __instance, Recipe ___activeRecipe, ref bool __result)
    {
        if (__result || !ColonyCheats.FreeBuild)
            return;
        // Prefer the native stocked choice when it exists; otherwise choose a visible, valid material.
        var visible = __instance.ElementToggles.Where(pair => pair.Value.gameObject.activeSelf)
            .OrderBy(pair => pair.Value.transform.GetSiblingIndex()).ToArray();
        if (visible.Length == 0)
            return;
        __instance.TrySelectMaterial(visible[0].Key, ___activeRecipe, true);
        __result = __instance.CurrentSelectedElement == visible[0].Key;
    }
}
