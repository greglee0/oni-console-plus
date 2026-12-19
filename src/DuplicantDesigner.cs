using System;
using System.Collections.Generic;
using System.Linq;
using Klei.AI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Chooses a duplicant's looks, interests and traits. Used at the start of a colony, in the
// printing pod, and by the generator.
internal static class DuplicantDesigner
{
    internal static void Open(Transform parent, DuplicantDesign design, System.Action<DuplicantDesign> use)
    {
        var dialog = Dialog.Open(parent, "DuplicantDesigner", Texts.Get("design.title"), new Vector2(1080f, 700f));
        var people = ConsoleUI.Pane(dialog.Body, "DesignPeople", 0f, .40f, 0f, 5f);
        var details = ConsoleUI.Pane(dialog.Body, "DesignDetails", .40f, 1f, 5f, 0f);
        string query = "";
        var marks = new List<System.Action>();
        Transform tiles = null, list = null;

        var search = UiControls.Input(people, Texts.Get("design.search"), "", text => { query = text; FillPeople(); });
        UiKit.FromTop(search.gameObject, 8f, 36f, 8f, 8f);
        var grid = ConsoleUI.ScrollArea(people, "PeopleScroll", 8f, 8f, 8f, 52f);
        tiles = UiControls.Flow(grid, "People");
        var flow = tiles.GetComponent<FlowLayout>();
        (flow.RowHeight, flow.Gap) = (96f, 6f);
        list = ConsoleUI.ScrollArea(details, "DetailsScroll", 8f, 8f, 8f, 8f);
        FillPeople();
        FillDetails();
        dialog.AddButton("DesignRandom", Texts.Get("design.random"), () =>
        {
            design = DuplicantDesign.Random(design.Person.model);
            FillPeople();
            FillDetails();
            dialog.Report(null);
        });
        dialog.AddButton("DesignCancel", Texts.Get("design.cancel"), Dialog.Close);
        dialog.AddButton("DesignUse", Texts.Get("design.use"), () =>
        {
            Dialog.Close();
            try { use(design); }
            catch (Exception error) { ErrorGuard.Log("use designed duplicant", error); }
        }, primary: true);

        void FillPeople()
        {
            UiControls.Clear(tiles);
            foreach (var person in Db.Get().Personalities.GetAll(onlyEnabledMinions: true, onlyStartingMinions: false)
                .Where(person => ItemCatalog.Matches(person.Name, person.Id, query)).OrderBy(person => person.Name, StringComparer.CurrentCultureIgnoreCase))
            {
                var tile = UiKit.Clickable("Person:" + person.Id, tiles, () =>
                {
                    design.Become(person);
                    FillPeople();
                    FillDetails();
                });
                UiKit.Fixed(tile, 92f, 96f);
                UiKit.Mark(tile, person == design.Person);
                var sprite = person.GetMiniIcon() ?? BaseMinionConfig.GetSpriteForMinionModel(person.model);
                UiKit.Inset(UiKit.Icon(tile.transform, "Face", new Tuple<Sprite, Color>(sprite, Color.white)).gameObject, 8f, 24f, 8f, 4f);
                UiKit.Shrink(UiKit.Text(tile.transform, person.Name, 14f, UiTheme.Ink, TextAlignmentOptions.Center, 3f, 3f, 3f, 70f), 9f);
                HoverCard.Attach(tile, person.Name, person.description);
            }
        }

        void FillDetails()
        {
            marks.Clear();
            UiControls.Clear(list);
            var name = UiKit.Row(list, 36f, 8f).transform;
            var caption = UiControls.Caption(name, Texts.Get("terminal.name"));
            UiKit.Fixed(caption.gameObject, 90f, 36f);
            UiControls.Input(name, Texts.Get("terminal.name"), design.Name, text => design.Name = string.IsNullOrWhiteSpace(text) ? design.Person.Name : text.Trim()).name = "DesignName";
            if (!design.IsBionic)
            {
                ConsoleUI.SectionTitle(list, Texts.Get("design.interests", DuplicantDesign.MaxInterests));
                var interests = UiControls.Flow(list, "Interests");
                foreach (var group in DuplicantDesign.AllInterests())
                {
                    var chip = Chip(interests, group.Name, () => design.Interests.Contains(group), () =>
                    {
                        var removed = new List<string>();
                        if (!design.Toggle(group, removed)) dialog.Report(Texts.Get("design.interestLimit", DuplicantDesign.MaxInterests));
                        else ReportRemoved(removed);
                    });
                    chip.name = "Interest:" + group.Id;
                    string attributes = string.Join(", ", group.relevantAttributes.Select(attribute => attribute.Name));
                    HoverCard.Attach(chip, group.Name, attributes.Length == 0 ? null : Texts.Get("design.raises", attributes));
                }
            }
            TraitChoices(Texts.Get("design.good"), true);
            // Bionics have no interests to spend the points on.
            TraitChoices(Texts.Get("design.bad") + (design.IsBionic ? "" : " · " + Texts.Get("design.badPoints")), false);
            if (design.IsBionic) return;
            Reactions("design.stress", true, () => design.Stress, trait => design.Stress = trait);
            Reactions("design.joy", false, () => design.Joy, trait => design.Joy = trait);
        }

        void TraitChoices(string title, bool positive)
        {
            ConsoleUI.SectionTitle(list, title);
            var area = UiControls.Flow(list, positive ? "GoodTraits" : "BadTraits");
            // Keep traits the duplicant already has, even ones the game does not hand out itself.
            foreach (var trait in design.Choices(positive).Union(design.Traits.Where(trait => trait.PositiveTrait == positive)).OrderBy(DuplicantDesign.NameOf))
            {
                var chip = Chip(area, DuplicantDesign.NameOf(trait), () => design.Traits.Contains(trait), () => ReportRemoved(design.Toggle(trait)));
                chip.name = "Trait:" + trait.Id;
                UiKit.LabelOf(chip).color = positive ? UiTheme.Positive : UiTheme.Negative;
                HoverCard.Attach(chip, DuplicantDesign.NameOf(trait), trait.GetTooltip());
            }
        }

        void Reactions(string title, bool stress, Func<Trait> chosen, System.Action<Trait> choose)
        {
            ConsoleUI.SectionTitle(list, Texts.Get(title));
            var area = UiControls.Flow(list, title);
            foreach (var trait in DuplicantDesign.Reactions(stress).Union(new[] { chosen() }.Where(trait => trait != null)))
            {
                var chip = Chip(area, DuplicantDesign.NameOf(trait), () => chosen() == trait, () => choose(trait));
                chip.name = "Reaction:" + trait.Id;
                HoverCard.Attach(chip, DuplicantDesign.NameOf(trait), trait.GetTooltip());
            }
        }

        GameObject Chip(Transform area, string text, Func<bool> on, System.Action flip)
        {
            GameObject chip = null;
            chip = UiControls.FlowChip(area, text, () =>
            {
                dialog.Report(null);
                flip();
                foreach (var mark in marks) mark();
            }, on());
            marks.Add(() => UiKit.Mark(chip, on()));
            return chip;
        }

        void ReportRemoved(List<string> removed)
        {
            if (removed.Count > 0) dialog.Report(Texts.Get("design.removed", string.Join(" / ", removed)));
        }
    }
}
