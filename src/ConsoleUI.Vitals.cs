using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using Klei.AI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ConsoleUI
{
    private Transform duplicantVitals;
    private Transform vitalPair;
    private GameObject vitalSpacer;
    private float nextVitalsRefresh;
    private readonly List<System.Action> displayedVitals = new List<System.Action>();
    private readonly Dictionary<MinionIdentity, DuplicantOverrides> duplicantOverrides = new Dictionary<MinionIdentity, DuplicantOverrides>();
    private bool spendSkillPoints;

    private sealed class DuplicantOverrides
    {
        internal float? Health, Stress, Calories, Battery;
        internal AttributeModifier Morale;
        internal readonly Stack<SkillUnlockBatch> SkillUnlocks = new Stack<SkillUnlockBatch>();
    }

    private sealed class SkillUnlockBatch
    {
        internal readonly bool Granted;
        internal readonly List<string> Skills = new List<string>();

        internal SkillUnlockBatch(bool granted) => Granted = granted;
    }

    private void RebuildDuplicantVitals()
    {
        if (duplicantVitals == null) return;
        displayedVitals.Clear();
        vitalPair = null;
        vitalSpacer = null;
        UiControls.Clear(duplicantVitals);
        var minion = editedDuplicant;
        if (minion == null) return;

        duplicantOverrides.TryGetValue(minion, out var settings);
        if (settings == null) duplicantOverrides[minion] = settings = new DuplicantOverrides();
        var nameRow = UiKit.Column(duplicantVitals, "DuplicantName").transform;
        UiControls.Caption(nameRow, Get("terminal.name"));
        var nameInput = UiControls.Input(nameRow, Get("terminal.name"), minion.GetProperName(), _ => { });
        nameInput.onEndEdit.AddListener(value =>
        {
            string name = value.Trim();
            if (minion != editedDuplicant || minion == null) return;
            if (name.Length == 0 || name == minion.GetProperName())
            {
                nameInput.SetTextWithoutNotify(minion.GetProperName());
                return;
            }
            minion.SetName(name);
            RebuildDuplicantRoster();
        });

        var rescue = UiKit.Button(duplicantVitals, Get("terminal.rescue"), () => StartDuplicantRescue(minion));
        rescue.name = "RescueDuplicant";
        UiKit.Grow(rescue, 34f);

        var health = minion.GetComponent<Health>();
        if (health != null)
        {
            AddVital(Get("terminal.health"), () => health.hitPoints, value =>
            {
                float next = Mathf.Clamp(value, 1f, health.maxHitPoints);
                if (settings.Health.HasValue) settings.Health = next;
                SetAmount(health.GetAmountInstance, next);
            }, () => settings.Health, value => settings.Health = value, () => health.maxHitPoints);
        }
        AddAmountVital(Get("terminal.stress"), Db.Get().Amounts.Stress.Lookup(minion.gameObject),
            () => settings.Stress, value => settings.Stress = value, 1f);
        AddAmountVital(Get("terminal.fullness"), Db.Get().Amounts.Calories.Lookup(minion.gameObject),
            () => settings.Calories, value => settings.Calories = value, 1000f);
        var battery = Db.Get().Amounts.BionicInternalBattery.Lookup(minion.gameObject);
        if (battery != null)
            AddVital(Get("terminal.battery"), () => battery.value / 1000f, value =>
            {
                float next = Mathf.Clamp(value, 0f, battery.GetMax() / 1000f);
                if (settings.Battery.HasValue) settings.Battery = next;
                SetBattery(minion, battery, next * 1000f);
            }, () => settings.Battery, value => settings.Battery = value, () => battery.GetMax() / 1000f);
        var skills = minion.GetComponent<MinionResume>();
        if (skills != null)
        {
            AddVital(Get("terminal.skillPoints"), () => skills.AvailableSkillpoints, value =>
            {
                int spent = skills.TotalSkillPointsGained - skills.AvailableSkillpoints;
                skills.ForceSetSkillPoints(Mathf.Clamp(Mathf.RoundToInt(Mathf.Clamp(value, 0f, 1000f)) + spent, 0, 1000));
            });
        }
        var morale = Db.Get().Attributes.QualityOfLife.Lookup(minion.gameObject);
        if (morale != null)
        {
            AddVital(Get("terminal.morale"), morale.GetTotalValue, value =>
            {
                if (settings.Morale != null) morale.Remove(settings.Morale);
                float bonus = Mathf.Clamp(value, -100f, 1000f) - morale.GetTotalValue();
                settings.Morale = new AttributeModifier(morale.Id, bonus, "ONI Console+");
                morale.Add(settings.Morale);
            });
        }
        if (skills != null) BuildSkillUnlockControls(minion, skills, settings.SkillUnlocks);
        var sicknesses = minion.GetComponent<Modifiers>()?.sicknesses;
        if (sicknesses != null)
        {
            var action = UiKit.Button(duplicantVitals, Get("terminal.cure"), () =>
            {
                foreach (var sickness in sicknesses.ModifierList.ToList()) sicknesses.Cure(sickness.Sickness);
            });
            UiKit.Grow(action, 34f);
            var button = action.GetComponent<Button>();
            void ShowInfected() => UiKit.Enable(button, sicknesses.IsInfected());
            ShowInfected();
            displayedVitals.Add(ShowInfected);
        }
    }

    private void AddAmountVital(string label, AmountInstance amount, Func<float?> locked, System.Action<float?> setLock, float scale)
    {
        if (amount == null) return;
        AddVital(label, () => amount.value / scale, value =>
        {
            float next = Mathf.Clamp(value * scale, amount.GetMin(), amount.GetMax());
            if (locked().HasValue) setLock(next / scale);
            SetAmount(amount, next);
        }, locked, setLock, () => amount.GetMax() / scale);
    }

    // Two values share a row, so the page fits without much scrolling.
    private Transform VitalSlot(string name)
    {
        bool second = vitalSpacer != null;
        if (second)
        {
            UiKit.Discard(vitalSpacer);
            vitalSpacer = null;
        }
        else
        {
            vitalPair = UiKit.Row(duplicantVitals, 70f, 14f).transform;
            vitalPair.name = "VitalPair";
        }
        var slot = UiKit.Column(vitalPair, name, 4f);
        // Without this the slot asks for its contents' minimum width and the halves come out uneven.
        UiKit.Grow(slot, 70f).minWidth = 0f;
        // Keeps the first value to its half of the row until a second one arrives.
        if (!second) UiKit.Grow(vitalSpacer = UiKit.Node("Spacer", vitalPair), 70f);
        return slot.transform;
    }

    private void AddVital(string title, Func<float> read, System.Action<float> write,
        Func<float?> locked = null, System.Action<float?> setLock = null, Func<float> max = null)
    {
        var group = VitalSlot("Vital:" + title);
        var label = UiControls.Caption(group, title);
        label.fontStyle = FontStyles.Bold;
        UiKit.Grow(label.gameObject, 26f);
        var row = UiKit.Row(group, 36f, 6f).transform;
        row.name = "Controls";
        var input = UiControls.Input(row, title, FormatValue(read()), _ => { });
        input.name = "Value";
        input.characterLimit = 12;
        UiKit.Fixed(input.gameObject, 148f, 34f);
        input.onEndEdit.AddListener(text =>
        {
            if (float.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float value) &&
                !float.IsNaN(value) && !float.IsInfinity(value) && FormatValue(read()) != text)
                write(value);
            input.SetTextWithoutNotify(FormatValue(read()));
        });
        var limit = UiControls.Caption(row, "");
        UiKit.Fixed(limit.gameObject, max != null ? 86f : 0f, 34f);
        displayedVitals.Add(() =>
        {
            if (!input.isFocused) input.SetTextWithoutNotify(FormatValue(read()));
            if (max != null) limit.text = "/ " + FormatValue(max());
        });
        if (setLock != null)
        {
            var toggle = UiKit.Button(row, "", () => { });
            toggle.name = "Lock";
            UiKit.Fixed(toggle, 106f, 34f);
            void UpdateLock()
            {
                UiKit.LabelOf(toggle).text = Get(locked().HasValue ? "terminal.locked" : "terminal.lock");
                UiKit.Mark(toggle, locked().HasValue);
            }
            toggle.GetComponent<Button>().onClick.AddListener(() =>
            {
                setLock(locked().HasValue ? null : read());
                UpdateLock();
            });
            UpdateLock();
        }
    }

    private void BuildSkillUnlockControls(MinionIdentity minion, MinionResume resume, Stack<SkillUnlockBatch> history)
    {
        var heading = UiControls.Caption(duplicantVitals, Get("terminal.skillsMode"));
        heading.fontStyle = FontStyles.Bold;
        var row = UiKit.Row(duplicantVitals, 34f, 6f).transform;
        row.name = "SkillsUnlockModes";
        var grant = UiKit.Button(row, Get("terminal.skillsGrantMode"), () => { });
        var points = UiKit.Button(row, Get("terminal.skillsPointMode"), () => { });
        var actions = UiKit.Row(duplicantVitals, 34f, 6f).transform;
        var unlock = UiKit.Button(actions, "", () => { });
        var undo = UiKit.Button(actions, Get("terminal.undoSkills"), () => { });
        grant.name = "SkillsGrantMode";
        points.name = "SkillsPointMode";
        unlock.name = "UnlockDuplicantSkills";
        undo.name = "UndoDuplicantSkills";
        foreach (var control in new[] { grant, points, unlock, undo }) UiKit.Grow(control, 34f);
        var undoButton = undo.GetComponent<Button>();

        void RefreshControls()
        {
            UiKit.Mark(grant, !spendSkillPoints);
            UiKit.Mark(points, spendSkillPoints);
            UiKit.LabelOf(unlock).text = Get(spendSkillPoints ? "terminal.unlockSkillsWithPoints" : "terminal.unlockSkills");
            UiKit.Enable(undoButton, history.Count > 0);
        }

        grant.GetComponent<Button>().onClick.AddListener(() => { spendSkillPoints = false; RefreshControls(); });
        points.GetComponent<Button>().onClick.AddListener(() => { spendSkillPoints = true; RefreshControls(); });
        unlock.GetComponent<Button>().onClick.AddListener(() =>
        {
            if (minion == null || !minion.isActiveAndEnabled || minion != editedDuplicant) return;
            if (spendSkillPoints && resume.AvailableSkillpoints <= 0)
            {
                SetHint(Get("terminal.noSkillPoints"));
                return;
            }
            var batch = UnlockDuplicantSkills(minion, resume, !spendSkillPoints);
            if (batch.Skills.Count > 0) history.Push(batch);
            SetHint(Get(batch.Granted ? "terminal.skillsUnlocked" : "terminal.skillsBought", batch.Skills.Count));
            RefreshControls();
        });
        undoButton.onClick.AddListener(() =>
        {
            if (minion == null || !minion.isActiveAndEnabled || minion != editedDuplicant || history.Count == 0) return;
            var batch = history.Peek();
            int removed = UndoSkillUnlocks(resume, batch, out int kept);
            history.Pop();
            SetHint(kept == 0 ? Get("terminal.skillsUndone", removed) : Get("terminal.skillsUndoPartial", removed, kept));
            RefreshControls();
        });
        RefreshControls();
    }

    private static SkillUnlockBatch UnlockDuplicantSkills(MinionIdentity minion, MinionResume resume, bool grant)
    {
        var batch = new SkillUnlockBatch(grant);
        var model = minion.model;
        var candidates = Db.Get().Skills.resources.Where(skill => !skill.deprecated &&
            Game.IsCorrectDlcActiveForCurrentSave(skill) && new Tag(skill.requiredDuplicantModel) == model &&
            !resume.HasMasteredSkill(skill.Id) && !resume.HasBeenGrantedSkill(skill.Id) &&
            (grant || resume.IsAbleToLearnSkill(skill.Id))).OrderBy(skill => skill.tier).ToList();
        while (candidates.Count > 0)
        {
            var ready = candidates.Where(skill => skill.priorSkills.All(resume.HasMasteredSkill)).ToArray();
            if (ready.Length == 0) break;
            foreach (var skill in ready)
            {
                if (grant) resume.GrantSkill(skill.Id);
                else
                {
                    if (!resume.HasSkillPointsRequiredForSkill(skill)) return batch;
                    resume.MasterSkill(skill.Id);
                }
                candidates.Remove(skill);
                if (resume.HasMasteredSkill(skill.Id)) batch.Skills.Add(skill.Id);
            }
        }
        return batch;
    }

    private static int UndoSkillUnlocks(MinionResume resume, SkillUnlockBatch batch, out int kept)
    {
        int removed = 0;
        kept = 0;
        // Reverse acquisition removes dependents before prerequisites. A skill learned elsewhere can keep a prerequisite in use.
        var skills = Db.Get().Skills.resources;
        for (int i = batch.Skills.Count - 1; i >= 0; i--)
        {
            string id = batch.Skills[i];
            if (!resume.HasMasteredSkill(id)) continue;
            if (resume.HasBeenGrantedSkill(id) != batch.Granted ||
                skills.Any(skill => resume.HasMasteredSkill(skill.Id) && skill.priorSkills.Contains(id)))
            {
                kept++;
                continue;
            }
            if (batch.Granted) resume.UngrantSkill(id);
            else resume.UnmasterSkill(id);
            if (resume.HasMasteredSkill(id)) kept++;
            else removed++;
        }
        return removed;
    }

    private static void SetBattery(MinionIdentity minion, AmountInstance battery, float joules)
    {
        float target = Mathf.Clamp(joules, 0f, battery.GetMax());
        if (minion.gameObject.GetSMI<BionicBatteryMonitor.Instance>() is BionicBatteryMonitor.Instance monitor)
        {
            float delta = target - monitor.CurrentCharge;
            if (delta > .01f) monitor.DebugAddCharge(delta);
            else if (delta < -.01f) monitor.ConsumePower(-delta);
        }
    }

    private static string FormatValue(float value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static void SetAmount(AmountInstance amount, float value)
    {
        float previous = amount.value;
        amount.SetValue(value);
        if (!Mathf.Approximately(amount.value, previous)) amount.Publish(amount.value - previous, previous);
    }

    private void UpdateDuplicantValues()
    {
        if (Game.Instance == null || Time.unscaledTime < nextVitalsRefresh) return;
        nextVitalsRefresh = Time.unscaledTime + .25f;
        if (!Game.Instance.IsLoading()) GodMode.RefreshLiving();
        foreach (var pair in duplicantOverrides)
        {
            var minion = pair.Key;
            if (minion == null || !minion.isActiveAndEnabled) continue;
            var settings = pair.Value;
            if (settings.Health.HasValue && !GodMode.Protects(minion.gameObject) && minion.TryGetComponent<Health>(out var health) && health.hitPoints > 0f)
                SetAmount(health.GetAmountInstance, Mathf.Clamp(settings.Health.Value, 1f, health.maxHitPoints));
            if (settings.Stress.HasValue && Db.Get().Amounts.Stress.Lookup(minion.gameObject) is AmountInstance stress)
                SetAmount(stress, settings.Stress.Value);
            if (settings.Calories.HasValue && Db.Get().Amounts.Calories.Lookup(minion.gameObject) is AmountInstance calories)
                SetAmount(calories, settings.Calories.Value * 1000f);
            if (settings.Battery.HasValue && Db.Get().Amounts.BionicInternalBattery.Lookup(minion.gameObject) is AmountInstance battery)
                SetBattery(minion, battery, settings.Battery.Value * 1000f);
        }
        if (editedDuplicant != null && panel != null && panel.activeInHierarchy && tabs != null && tabs.Current == DuplicantsTab)
            foreach (var refresh in displayedVitals) refresh();
    }

    private void ClearDuplicantOverrides()
    {
        foreach (var pair in duplicantOverrides)
        {
            if (pair.Key != null && pair.Value.Morale != null)
                Db.Get().Attributes.QualityOfLife.Lookup(pair.Key.gameObject)?.Remove(pair.Value.Morale);
        }
        duplicantOverrides.Clear();
    }

    internal static bool HealthLocked(Health health)
    {
        if (Active == null || !health.TryGetComponent<MinionIdentity>(out var minion)) return false;
        return !health.IsDefeated() && Active.duplicantOverrides.TryGetValue(minion, out var settings) && settings.Health.HasValue;
    }
}

[HarmonyPatch(typeof(Health), nameof(Health.Damage))]
internal static class DuplicantHealthLock
{
    private static bool Prefix(Health __instance, float amount) => amount <= 0f || !ConsoleUI.HealthLocked(__instance);
}

[HarmonyPatch(typeof(Health), nameof(Health.OnHealthChanged))]
internal static class DuplicantHealthAmountLock
{
    private static void Prefix(Health __instance, float delta)
    {
        if (delta < 0f && ConsoleUI.HealthLocked(__instance))
            __instance.hitPoints = Mathf.Min(__instance.hitPoints - delta, __instance.maxHitPoints);
    }
}
