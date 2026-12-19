using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;

// Picks the contents of one care package. The choice replaces the game's random draw for that
// card, and everything after it, from the picture to the delivery, is the stock code.
internal static class CarePackageChooser
{
    private static readonly System.Reflection.FieldInfo Packages = AccessTools.Field(typeof(Immigration), "carePackages");
    private static CarePackageInfo next;

    // Gives the next draw this package instead of a random one.
    internal static void Draw(CarePackageInfo package, System.Action draw)
    {
        next = package;
        try { draw(); }
        finally { next = null; }
    }

    internal static void Open(Transform parent, CarePackageInfo current, System.Action<CarePackageInfo> use)
    {
        var packages = (Packages?.GetValue(Immigration.Instance) as List<CarePackageInfo> ?? new List<CarePackageInfo>())
            .Where(package => NameOf(package).Length != 0).OrderBy(NameOf, StringComparer.CurrentCultureIgnoreCase).ToArray();
        var dialog = Dialog.Open(parent, "CarePackageChooser", Texts.Get("pod.packageTitle"), new Vector2(900f, 640f));
        var pane = ConsoleUI.Pane(dialog.Body, "Packages", 0f, 1f, 0f, 0f);
        var chosen = current;
        string query = "", amount = AmountText(current);
        Transform tiles = null;
        TMP_InputField field = null;
        var search = UiControls.Input(pane, Texts.Get("catalog.search"), "", text => { query = text; Fill(); });
        UiKit.FromTop(search.gameObject, 8f, 36f, 8f, 8f);
        tiles = UiControls.Flow(ConsoleUI.ScrollArea(pane, "PackageScroll", 8f, 52f, 8f, 52f), "Packages");
        var flow = tiles.GetComponent<FlowLayout>();
        (flow.RowHeight, flow.Gap) = (92f, 6f);

        var row = UiKit.Row(pane, 36f, 8f);
        var rect = (RectTransform)row.transform;
        (rect.anchorMin, rect.anchorMax) = (Vector2.zero, Vector2.right);
        (rect.offsetMin, rect.offsetMax) = (new Vector2(8f, 8f), new Vector2(-8f, 44f));
        UiControls.Caption(row.transform, Texts.Get("pod.amount"));
        field = UiControls.Input(row.transform, Texts.Get("pod.amount"), amount, text => amount = text);
        field.name = "PackageAmount";
        UiKit.Fixed(field.gameObject, 140f, 36f);
        Fill();
        dialog.AddButton("PackageCancel", Texts.Get("design.cancel"), Dialog.Close);
        dialog.AddButton("PackageUse", Texts.Get("design.use"), () =>
        {
            if (!float.TryParse(amount.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float quantity) ||
                !(quantity > 0f) || quantity > 100000f) { dialog.Report(Texts.Get("pod.invalidAmount")); return; }
            Dialog.Close();
            use(quantity == chosen.quantity ? chosen : new CarePackageInfo(chosen.id, quantity, null, chosen.facadeID));
        }, primary: true);

        void Fill()
        {
            UiControls.Clear(tiles);
            foreach (var package in packages.Where(package => ItemCatalog.Matches(NameOf(package), package.id, query)))
            {
                var tile = UiKit.Clickable("Package:" + package.id, tiles, () =>
                {
                    chosen = package;
                    field.text = amount = AmountText(package);
                    Fill();
                });
                UiKit.Fixed(tile, 134f, 92f);
                UiKit.Mark(tile, package == chosen || (package.id == chosen.id && package.quantity == chosen.quantity));
                UiKit.Inset(UiKit.Icon(tile.transform, "PackageIcon", IconOf(package)).gameObject, 30f, 36f, 30f, 4f);
                UiKit.Shrink(UiKit.Text(tile.transform, NameOf(package) + "\n" + QuantityOf(package), 13f, UiTheme.Ink, TextAlignmentOptions.Center, 4f, 2f, 4f, 56f), 9f);
            }
        }
    }

    private static string AmountText(CarePackageInfo package) => package.quantity.ToString("0.###", CultureInfo.InvariantCulture);

    private static string NameOf(CarePackageInfo package)
    {
        var prefab = Assets.TryGetPrefab(package.id);
        string name = prefab != null ? prefab.GetProperName() : ElementLoader.FindElementByName(package.id)?.name;
        return STRINGS.UI.StripLinkFormatting(name ?? "");
    }

    private static string QuantityOf(CarePackageInfo package)
    {
        if (ElementLoader.GetElement(package.id.ToTag()) != null) return GameUtil.GetFormattedMass(package.quantity);
        var food = EdiblesManager.GetFoodInfo(package.id);
        return food != null && food.CaloriesPerUnit > 0f ? GameUtil.GetFormattedCaloriesForItem(package.id, package.quantity) : "×" + AmountText(package);
    }

    private static Tuple<Sprite, Color> IconOf(CarePackageInfo package)
    {
        try { return Def.GetUISprite(package.id.ToTag()); }
        catch (Exception error) { ErrorGuard.Log("care package icon " + package.id, error); return null; }
    }

    [HarmonyPatch(typeof(Immigration), nameof(Immigration.RandomCarePackage))]
    private static class ChosenPackage
    {
        private static bool Prefix(ref CarePackageInfo __result)
        {
            if (next == null) return true;
            __result = next;
            return false;
        }
    }
}
