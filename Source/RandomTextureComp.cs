using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

public class RandomTextureCompProperties : CompProperties
{
    public bool presetManaged;

    public RandomTextureCompProperties()
    {
        compClass = typeof(RandomTextureComp);
    }
}

public class RandomTextureComp : ThingComp
{
    private string selectedSourceDefName;
    private string legacySelectedPath;

    public bool IsActive =>
        !(props is RandomTextureCompProperties properties && properties.presetManaged)
        || LillyRandomApparelMod.IsTargetAssignedToPreset(parent?.def);

    public ThingDef SelectedSourceDef
    {
        get
        {
            if (!IsActive)
                return null;

            EnsureSelection();
            return string.IsNullOrWhiteSpace(selectedSourceDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
        }
    }

    public string SelectedSourceDefName
    {
        get
        {
            EnsureSelection();
            return selectedSourceDefName;
        }
    }

    private void EnsureSelection()
    {
        if (!IsActive || !string.IsNullOrWhiteSpace(selectedSourceDefName))
            return;

        if (!string.IsNullOrWhiteSpace(legacySelectedPath))
        {
            ThingDef migrated = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(def =>
                def != parent?.def
                && def?.apparel != null
                && (def.apparel.wornGraphicPath == legacySelectedPath
                    || def.graphicData?.texPath == legacySelectedPath));
            if (migrated != null)
            {
                selectedSourceDefName = migrated.defName;
                legacySelectedPath = null;
                return;
            }
        }

        List<string> configuredNames = GetConfiguredSourceDefNames();
        if (configuredNames == null || configuredNames.Count == 0)
            return;

        List<ThingDef> available = configuredNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(IsCompatibleSourceForThisItem)
            .ToList();
        if (available.Count > 0)
            selectedSourceDefName = available.RandomElement().defName;
    }

    private List<string> GetConfiguredSourceDefNames()
    {
        bool managed = props is RandomTextureCompProperties properties && properties.presetManaged;
        return managed
            ? LillyRandomApparelMod.GetTexturePoolDefNamesForTarget(parent?.def)
            : LillyRandomApparelMod.GetActiveTexturePoolDefNames();
    }

    public bool TrySelectNewSource()
    {
        if (!IsActive)
            return false;

        List<ThingDef> candidates = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(IsCompatibleSourceForThisItem)
            .ToList();
        return TrySelectNewSource(candidates);
    }

    public bool TrySelectNewSource(List<ThingDef> candidates)
    {
        if (!IsActive || candidates == null || candidates.Count == 0)
            return false;

        List<ThingDef> alternatives = candidates
            .Where(IsCompatibleSourceForThisItem)
            .Where(def => !string.Equals(def.defName, selectedSourceDefName,
                StringComparison.Ordinal))
            .ToList();
        if (alternatives.Count == 0)
            return false;

        selectedSourceDefName = alternatives.RandomElement().defName;
        legacySelectedPath = null;
        return true;
    }

    private bool IsCompatibleSourceForThisItem(ThingDef def)
    {
        return def != null && def != parent?.def && IsCompatibleSource(def);
    }

    public static bool IsCompatibleSource(ThingDef def)
    {
        return def?.apparel != null
            && def.defName != "LillyClothes_RandomTextureApparel"
            && def.apparel.LastLayer?.defName != "Overhead"
            && !string.IsNullOrWhiteSpace(def.apparel.wornGraphicPath)
            && def.graphicData != null;
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        EnsureSelection();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref selectedSourceDefName, "lillyRandomTextureSourceDefName");
        Scribe_Values.Look(ref legacySelectedPath, "lillyRandomTexturePath");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            EnsureSelection();
    }
}

public class RandomTextureWeaponCompProperties : CompProperties
{
    public bool presetManaged;

    public RandomTextureWeaponCompProperties()
    {
        compClass = typeof(RandomTextureWeaponComp);
    }
}

public class RandomTextureWeaponComp : ThingComp
{
    private string selectedSourceDefName;

    public bool IsActive =>
        !(props is RandomTextureWeaponCompProperties properties && properties.presetManaged)
        || LillyRandomApparelMod.IsTargetAssignedToPreset(parent?.def);

    public ThingDef SelectedSourceDef
    {
        get
        {
            if (!IsActive)
                return null;

            EnsureSelection();
            return string.IsNullOrWhiteSpace(selectedSourceDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
        }
    }

    public string SelectedSourceDefName
    {
        get
        {
            EnsureSelection();
            return selectedSourceDefName;
        }
    }

    private void EnsureSelection()
    {
        if (!IsActive || !string.IsNullOrWhiteSpace(selectedSourceDefName))
            return;

        List<string> configuredNames = GetConfiguredSourceDefNames();
        if (configuredNames == null || configuredNames.Count == 0)
            return;

        List<ThingDef> available = configuredNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(IsCompatibleSourceForThisItem)
            .ToList();
        if (available.Count > 0)
            selectedSourceDefName = available.RandomElement().defName;
    }

    private List<string> GetConfiguredSourceDefNames()
    {
        bool managed = props is RandomTextureWeaponCompProperties properties && properties.presetManaged;
        return managed
            ? LillyRandomApparelMod.GetTexturePoolDefNamesForTarget(parent?.def)
            : LillyRandomApparelMod.GetActiveTexturePoolDefNames();
    }

    public bool TrySelectNewSource()
    {
        if (!IsActive)
            return false;

        List<ThingDef> candidates = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(IsCompatibleSourceForThisItem)
            .ToList();
        return TrySelectNewSource(candidates);
    }

    public bool TrySelectNewSource(List<ThingDef> candidates)
    {
        if (!IsActive || candidates == null || candidates.Count == 0)
            return false;

        List<ThingDef> alternatives = candidates
            .Where(IsCompatibleSourceForThisItem)
            .Where(def => !string.Equals(def.defName, selectedSourceDefName,
                StringComparison.Ordinal))
            .ToList();
        if (alternatives.Count == 0)
            return false;

        selectedSourceDefName = alternatives.RandomElement().defName;
        return true;
    }

    private bool IsCompatibleSourceForThisItem(ThingDef def)
    {
        return def != null && def != parent?.def && IsCompatibleSource(def);
    }

    public static bool IsCompatibleSource(ThingDef def)
    {
        return def?.IsWeapon == true
            && def.graphicData != null
            && !string.IsNullOrWhiteSpace(def.graphicData.texPath);
    }

    public override void PostPostMake()
    {
        base.PostPostMake();
        EnsureSelection();
    }

    public override void PostExposeData()
    {
        base.PostExposeData();
        Scribe_Values.Look(ref selectedSourceDefName, "lillyRandomWeaponTextureSourceDefName");
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            EnsureSelection();
    }
}
