using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch]
internal static class ConsoleDirectPlacement
{
    private static bool Enabled => ColonyCheats.FreeBuild && Preferences.Current.FreeBuildDirectPlacement;

    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(BuildTool), "TryBuild", new[] { typeof(int) });
        yield return AccessTools.Method(typeof(BuildTool), "PostProcessBuild", new[] { typeof(bool), typeof(Vector3), typeof(GameObject) });
    }

    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
    {
        var code = instructions.ToList();
        var native = AccessTools.Field(typeof(DebugHandler), nameof(DebugHandler.InstantBuildMode));
        var reads = code.Where(i => i.LoadsField(native)).ToArray();
        if (reads.Length != 1 || reads[0].blocks.Count != 0)
        {
            ErrorGuard.Log("Free construction: " + __originalMethod.Name, new NotSupportedException("Unexpected native instant-build branch."));
            return code;
        }

        // Preserve the original branch targets. Pass the placement cell or the
        // post-build flag instead of reading the global debug field here.
        var arg = reads[0];
        int index = code.IndexOf(arg);
        arg.opcode = OpCodes.Ldarg_1;
        arg.operand = null;
        string gate = __originalMethod.Name == "TryBuild" ? nameof(UseInstantPlacement) : nameof(UseInstantFeedback);
        code.Insert(index + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(ConsoleDirectPlacement), gate)));
        return code;
    }

    private static bool UseInstantPlacement(int cell) => DebugHandler.InstantBuildMode ||
        (Enabled && Grid.IsValidBuildingCell(cell) && Grid.IsActiveWorld(cell) && Grid.IsVisible(cell));

    private static bool UseInstantFeedback(bool placedInstantly) => DebugHandler.InstantBuildMode || (Enabled && placedInstantly);
}
