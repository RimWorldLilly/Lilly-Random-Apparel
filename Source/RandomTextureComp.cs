using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTexturePostLoadValidationQueue
{
    private static readonly object Sync = new();
    private static readonly HashSet<RandomTextureComp> PendingApparel = new();
    private static readonly HashSet<RandomTextureWeaponComp> PendingWeapons = new();
    private static bool callbackScheduled;

    public static void Enqueue(RandomTextureComp comp)
    {
        if (comp == null) return;

        bool scheduleCallback;
        lock (Sync)
        {
            PendingApparel.Add(comp);
            scheduleCallback = !callbackScheduled;
            callbackScheduled = true;
        }

        if (scheduleCallback)
            LongEventHandler.ExecuteWhenFinished(ValidatePending);
    }

    public static void Enqueue(RandomTextureWeaponComp comp)
    {
        if (comp == null) return;

        bool scheduleCallback;
        lock (Sync)
        {
            PendingWeapons.Add(comp);
            scheduleCallback = !callbackScheduled;
            callbackScheduled = true;
        }

        if (scheduleCallback)
            LongEventHandler.ExecuteWhenFinished(ValidatePending);
    }

    private static void ValidatePending()
    {
        while (true)
        {
            RandomTextureComp[] apparel;
            RandomTextureWeaponComp[] weapons;

            lock (Sync)
            {
                if (PendingApparel.Count == 0 && PendingWeapons.Count == 0)
                {
                    callbackScheduled = false;
                    return;
                }

                apparel = PendingApparel.ToArray();
                weapons = PendingWeapons.ToArray();
                PendingApparel.Clear();
                PendingWeapons.Clear();
            }

            foreach (RandomTextureComp comp in apparel)
            {
                if (comp != null)
                    ValidateSafely(comp.parent, comp.ValidatePostLoadSelection, "apparel");
            }

            foreach (RandomTextureWeaponComp comp in weapons)
            {
                if (comp != null)
                    ValidateSafely(comp.parent, comp.ValidatePostLoadSelection, "weapon");
            }
        }
    }

    private static void ValidateSafely(Thing parent, Action validate, string componentType)
    {
        if (parent == null || parent.Destroyed || validate == null)
            return;

        try
        {
            validate();
        }
        catch (Exception exception)
        {
            Log.Warning(
                "[Lilly Random Apparel] Could not validate a loaded " + componentType
                + " texture selection. thingId=" + parent.thingIDNumber
                + " thingDef=" + parent.def?.defName
                + " error=" + exception.GetType().Name + ": " + exception.Message);
        }
    }
}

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
    private bool selectionValidated;
    private string validatedBodyTypeName;

    public bool IsActive =>
        !(props is RandomTextureCompProperties properties && properties.presetManaged)
        || LillyRandomApparelMod.IsTargetAssignedToPreset(parent?.def);

    public ThingDef SelectedSourceDef => GetSelectedSourceDef(null);

    public string SelectedSourceDefName => selectedSourceDefName;

    internal ThingDef GetSelectedSourceDef(BodyTypeDef bodyType)
    {
        if (!IsActive)
            return null;

        EnsureSelection(bodyType);
        return string.IsNullOrWhiteSpace(selectedSourceDefName)
            ? null
            : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
    }

    private void EnsureSelection(BodyTypeDef bodyType = null)
    {
        if (!IsActive)
            return;

        string requestedBodyTypeName = bodyType?.defName;
        if (selectionValidated
            && string.Equals(validatedBodyTypeName, requestedBodyTypeName, StringComparison.Ordinal))
            return;

        selectionValidated = true;
        validatedBodyTypeName = requestedBodyTypeName;

        string previousName = selectedSourceDefName;
        ThingDef current = string.IsNullOrWhiteSpace(selectedSourceDefName)
            ? null
            : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
        if (IsUsableSourceForThisItem(current, bodyType))
            return;

        // Preserve legacy-path migration, but only to a Def with real texture assets
        // for the requested body type (or at least one usable body type when unspecified).
        if (!string.IsNullOrWhiteSpace(legacySelectedPath))
        {
            ThingDef migrated = DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(def =>
                def != parent?.def && def?.apparel != null
                && (def.apparel.wornGraphicPath == legacySelectedPath
                    || def.graphicData?.texPath == legacySelectedPath)
                && IsUsableSourceForThisItem(def, bodyType));
            if (migrated != null)
            {
                selectedSourceDefName = migrated.defName;
                legacySelectedPath = null;
                LogSourceReplacement(previousName, selectedSourceDefName);
                return;
            }
        }

        List<ThingDef> available = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(def => IsUsableSourceForThisItem(def, bodyType))
            .ToList();

        if (available.Count > 0)
        {
            selectedSourceDefName = available.RandomElement().defName;
            legacySelectedPath = null;
            LogSourceReplacement(previousName, selectedSourceDefName);
            return;
        }

        // Do not keep a missing Def/path assigned. Render patches will leave the
        // target apparel's own graphic in place when no replacement is available.
        selectedSourceDefName = null;
        legacySelectedPath = null;
        if (!string.IsNullOrWhiteSpace(previousName) && parent is Apparel apparel)
        {
            RandomTextureRenderDiagnostics.LogOnce(
                "SOURCE_UNAVAILABLE", apparel, previousName, null,
                requestedBodyTypeName,
                "The saved source Def or its texture assets are unavailable for this body type and no usable replacement exists in the configured texture pool.");
        }
    }

    private void LogSourceReplacement(string previousName, string replacementName)
    {
        if (string.IsNullOrWhiteSpace(previousName)
            || string.Equals(previousName, replacementName, StringComparison.Ordinal)
            || parent is not Apparel apparel) return;

        RandomTextureRenderDiagnostics.LogOnce(
            "SOURCE_REPLACED", apparel, previousName, replacementName, null,
            "The saved source Def or its texture assets were unavailable; a usable source from the configured texture pool was selected and saved.");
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
        if (!IsActive) return false;
        string previousName = selectedSourceDefName;
        EnsureSelection();
        bool repaired = !string.Equals(previousName, selectedSourceDefName, StringComparison.Ordinal);

        List<ThingDef> candidates = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(def => IsUsableSourceForThisItem(def))
            .ToList();
        return TrySelectNewSource(candidates, repaired);
    }

    public bool TrySelectNewSource(List<ThingDef> candidates) =>
        TrySelectNewSource(candidates, false);

    private bool TrySelectNewSource(List<ThingDef> candidates, bool repaired)
    {
        if (!IsActive || candidates == null || candidates.Count == 0) return repaired;

        List<ThingDef> alternatives = candidates
            .Where(def => IsUsableSourceForThisItem(def))
            .Where(def => !string.Equals(def.defName, selectedSourceDefName, StringComparison.Ordinal))
            .ToList();
        if (alternatives.Count == 0) return repaired;

        selectedSourceDefName = alternatives.RandomElement().defName;
        legacySelectedPath = null;
        selectionValidated = false;
        validatedBodyTypeName = null;
        return true;
    }

    private bool IsUsableSourceForThisItem(ThingDef def, BodyTypeDef bodyType = null) =>
        def != null && def != parent?.def
        && (bodyType == null
            ? IsUsableSource(def)
            : IsCompatibleSource(def)
                && RandomTextureGraphicUtility.HasUsableApparelTextures(def, bodyType));

    public static bool IsCompatibleSource(ThingDef def) =>
        def?.apparel != null
        && def.defName != "LillyClothes_RandomTextureApparel"
        && def.apparel.LastLayer?.defName != "Overhead"
        && !string.IsNullOrWhiteSpace(def.apparel.wornGraphicPath)
        && def.graphicData != null;

    public static bool IsUsableSource(ThingDef def) =>
        IsCompatibleSource(def) && RandomTextureGraphicUtility.HasUsableApparelTextures(def);

    internal void ValidatePostLoadSelection()
    {
        try
        {
            EnsureSelection();
        }
        catch
        {
            selectionValidated = false;
            validatedBodyTypeName = null;
            throw;
        }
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
        {
            selectionValidated = false;
            validatedBodyTypeName = null;
            RandomTexturePostLoadValidationQueue.Enqueue(this);
        }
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
    private bool selectionValidated;

    public bool IsActive =>
        !(props is RandomTextureWeaponCompProperties properties && properties.presetManaged)
        || LillyRandomApparelMod.IsTargetAssignedToPreset(parent?.def);

    public ThingDef SelectedSourceDef
    {
        get
        {
            if (!IsActive) return null;
            EnsureSelection();
            return string.IsNullOrWhiteSpace(selectedSourceDefName)
                ? null
                : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
        }
    }

    public string SelectedSourceDefName
    {
        get { EnsureSelection(); return selectedSourceDefName; }
    }

    private void EnsureSelection()
    {
        if (!IsActive || selectionValidated) return;
        selectionValidated = true;

        ThingDef current = string.IsNullOrWhiteSpace(selectedSourceDefName)
            ? null
            : DefDatabase<ThingDef>.GetNamedSilentFail(selectedSourceDefName);
        if (IsUsableSourceForThisItem(current)) return;

        string previousName = selectedSourceDefName;
        List<ThingDef> available = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(def => IsUsableSourceForThisItem(def))
            .ToList();

        selectedSourceDefName = available.Count > 0
            ? available.RandomElement().defName
            : null;

        if (!string.IsNullOrWhiteSpace(previousName)
            && !string.IsNullOrWhiteSpace(selectedSourceDefName)
            && !string.Equals(previousName, selectedSourceDefName, StringComparison.Ordinal))
        {
            Log.Message(
                "[Lilly Random Apparel][TextureTrace] WEAPON_SOURCE_REPLACED"
                + " itemId=" + parent?.thingIDNumber
                + " itemDef=" + parent?.def?.defName
                + " previousSource=" + previousName
                + " replacementSource=" + selectedSourceDefName);
        }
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
        if (!IsActive) return false;
        string previousName = selectedSourceDefName;
        EnsureSelection();
        bool repaired = !string.Equals(previousName, selectedSourceDefName, StringComparison.Ordinal);

        List<ThingDef> candidates = (GetConfiguredSourceDefNames() ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(def => IsUsableSourceForThisItem(def))
            .ToList();
        return TrySelectNewSource(candidates, repaired);
    }

    public bool TrySelectNewSource(List<ThingDef> candidates) =>
        TrySelectNewSource(candidates, false);

    private bool TrySelectNewSource(List<ThingDef> candidates, bool repaired)
    {
        if (!IsActive || candidates == null || candidates.Count == 0) return repaired;
        List<ThingDef> alternatives = candidates
            .Where(def => IsUsableSourceForThisItem(def))
            .Where(def => !string.Equals(def.defName, selectedSourceDefName, StringComparison.Ordinal))
            .ToList();
        if (alternatives.Count == 0) return repaired;

        selectedSourceDefName = alternatives.RandomElement().defName;
        selectionValidated = true;
        return true;
    }

    private bool IsUsableSourceForThisItem(ThingDef def) =>
        def != null && def != parent?.def && IsUsableSource(def);

    public static bool IsCompatibleSource(ThingDef def) =>
        def?.IsWeapon == true
        && def.graphicData != null
        && !string.IsNullOrWhiteSpace(def.graphicData.texPath);

    public static bool IsUsableSource(ThingDef def) =>
        IsCompatibleSource(def) && RandomTextureGraphicUtility.HasUsableWeaponTexture(def);

    internal void ValidatePostLoadSelection()
    {
        try
        {
            EnsureSelection();
        }
        catch
        {
            selectionValidated = false;
            throw;
        }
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
        {
            selectionValidated = false;
            RandomTexturePostLoadValidationQueue.Enqueue(this);
        }
    }
}
