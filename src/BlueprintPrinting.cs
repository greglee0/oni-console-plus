using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

// Shorten only decorative delays in the original blueprint reward screen. Keep the
// native print/continue buttons, server result predicates, and error display intact.
[HarmonyPatch]
internal static class BlueprintPrinting
{
    private static MethodBase TargetMethod() => AccessTools.EnumeratorMoveNext(
        AccessTools.Method(typeof(KleiItemDropScreen), "PresentItemRoutine"));

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var il = instructions.ToList();
        var wait = AccessTools.Method(typeof(Updater), nameof(Updater.WaitForSeconds), new[] { typeof(float) });
        var realtime = AccessTools.Constructor(typeof(WaitForSecondsRealtime), new[] { typeof(float) });
        var visual = AccessTools.Method(typeof(BlueprintPrinting), nameof(WaitForVisual));
        var visualRealtime = AccessTools.Method(typeof(BlueprintPrinting), nameof(WaitForVisualRealtime));
        var locals = Enumerable.Range(1, il.Count - 1)
            .Where(i => il[i].Calls(wait) && (IsSeconds(il[i - 1], .5f) || IsSeconds(il[i - 1], 1.25f))).ToArray();
        var confirmed = il.FindAll(instruction => instruction.opcode == OpCodes.Ldstr && Equals(instruction.operand, "additional_pre"));
        var loading = Enumerable.Range(1, il.Count - 1)
            .Where(i => il[i].opcode == OpCodes.Newobj && Equals(il[i].operand, realtime) && IsSeconds(il[i - 1], 2f)).ToArray();
        if (locals.Length != 2 || confirmed.Count != 1 || loading.Length != 1)
            return Unchanged(il);
        int marker = il.IndexOf(confirmed[0]);
        int reveal = il.FindIndex(marker + 1, Math.Min(32, il.Count - marker - 1), instruction => instruction.Calls(wait));
        if (reveal < 0 || locals.Contains(reveal) || loading[0] >= marker)
            return Unchanged(il);
        foreach (int index in locals.Append(reveal)) il[index].operand = visual;
        il[loading[0]].opcode = OpCodes.Call;
        il[loading[0]].operand = visualRealtime;
        return il;
    }

    private static IEnumerable<CodeInstruction> Unchanged(List<CodeInstruction> il)
    {
        Debug.LogWarning("ONI Console+: blueprint animation changed upstream; leaving native timing unchanged.");
        return il;
    }

    private static bool IsSeconds(CodeInstruction instruction, float seconds) =>
        instruction.opcode == OpCodes.Ldc_R4 && Equals(instruction.operand, seconds);

    internal static float VisualSeconds(float seconds) => Preferences.Current.FastBlueprintPrinting ? Math.Min(seconds, .02f) : seconds;
    private static Updater WaitForVisual(float seconds) => Updater.WaitForSeconds(VisualSeconds(seconds));
    private static WaitForSecondsRealtime WaitForVisualRealtime(float seconds) => new WaitForSecondsRealtime(VisualSeconds(seconds));
}
