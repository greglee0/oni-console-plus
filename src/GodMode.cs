using HarmonyLib;
using Klei.AI;
using UnityEngine;

internal static class GodMode
{
    private const float BodyTemperature = 310.15f;

    internal static bool Protects(GameObject unit) => ColonyCheats.GodMode && unit != null &&
        unit.TryGetComponent<MinionIdentity>(out _) && !unit.HasTag(GameTags.Dead) &&
        !unit.HasTag(GameTags.Corpse) && !unit.HasTag(GameTags.Dying);

    internal static void OnSwitched()
    {
        if (ColonyCheats.GodMode) RefreshLiving(true);
        else
            foreach (var dupe in Components.LiveMinionIdentities)
                if (dupe != null) dupe.Trigger((int)GameHashes.OxygenBreatherHasAirChanged);
    }

    internal static void RefreshLiving(bool activated = false)
    {
        if (!ColonyCheats.GodMode) return;
        var amounts = Db.Get().Amounts;
        foreach (var dupe in Components.LiveMinionIdentities)
        {
            if (dupe == null || !Protects(dupe.gameObject)) continue;
            var go = dupe.gameObject;
            var health = dupe.GetComponent<Health>();
            if (health != null && health.State == Health.HealthState.Dead) continue;
            bool down = health?.IsIncapacitated() == true || go.HasTag(GameTags.Incapacitated) ||
                go.HasTag(GameTags.SuffocatingIncapacitated);
            Restore(health?.GetAmountInstance, true);
            Restore(amounts.Breath.Lookup(go), true);
            Restore(amounts.Calories.Lookup(go), true);
            Restore(amounts.Stress.Lookup(go), false);
            Restore(amounts.Toxicity.Lookup(go), false);
            Restore(amounts.RadiationBalance.Lookup(go), false);
            if (down) dupe.Trigger((int)GameHashes.IncapacitationRecovery);
            if (activated)
            {
                go.GetSMI<TemperatureMonitor.Instance>()?.UpdateTemperature(0f);
                dupe.Trigger((int)GameHashes.OxygenBreatherHasAirChanged);
            }
        }
    }

    private static void Restore(AmountInstance amount, bool full)
    {
        if (amount == null) return;
        float previous = amount.value;
        float value = full ? amount.GetMax() : amount.GetMin();
        if (value == previous) return;
        amount.SetValue(value);
        amount.Publish(value - previous, previous);
    }

    // Damage, death, knockout and cold each reach a duplicant through a different game call.

    [HarmonyPatch(typeof(Health), nameof(Health.Damage), typeof(float)), RequiredFor(Cheat.GodMode)]
    private static class Damage
    {
        private static bool Prefix(Health __instance, float amount) => amount <= 0f || !Protects(__instance.gameObject);
    }

    [HarmonyPatch(typeof(DeathMonitor.Instance), nameof(DeathMonitor.Instance.Kill)), RequiredFor(Cheat.GodMode)]
    private static class Death
    {
        private static bool Prefix(DeathMonitor.Instance __instance) => !__instance.IsDuplicant || !Protects(__instance.gameObject);
    }

    [HarmonyPatch(typeof(Health), nameof(Health.Incapacitate)), RequiredFor(Cheat.GodMode)]
    private static class Knockout
    {
        private static bool Prefix(Health __instance) => !Protects(__instance.gameObject);
    }

    [HarmonyPatch(typeof(Health), nameof(Health.OnHealthChanged)), RequiredFor(Cheat.GodMode)]
    private static class HealthChange
    {
        private static void Prefix(Health __instance, ref float delta)
        {
            if (__instance.State == Health.HealthState.Dead || !Protects(__instance.gameObject)) return;
            __instance.hitPoints = __instance.maxHitPoints;
            delta = Mathf.Max(delta, 0f);
        }
    }

    [HarmonyPatch(typeof(SuffocationMonitor.Instance), nameof(SuffocationMonitor.Instance.CanBreath)), RequiredFor(Cheat.GodMode)]
    private static class Breathing
    {
        private static void Postfix(SuffocationMonitor.Instance __instance, ref bool __result) =>
            __result |= Protects(__instance.gameObject);
    }

    [HarmonyPatch(typeof(TemperatureMonitor.Instance), nameof(TemperatureMonitor.Instance.UpdateTemperature)), RequiredFor(Cheat.GodMode)]
    private static class Warmth
    {
        private static void Postfix(TemperatureMonitor.Instance __instance)
        {
            if (Protects(__instance.gameObject)) __instance.temperature?.SetValue(BodyTemperature);
        }
    }

    // The stock colony registers AmountInstance.BatchUpdate, which bypasses Sim200ms and
    // applies its deltas on workers. Publish is the shared, main-thread notification path.
    [HarmonyPatch(typeof(AmountInstance), nameof(AmountInstance.Publish)), RequiredFor(Cheat.GodMode)]
    private static class AmountChange
    {
        private static void Prefix(AmountInstance __instance, ref float delta, float previous_value)
        {
            if (!ColonyCheats.GodMode) return;
            bool full;
            switch (__instance.amount?.Id)
            {
                case "HitPoints": case "Breath": case "Calories": full = true; break;
                case "Stress": case "Toxicity": case "RadiationBalance": full = false; break;
                default: return;
            }
            if (!Protects(__instance.gameObject)) return;
            float target = full ? __instance.GetMax() : __instance.GetMin();
            __instance.value = target;
            delta = target - previous_value;
        }
    }
}
