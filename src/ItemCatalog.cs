using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

internal static class ItemCatalog
{
    internal sealed class Entry
    {
        internal string Name;
        internal string Id;
        internal Element Element;
        internal KPrefabID Prefab;
        internal bool UsesCount => Prefab != null && Assets.IsTagCountable(Prefab.PrefabTag);
    }

    internal static bool Matches(string name, string id, string query)
    {
        query = (query ?? "").Trim();
        return query.Length == 0 || name.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0 ||
            id.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // Every material that can exist as loose matter or a fluid in this game.
    internal static IEnumerable<(Element element, string name, string category)> Elements()
    {
        foreach (var element in ElementLoader.elements)
        {
            if (element == null || element.disabled || element.IsVacuum || element.id == SimHashes.Void ||
                element.substance == null || element.HasTag(GameTags.HideFromSpawnTool)) continue;
            string category = element.IsLiquid ? "liquid" : element.IsGas ? "gas" :
                element.HasTag(GameTags.Metal) || element.HasTag(GameTags.RefinedMetal) || element.HasTag(GameTags.PreciousMetal) ? "metal" : "solid";
            yield return (element, string.IsNullOrWhiteSpace(element.name) ? element.tag.Name : STRINGS.UI.StripLinkFormatting(element.name), category);
        }
    }

    internal static string Classify(KPrefabID prefab)
    {
        if (prefab.HasTag(GameTags.Edible) || prefab.HasTag(GameTags.CookingIngredient)) return "food";
        if (prefab.HasTag(GameTags.Seed)) return "seed";
        if (prefab.HasTag(GameTags.Egg)) return "egg";
        if (prefab.HasTag(GameTags.Suit) || prefab.HasTag(GameTags.Clothes) || prefab.GetComponent<Equippable>() != null) return "equipment";
        if (prefab.HasTag(GameTags.IndustrialProduct) || prefab.HasTag(GameTags.IndustrialIngredient) ||
            prefab.HasTag(GameTags.TechComponents) || prefab.HasTag(GameTags.Medicine)) return "industrial";
        return "other";
    }

    internal static Entry ForDelivery(SpawnCatalog.Entry item)
    {
        if (item.Building != null || (item.Prefab != null && (item.Prefab.HasTag(GameTags.BaseMinion) || item.Prefab.HasTag(GameTags.Creature)))) return null;
        var element = item.Element ?? (item.Prefab != null ? ElementLoader.GetElement(item.Prefab.PrefabTag) : null);
        if (element != null && (element.disabled || element.IsVacuum || element.substance == null || element.HasTag(GameTags.HideFromSpawnTool)))
            return null;
        if (element == null && (item.Prefab == null || item.Prefab.GetComponent<Pickupable>() == null || item.Prefab.GetComponent<PrimaryElement>() == null))
            return null;
        return new Entry { Name = item.Name, Id = item.Id, Element = element, Prefab = element == null ? item.Prefab : null };
    }

    internal static bool Deliver(Entry item, MinionIdentity recipient, int amount)
    {
        if (recipient == null || !recipient.TryGetComponent<Storage>(out var storage))
            return false;
        if (item.Element != null)
        {
            float temperature = item.Element.defaultValues.temperature;
            storage.AddElement(item.Element.id, amount, Mathf.Max(1f, temperature), byte.MaxValue, 0, do_disease_transfer: false);
            return true;
        }

        // Instantiate with normal game initialization. Pickupable storage handles stack merging.
        int copies = item.UsesCount ? amount : 1;
        for (int index = 0; index < copies; index++)
        {
            GameObject copy = Util.KInstantiate(item.Prefab.gameObject, recipient.transform.position);
            copy.SetActive(true);
            if (copy.TryGetComponent<PrimaryElement>(out var primary))
            {
                if (item.UsesCount)
                    primary.Units = 1f;
                else
                    primary.Mass = amount;
            }
            storage.Store(copy, hide_popups: true, do_disease_transfer: false);
        }
        return true;
    }
}
