using HarmonyLib;
using UnityEngine;

// Extra buttons on the duplicant and care package cards. Both features are off until the
// player turns them on in the settings.
internal static class SelectionCards
{
    private static readonly System.Reflection.MethodInfo RedrawPackage = AccessTools.Method(typeof(CarePackageContainer), "Reshuffle");

    private static readonly System.Reflection.FieldInfo Reshuffled = AccessTools.Field(typeof(CharacterContainer), "OnReshuffled");

    private static Transform ScreenOf(Component card) => card.GetComponentInParent<Canvas>().rootCanvas.transform;

    private static Transform AddColumn(Component card)
    {
        UiKit.UseCurrentLanguage();
        var column = UiKit.Column(card.transform, "ConsoleCardButtons");
        if (!column.TryGetComponent<UnityEngine.UI.LayoutElement>(out var layout)) layout = column.AddComponent<UnityEngine.UI.LayoutElement>();
        layout.ignoreLayout = true;
        var rect = (RectTransform)column.transform;
        // The top left of the portrait: the duplicant stands in the middle and the outfit button is at the right.
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(82f, 64f);
        rect.anchoredPosition = new Vector2(8f, -45f);
        return rect;
    }

    private static void AddButton(Transform column, string name, string key, System.Action action)
    {
        var button = UiKit.Button(column, Texts.Get(key), action);
        button.name = name;
        UiKit.Grow(button, 28f);
    }

    [HarmonyPatch(typeof(CharacterContainer), "OnSpawn")]
    private static class DuplicantCard
    {
        private static void Postfix(CharacterContainer __instance, CharacterSelectionController ___controller)
        {
            if (___controller == null) return;
            bool starting = ___controller.IsStarterMinion;
            if (!(starting ? Preferences.Current.ChooseStartingDuplicants : Preferences.Current.ChoosePrintingPod)) return;
            var buttons = AddColumn(__instance);
            // The game has its own shuffle button at the start of a colony.
            if (!starting) AddButton(buttons, "CardReroll", "pod.reroll", () => __instance.Reshuffle(is_starter: false));
            AddButton(buttons, "CardChoose", "pod.choose", () =>
            {
                if (__instance.Stats == null) return;
                DuplicantDesigner.Open(ScreenOf(__instance), DuplicantDesign.From(__instance.Stats), design =>
                {
                    if (__instance == null) return;
                    __instance.SetMinion(design.Create());
                    // Some starts add a trait to everyone here, such as swimming on an ocean world.
                    (Reshuffled?.GetValue(__instance) as System.Action<CharacterContainer>)?.Invoke(__instance);
                });
            });
        }
    }

    [HarmonyPatch(typeof(CarePackageContainer), "OnSpawn")]
    private static class PackageCard
    {
        private static void Postfix(CarePackageContainer __instance, CharacterSelectionController ___controller)
        {
            if (!Preferences.Current.ChoosePrintingPod || RedrawPackage == null) return;
            var buttons = AddColumn(__instance);
            AddButton(buttons, "CardReroll", "pod.reroll", Redraw);
            AddButton(buttons, "CardChoose", "pod.choose", () =>
            {
                if (__instance.Info == null) return;
                CarePackageChooser.Open(ScreenOf(__instance), __instance.Info, package =>
                {
                    if (__instance != null) CarePackageChooser.Draw(package, Redraw);
                });
            });

            void Redraw()
            {
                // The stock redraw compares the wrong object and would leave the old package selected.
                if (___controller != null && __instance.carePackageInstanceData != null && ___controller.IsSelected(__instance.carePackageInstanceData))
                    __instance.DeselectDeliverable();
                RedrawPackage.Invoke(__instance, new object[] { false });
            }
        }
    }

    [HarmonyPatch(typeof(ImmigrantScreen), "Initialize")]
    private static class WholePod
    {
        private const string Name = "ConsolePodRefresh";

        private static void Postfix(ImmigrantScreen __instance, KButton ___rejectButton)
        {
            // Beside "reject all". As its child it follows the stock layout wherever that puts the button.
            var old = ___rejectButton.transform.Find(Name);
            if (old != null) UiKit.Discard(old.gameObject);
            if (!Preferences.Current.ChoosePrintingPod) return;
            UiKit.UseCurrentLanguage();
            var button = UiKit.Button(___rejectButton.transform, Texts.Get("pod.rerollAll"), __instance.DebugShuffleOptionsInstant);
            button.name = Name;
            if (!button.TryGetComponent<UnityEngine.UI.LayoutElement>(out var layout)) layout = button.AddComponent<UnityEngine.UI.LayoutElement>();
            layout.ignoreLayout = true;
            var rect = (RectTransform)button.transform;
            (rect.anchorMin, rect.anchorMax, rect.pivot) = (Vector2.zero, Vector2.up, new Vector2(1f, .5f));
            rect.sizeDelta = new Vector2(150f, 0f);
            rect.anchoredPosition = new Vector2(-12f, 0f);
        }
    }
}
