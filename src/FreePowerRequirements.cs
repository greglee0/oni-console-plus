using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;

[HarmonyPatch(typeof(RequireInputs), "CheckRequirements")]
[RequiredFor(Cheat.FreePower)]
internal static class FreePowerRequirements
{
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        var connected = AccessTools.PropertyGetter(typeof(IEnergyConsumer), nameof(IEnergyConsumer.IsConnected));
        var powered = AccessTools.PropertyGetter(typeof(IEnergyConsumer), nameof(IEnergyConsumer.IsPowered));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(connected))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(FreePowerRequirements), nameof(ConnectionMeetsRequirement));
            }
            else if (instruction.Calls(powered))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = AccessTools.Method(typeof(FreePowerRequirements), nameof(PowerMeetsRequirement));
            }
            yield return instruction;
        }
    }

    // Only the consumer's input requirement treats free power as a connection. Preserve
    // the true circuit ID, wire overlay, generator warnings and non-electric requirements.
    private static bool ConnectionMeetsRequirement(IEnergyConsumer consumer) => HasFreePower(consumer) || consumer.IsConnected;
    private static bool PowerMeetsRequirement(IEnergyConsumer consumer) => HasFreePower(consumer) || consumer.IsPowered;
    private static bool HasFreePower(IEnergyConsumer consumer) => ColonyCheats.FreePower && consumer is EnergyConsumer;
}
