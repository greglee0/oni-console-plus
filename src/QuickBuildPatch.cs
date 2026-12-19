using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch(typeof(StandardWorker), nameof(StandardWorker.Work))]
[RequiredFor(Cheat.QuickBuild)]
internal static class QuickBuildPatch
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
    {
        var native = AccessTools.Method(typeof(Workable), nameof(Workable.WorkTick));
        var il = instructions.ToList();
        if (il.Count(i => i.Calls(native)) != 1)
            throw new System.InvalidOperationException("Unexpected StandardWorker.Work construction tick.");
        // Save the simulation step before the native fast-workers and skill/light modifiers.
        var elapsed = generator.DeclareLocal(typeof(float));
        yield return new CodeInstruction(OpCodes.Ldarg_1);
        yield return new CodeInstruction(OpCodes.Stloc, elapsed);
        foreach (var instruction in il)
        {
            if (instruction.Calls(native))
            {
                var load = new CodeInstruction(OpCodes.Ldloc, elapsed);
                load.labels.AddRange(instruction.labels);
                instruction.labels.Clear();
                yield return load;
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(QuickBuildPatch), nameof(TimedWorkTick));
            }
            yield return instruction;
        }
    }

    private static void Postfix(StandardWorker __instance, bool ___successFullyCompleted, ref WorkerBase.WorkResult __result)
    {
        if (!ColonyCheats.QuickBuild || !___successFullyCompleted || __result != WorkerBase.WorkResult.InProgress ||
            !(__instance.GetWorkable() is Constructable) ||
            (__instance.GetState() != WorkerBase.State.PendingCompletion && __instance.GetState() != WorkerBase.State.Completing))
            return;
        // Commit through the stock completion path in this tick, rather than waiting for the
        // multitool post-animation. Normal finish events, material spending and worker cleanup still run.
        __instance.CompleteWork();
        __result = WorkerBase.WorkResult.Success;
    }

    private static bool TimedWorkTick(Workable target, WorkerBase worker, float nativeDelta, float elapsed)
    {
        if (!ColonyCheats.QuickBuild || !(target is Constructable) || elapsed <= 0f)
            return target.WorkTick(worker, nativeDelta);
        float total = target.GetWorkTime();
        if (!(total > 0f) || float.IsInfinity(total))
            return target.WorkTick(worker, nativeDelta);
        // Keep the persisted progress in native work units. Switching modes keeps the built fraction
        // and never modifies a prefab, def, fetch, worker selection, or placement requirement.
        float delta = elapsed * (total / Preferences.Current.QuickBuildSeconds);
        bool finishes = delta >= target.WorkTimeRemaining || Mathf.Approximately(delta, target.WorkTimeRemaining);
        return target.WorkTick(worker, finishes ? Mathf.Max(delta, target.WorkTimeRemaining) : delta) || finishes;
    }
}
