using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Settings;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

public sealed class RandomApparelStatValueSetting : IExposable
{
    public string StatDefName;
    public bool Enabled;
    public float Value;

    public RandomApparelStatValueSetting()
    {
    }

    public RandomApparelStatValueSetting(string statDefName, float value)
    {
        StatDefName = statDefName;
        Value = value;
        Enabled = false;
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref StatDefName, "statDefName");
        Scribe_Values.Look(ref Enabled, "enabled", false);
        Scribe_Values.Look(ref Value, "value", 0f);
    }
}

public sealed class RandomApparelSettings : ModSettings
{
    public List<string> SourceDefNames = new();
    public bool SourceDefNamesInitialized;

    // Preserved only as a source for one-time migration from the pre-Framework stat window.
    public List<RandomApparelStatValueSetting> StatBaseSettings = new();
    public List<RandomApparelStatValueSetting> StatFactorSettings = new();
    public List<RandomApparelStatValueSetting> StatOffsetSettings = new();

    public EquipmentPresetLibrary FrameworkPresetLibrary = new();
    public bool FrameworkPresetMigrationCompleted;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref SourceDefNames, "randomTextureSourceDefNames", LookMode.Value);
        Scribe_Values.Look(ref SourceDefNamesInitialized, "randomTextureSourceDefNamesInitialized", false);
        Scribe_Collections.Look(ref StatBaseSettings, "randomApparelStatBaseSettings", LookMode.Deep);
        Scribe_Collections.Look(ref StatFactorSettings, "randomApparelStatFactorSettings", LookMode.Deep);
        Scribe_Collections.Look(ref StatOffsetSettings, "randomApparelStatOffsetSettings", LookMode.Deep);
        Scribe_Deep.Look(ref FrameworkPresetLibrary, "frameworkPresetLibrary");
        Scribe_Values.Look(ref FrameworkPresetMigrationCompleted,
            "frameworkPresetMigrationCompleted", false);

        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            EnsureDefaults();
    }

    public void EnsureDefaults()
    {
        SourceDefNames ??= new List<string>();
        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        SourceDefNames = SourceDefNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Where(seenNames.Add)
            .ToList();

        StatBaseSettings ??= new List<RandomApparelStatValueSetting>();
        StatFactorSettings ??= new List<RandomApparelStatValueSetting>();
        StatOffsetSettings ??= new List<RandomApparelStatValueSetting>();

        FrameworkPresetLibrary ??= new EquipmentPresetLibrary();
        FrameworkPresetLibrary.EnsureDefaults();

        if (DefDatabase<StatDef>.AllDefsListForReading.Count == 0)
            return;

        EnsureStatEntries(StatBaseSettings, 0f);
        EnsureStatEntries(StatFactorSettings, 1f);
        EnsureStatEntries(StatOffsetSettings, 0f);
    }

    private static void EnsureStatEntries(
        List<RandomApparelStatValueSetting> entries, float defaultValue)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        entries.RemoveAll(entry => entry == null
            || string.IsNullOrWhiteSpace(entry.StatDefName)
            || !seen.Add(entry.StatDefName));

        foreach (StatDef stat in DefDatabase<StatDef>.AllDefsListForReading)
        {
            if (stat != null && seen.Add(stat.defName))
                entries.Add(new RandomApparelStatValueSetting(stat.defName, defaultValue));
        }

        entries.Sort((left, right) =>
        {
            StatDef leftDef = DefDatabase<StatDef>.GetNamedSilentFail(left.StatDefName);
            StatDef rightDef = DefDatabase<StatDef>.GetNamedSilentFail(right.StatDefName);
            int compare = string.Compare(
                leftDef?.label ?? left.StatDefName,
                rightDef?.label ?? right.StatDefName,
                StringComparison.OrdinalIgnoreCase);
            return compare != 0 ? compare
                : string.Compare(left.StatDefName, right.StatDefName, StringComparison.Ordinal);
        });
    }
}
