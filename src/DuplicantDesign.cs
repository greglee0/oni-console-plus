using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Database;
using HarmonyLib;
using Klei.AI;
using TUNING;

// Who a new duplicant should be. The game's own class still builds them, so attributes follow
// from interests and traits by the stock rules.
internal sealed class DuplicantDesign
{
    // The game has an attribute bonus for one, two or three interests, and none for more.
    internal static int MaxInterests => DUPLICANTSTATS.APTITUDE_ATTRIBUTE_BONUSES.Length;

    private static readonly MethodInfo GenerateAttributes = AccessTools.Method(typeof(MinionStartingStats), "GenerateAttributes");

    internal Personality Person { get; private set; }
    internal string Name;
    internal readonly List<SkillGroup> Interests = new List<SkillGroup>();
    internal readonly List<Trait> Traits = new List<Trait>();
    internal Trait Stress, Joy;

    internal bool IsBionic => Person.model == GameTags.Minions.Models.Bionic;

    internal static DuplicantDesign From(MinionStartingStats stats)
    {
        var design = new DuplicantDesign { Person = stats.personality, Name = stats.Name, Stress = stats.stressTrait, Joy = stats.joyTrait };
        design.Interests.AddRange(stats.skillAptitudes.Where(pair => pair.Value > 0f).Select(pair => pair.Key));
        // The first trait is the model's built-in one.
        design.Traits.AddRange(stats.Traits.Skip(1));
        return design;
    }

    internal static DuplicantDesign Random(Tag model) => From(new MinionStartingStats(model, is_starter_minion: false));

    // Changes the person and keeps the rest, unless the new model cannot have it.
    internal void Become(Personality person)
    {
        bool sameModel = person.model == Person.model;
        bool renamed = Name != Person.Name;
        Person = person;
        if (!renamed) Name = person.Name;
        var fresh = From(new MinionStartingStats(person));
        Stress = fresh.Stress;
        Joy = fresh.Joy;
        if (sameModel) return;
        Interests.Clear();
        Interests.AddRange(fresh.Interests);
        Traits.Clear();
        Traits.AddRange(fresh.Traits);
    }

    internal static IEnumerable<SkillGroup> AllInterests() => Db.Get().SkillGroups.resources.Where(group => group.allowAsAptitude);

    internal IEnumerable<Trait> Choices(bool positive) => (IsBionic
            ? positive ? DUPLICANTSTATS.BIONICUPGRADETRAITS : DUPLICANTSTATS.BIONICBUGTRAITS
            : positive ? DUPLICANTSTATS.GOODTRAITS.Concat(DUPLICANTSTATS.GENESHUFFLERTRAITS) : DUPLICANTSTATS.BADTRAITS)
        .Where(value => Game.Instance == null || Game.IsCorrectDlcActiveForCurrentSave(value))
        .Select(value => Db.Get().traits.TryGet(value.id)).Where(trait => trait != null).Distinct();

    internal static IEnumerable<Trait> Reactions(bool stress) => (stress ? DUPLICANTSTATS.STRESSTRAITS : DUPLICANTSTATS.JOYTRAITS)
        .Where(value => Game.Instance == null || Game.IsCorrectDlcActiveForCurrentSave(value))
        .Select(value => Db.Get().traits.TryGet(value.id)).Where(trait => trait != null);

    // Returns what had to go, so the window can say so.
    internal List<string> Toggle(Trait trait)
    {
        var removed = new List<string>();
        if (Traits.Remove(trait)) return removed;
        var rule = RuleOf(trait.Id);
        foreach (var other in Traits.Where(other => Excludes(rule, other.Id) || Excludes(RuleOf(other.Id), trait.Id)).ToArray())
        {
            Traits.Remove(other);
            removed.Add(NameOf(other));
        }
        foreach (var interest in Interests.Where(interest => rule.mutuallyExclusiveAptitudes?.Contains(interest.IdHash) == true).ToArray())
        {
            Interests.Remove(interest);
            removed.Add(interest.Name);
        }
        Traits.Add(trait);
        return removed;
    }

    internal bool Toggle(SkillGroup interest, List<string> removed)
    {
        if (Interests.Remove(interest)) return true;
        if (Interests.Count >= MaxInterests) return false;
        foreach (var trait in Traits.Where(trait => RuleOf(trait.Id).mutuallyExclusiveAptitudes?.Contains(interest.IdHash) == true).ToArray())
        {
            Traits.Remove(trait);
            removed.Add(NameOf(trait));
        }
        Interests.Add(interest);
        return true;
    }

    internal MinionStartingStats Create()
    {
        var stats = new MinionStartingStats(Person) { Name = Name, stressTrait = Stress, joyTrait = Joy, IsValid = true };
        stats.skillAptitudes.Clear();
        if (!IsBionic)
            foreach (var interest in Interests) stats.skillAptitudes.Add(interest, DUPLICANTSTATS.APTITUDE_BONUS);
        stats.Traits.RemoveRange(1, stats.Traits.Count - 1);
        stats.Traits.AddRange(Traits);
        stats.StartingLevels.Clear();
        // Negative traits pay out extra points, which the game spreads over the interests.
        int points = stats.skillAptitudes.Count == 0 ? 0 : Traits.Sum(trait => RuleOf(trait.Id).statBonus);
        var disabled = Traits.Where(trait => trait.disabledChoreGroups != null).SelectMany(trait => trait.disabledChoreGroups).ToList();
        GenerateAttributes.Invoke(stats, new object[] { points, disabled });
        return stats;
    }

    internal static string NameOf(Trait trait) => STRINGS.UI.StripLinkFormatting(trait.GetName() ?? trait.Id);

    private static bool Excludes(DUPLICANTSTATS.TraitVal rule, string id) => rule.mutuallyExclusiveTraits?.Contains(id) == true;

    private static DUPLICANTSTATS.TraitVal RuleOf(string id) => DUPLICANTSTATS.GOODTRAITS.Concat(DUPLICANTSTATS.BADTRAITS)
        .Concat(DUPLICANTSTATS.CONGENITALTRAITS).Concat(DUPLICANTSTATS.SPECIALTRAITS).Concat(DUPLICANTSTATS.GENESHUFFLERTRAITS)
        .Concat(DUPLICANTSTATS.BIONICBUGTRAITS).Concat(DUPLICANTSTATS.BIONICUPGRADETRAITS).FirstOrDefault(value => value.id == id);
}
