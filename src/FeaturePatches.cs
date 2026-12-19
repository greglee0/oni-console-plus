using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

// Names the colony switches that cannot work without the marked patch class.
[AttributeUsage(AttributeTargets.Class)]
internal sealed class RequiredForAttribute : Attribute
{
    internal readonly Cheat[] Cheats;

    public RequiredForAttribute(params Cheat[] cheats) => Cheats = cheats;
}

// Applies every patch class on its own. After a game update, one missing method should cost
// the feature that needs it, not the whole console.
internal static class FeaturePatches
{
    private static readonly HashSet<Cheat> Unsupported = new();
    private static Harmony owner;

    internal static bool IsSupported(Cheat cheat) => !Unsupported.Contains(cheat);

    internal static void Initialize(Harmony harmony)
    {
        owner = harmony;
        Apply();
    }

    internal static void Apply()
    {
        Unsupported.Clear();
        var types = AccessTools.GetTypesFromAssembly(typeof(FeaturePatches).Assembly)
            .Where(type => type.IsDefined(typeof(HarmonyPatch), false)).ToArray();
        foreach (var type in types)
        {
            try { owner.CreateClassProcessor(type).Patch(); }
            catch (Exception error)
            {
                ErrorGuard.Log("patch " + type.Name, error);
                Remove(type);
                Unsupported.UnionWith(CheatsOf(type));
            }
        }
        // A switch with only some of its patches would half work, which is worse than being unavailable.
        foreach (var type in types)
        {
            var cheats = CheatsOf(type);
            if (cheats.Length != 0 && cheats.All(Unsupported.Contains)) Remove(type);
        }
    }

    internal static void RemoveAll() => owner?.UnpatchAll(owner.Id);

    private static Cheat[] CheatsOf(Type type) =>
        type.GetCustomAttribute<RequiredForAttribute>()?.Cheats ?? Array.Empty<Cheat>();

    private static void Remove(Type type)
    {
        foreach (var target in owner.GetPatchedMethods().ToArray())
        {
            var patches = Harmony.GetPatchInfo(target);
            if (patches == null) continue;
            foreach (var patch in patches.Prefixes.Concat(patches.Postfixes).Concat(patches.Transpilers).Concat(patches.Finalizers)
                .Where(patch => patch.owner == owner.Id && patch.PatchMethod.DeclaringType == type).ToArray())
                owner.Unpatch(target, patch.PatchMethod);
        }
    }
}
