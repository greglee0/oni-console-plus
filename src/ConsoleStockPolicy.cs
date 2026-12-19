using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using Klei;
using UnityEngine;

internal static class ConsoleStockPolicy
{
    [HarmonyPatch]
    [RequiredFor(Cheat.UnlimitedItems)]
    private static class WholeStackRemoval
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            var api = typeof(Storage);
            yield return AccessTools.Method(api, nameof(Storage.ConsumeAllIgnoringDisease), Type.EmptyTypes);
            yield return AccessTools.Method(api, nameof(Storage.ConsumeAllIgnoringDisease), new[] { typeof(Tag) });
            yield return AccessTools.Method(api, nameof(Storage.ConsumeIgnoringDisease), new[] { typeof(GameObject) });
        }

        private static bool Prefix() => !ColonyCheats.UnlimitedItems;
    }

    [HarmonyPatch]
    [RequiredFor(Cheat.UnlimitedItems)]
    private static class MeasuredWithdrawal
    {
        private static MethodBase TargetMethod()
        {
            var floatRef = typeof(float).MakeByRefType();
            var diseaseRef = typeof(SimUtil.DiseaseInfo).MakeByRefType();
            var elementRef = typeof(SimHashes).MakeByRefType();
            // The five-parameter, Recipe.Ingredient and void count wrappers
            // delegate to this overload in the supported game build.
            return AccessTools.Method(typeof(Storage), nameof(Storage.ConsumeAndGetDisease),
                new[] { typeof(Tag), typeof(float), floatRef, diseaseRef, floatRef, elementRef });
        }

        private static bool Prefix(float __1, ref float __2, ref SimUtil.DiseaseInfo __3,
            ref float __4, ref SimHashes __5)
        {
            if (!ColonyCheats.UnlimitedItems)
                return true;

            // Report a virtual withdrawal to the caller without mutating any
            // stored stack or propagating properties of physical material.
            (__2, __3, __4, __5) = (__1, SimUtil.DiseaseInfo.Invalid, 0f, SimHashes.Vacuum);
            return false;
        }
    }
}
