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

public sealed class RandomApparelTexturePoolPreset : IExposable
{
    public string PresetId = string.Empty;
    public List<string> SourceDefNames = new();
    public bool Initialized;

    public RandomApparelTexturePoolPreset()
    {
    }

    public RandomApparelTexturePoolPreset(
        string presetId, IEnumerable<string> sourceDefNames, bool initialized)
    {
        PresetId = presetId ?? string.Empty;
        SourceDefNames = sourceDefNames?.ToList() ?? new List<string>();
        Initialized = initialized;
        EnsureDefaults();
    }

    public void EnsureDefaults()
    {
        PresetId ??= string.Empty;
        SourceDefNames ??= new List<string>();
        SourceDefNames = SourceDefNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    public void ExposeData()
    {
        Scribe_Values.Look(ref PresetId, "presetId", string.Empty);
        Scribe_Collections.Look(ref SourceDefNames, "sourceDefNames", LookMode.Value);
        Scribe_Values.Look(ref Initialized, "initialized", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            EnsureDefaults();
    }
}

public sealed class RandomApparelSettings : ModSettings
{
    // Legacy global pool fields are retained for one-time migration from older versions.
    public List<string> SourceDefNames = new();
    public bool SourceDefNamesInitialized;
    public List<RandomApparelTexturePoolPreset> TexturePoolPresets = new();
    public bool TexturePoolPresetMigrationCompleted;

    // Preserved only as a source for one-time migration from the pre-Framework stat window.
    public List<RandomApparelStatValueSetting> StatBaseSettings = new();
    public List<RandomApparelStatValueSetting> StatFactorSettings = new();
    public List<RandomApparelStatValueSetting> StatOffsetSettings = new();

    public EquipmentPresetLibrary FrameworkPresetLibrary = new();
    public bool FrameworkPresetMigrationCompleted;
    public bool FrameworkRecipeWorkbenchMigrationCompleted;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref SourceDefNames, "randomTextureSourceDefNames", LookMode.Value);
        Scribe_Values.Look(ref SourceDefNamesInitialized, "randomTextureSourceDefNamesInitialized", false);
        Scribe_Collections.Look(ref TexturePoolPresets, "randomTexturePoolPresets", LookMode.Deep);
        Scribe_Values.Look(ref TexturePoolPresetMigrationCompleted,
            "randomTexturePoolPresetMigrationCompleted", false);
        Scribe_Collections.Look(ref StatBaseSettings, "randomApparelStatBaseSettings", LookMode.Deep);
        Scribe_Collections.Look(ref StatFactorSettings, "randomApparelStatFactorSettings", LookMode.Deep);
        Scribe_Collections.Look(ref StatOffsetSettings, "randomApparelStatOffsetSettings", LookMode.Deep);
        Scribe_Deep.Look(ref FrameworkPresetLibrary, "frameworkPresetLibrary");
        Scribe_Values.Look(ref FrameworkPresetMigrationCompleted,
            "frameworkPresetMigrationCompleted", false);
        Scribe_Values.Look(ref FrameworkRecipeWorkbenchMigrationCompleted,
            "frameworkRecipeWorkbenchMigrationCompleted", false);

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

        TexturePoolPresets ??= new List<RandomApparelTexturePoolPreset>();
        TexturePoolPresets.RemoveAll(item => item == null);
        foreach (RandomApparelTexturePoolPreset item in TexturePoolPresets)
            item.EnsureDefaults();
        TexturePoolPresets = TexturePoolPresets
            .Where(item => !string.IsNullOrWhiteSpace(item.PresetId))
            .GroupBy(item => item.PresetId, StringComparer.Ordinal)
            .Select(group => group.Last())
            .ToList();

        if (DefDatabase<StatDef>.AllDefsListForReading.Count == 0)
            return;

        EnsureStatEntries(StatBaseSettings, 0f);
        EnsureStatEntries(StatFactorSettings, 1f);
        EnsureStatEntries(StatOffsetSettings, 0f);
    }

