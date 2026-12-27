using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.RandomApparel;

public class RandomTextureCompProperties : CompProperties
{
    public RandomTextureCompProperties()
    {
        compClass = typeof(RandomTextureComp);
    }
}

public class RandomTextureComp : ThingComp
{
    private string selectedSourceDefName;
    private string legacySelectedPath;

    public ThingDef SelectedSourceDef
    {
        get
        {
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
        if (!string.IsNullOrWhiteSpace(selectedSourceDefName))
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

        List<string> configuredNames = LillyRandomApparelMod.GetActiveTexturePoolDefNames();
        if (configuredNames == null || configuredNames.Count == 0)
            return;
        List<ThingDef> available = configuredNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(IsCompatibleSourceForThisItem).ToList();
        if (available.Count > 0)
            selectedSourceDefName = available.RandomElement().defName;
    }

    public bool TrySelectNewSource(List<ThingDef> candidates)
    {
        if (candidates == null || candidates.Count == 0)
            return false;

        List<ThingDef> alternatives = candidates
            .Where(def => IsCompatibleSourceForThisItem(def)
                && !string.Equals(def.defName, selectedSourceDefName,
                    System.StringComparison.Ordinal))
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
