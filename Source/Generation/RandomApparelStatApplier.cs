using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomApparelStatApplier
{
    private static readonly Dictionary<ThingDef, OriginalStats> OriginalByDef = new();

    public static void ApplyCurrentSettings()
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        ThingDef apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(
            "LillyClothes_RandomTextureApparel");
        if (settings == null || apparelDef == null
            || !string.Equals(apparelDef.modContentPack?.PackageId,
                LillyRandomApparelMod.PackageId, StringComparison.OrdinalIgnoreCase))
            return;
        Apply(apparelDef, settings);
    }

    private static void Apply(ThingDef def, RandomApparelSettings settings)
    {
        if (!OriginalByDef.TryGetValue(def, out OriginalStats original))
        {
            original = new OriginalStats(def);
            OriginalByDef.Add(def, original);
        }

        def.statBases = Clone(original.StatBases);
        def.equippedStatOffsets = Clone(original.EquippedStatOffsets);
        ApplyStatList(def.statBases, settings.StatBaseSettings);
        ApplyStatList(def.equippedStatOffsets, settings.StatOffsetSettings);

        def.modExtensions ??= new List<DefModExtension>();
        def.modExtensions.RemoveAll(extension => extension is RandomApparelStatFactorsExtension);
        List<StatModifier> factors = (settings.StatFactorSettings
            ?? new List<RandomApparelStatValueSetting>())
            .Where(entry => entry != null && entry.Enabled)
            .Select(entry => new StatModifier
            {
                stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName),
                value = entry.Value
            })
            .Where(modifier => modifier.stat != null)
            .ToList();

        if (factors.Count > 0)
            def.modExtensions.Add(new RandomApparelStatFactorsExtension { statFactors = factors });
        def.ClearCachedData();
    }

    private static void ApplyStatList(
        List<StatModifier> target,
        IEnumerable<RandomApparelStatValueSetting> entries)
    {
        target ??= new List<StatModifier>();
        foreach (RandomApparelStatValueSetting entry in entries
            ?? Enumerable.Empty<RandomApparelStatValueSetting>())
        {
            if (entry == null || !entry.Enabled || string.IsNullOrWhiteSpace(entry.StatDefName))
                continue;
            StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
            if (stat == null)
                continue;
            StatModifier current = target.FirstOrDefault(modifier => modifier?.stat == stat);
            if (current != null)
                current.value = entry.Value;
            else
                target.Add(new StatModifier { stat = stat, value = entry.Value });
        }
    }

    private static List<StatModifier> Clone(List<StatModifier> source)
    {
        return (source ?? new List<StatModifier>())
            .Select(modifier => modifier == null ? null
                : new StatModifier { stat = modifier.stat, value = modifier.value })
            .ToList();
    }

    private sealed class OriginalStats
    {
        public readonly List<StatModifier> StatBases;
        public readonly List<StatModifier> EquippedStatOffsets;

        public OriginalStats(ThingDef def)
        {
            StatBases = Clone(def.statBases);
            EquippedStatOffsets = Clone(def.equippedStatOffsets);
        }
    }
}