    public bool MigrateLegacyTexturePoolToDefaultPreset()
    {
        EnsureDefaults();
        if (TexturePoolPresetMigrationCompleted)
            return false;

        string defaultPresetId = FrameworkPresetLibrary.DefaultPresetId;
        bool hasDefaultPool = TexturePoolPresets.Any(item => item.PresetId == defaultPresetId);
        if (!hasDefaultPool && (SourceDefNamesInitialized || SourceDefNames.Count > 0))
        {
            TexturePoolPresets.Add(new RandomApparelTexturePoolPreset(
                defaultPresetId, SourceDefNames, SourceDefNamesInitialized));
        }

        TexturePoolPresetMigrationCompleted = true;
        return true;
    }

    /// <summary>
    /// The random apparel bench replaced the old shared Lilly-Clothes bench when the
    /// apparel feature was split into its own mod. Remap that legacy preset reference.
    /// Other user-selected worktables are preserved.
    /// </summary>
    public bool MigrateLegacyRecipeWorkbenchReferences()
    {
        if (FrameworkRecipeWorkbenchMigrationCompleted)
            return false;

        FrameworkPresetLibrary ??= new EquipmentPresetLibrary();
        FrameworkPresetLibrary.EnsureDefaults();
        const string oldWorkbench = "LillyClothes_TailoringBench";
        const string newWorkbench = "LillyRandomApparel_TailoringBench";
        bool changed = false;

        foreach (EquipmentPresetDefinition preset in FrameworkPresetLibrary.Presets
            ?? new List<EquipmentPresetDefinition>())
        {
            EquipmentSettingsProfile profile = preset?.Profile;
            if (profile == null)
                continue;

            profile.EnsureDefaults();
            List<string> names = profile.RecipeUserDefNames;
            for (int i = 0; i < names.Count; i++)
            {
                if (!string.Equals(names[i], oldWorkbench, StringComparison.Ordinal))
                    continue;

                names[i] = newWorkbench;
                changed = true;
            }

            var unique = new HashSet<string>(StringComparer.Ordinal);
            int removed = names.RemoveAll(name =>
                string.IsNullOrWhiteSpace(name) || !unique.Add(name));
            changed |= removed > 0;
        }

        FrameworkRecipeWorkbenchMigrationCompleted = true;
        return true;
    }

    public RandomApparelTexturePoolPreset GetActiveTexturePoolPreset()
    {
        FrameworkPresetLibrary.EnsureDefaults();
        return GetTexturePoolForPreset(FrameworkPresetLibrary.ActivePresetId);
    }

    public RandomApparelTexturePoolPreset GetTexturePoolForPreset(string presetId)
    {
        FrameworkPresetLibrary.EnsureDefaults();
        if (string.IsNullOrWhiteSpace(presetId))
            presetId = FrameworkPresetLibrary.ActivePresetId;

        TexturePoolPresets ??= new List<RandomApparelTexturePoolPreset>();
        RandomApparelTexturePoolPreset existing = TexturePoolPresets.FirstOrDefault(
            item => item != null && item.PresetId == presetId);
        if (existing != null)
            return existing;

        RandomApparelTexturePoolPreset defaultPool = TexturePoolPresets.FirstOrDefault(
            item => item != null && item.PresetId == FrameworkPresetLibrary.DefaultPresetId);
        IEnumerable<string> seedNames = defaultPool?.SourceDefNames ?? SourceDefNames;
        bool initialized = defaultPool?.Initialized ?? SourceDefNamesInitialized;
        var created = new RandomApparelTexturePoolPreset(presetId, seedNames, initialized);
        TexturePoolPresets.Add(created);
        return created;
    }

    public void SetTexturePoolForPreset(string presetId, IEnumerable<string> sourceDefNames)
    {
        RandomApparelTexturePoolPreset pool = GetTexturePoolForPreset(presetId);
        pool.SourceDefNames = (sourceDefNames ?? Enumerable.Empty<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        pool.Initialized = true;

        // Keep the legacy fields synchronized only for the default preset.
        if (pool.PresetId == FrameworkPresetLibrary.DefaultPresetId)
        {
            SourceDefNames = new List<string>(pool.SourceDefNames);
            SourceDefNamesInitialized = true;
        }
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
