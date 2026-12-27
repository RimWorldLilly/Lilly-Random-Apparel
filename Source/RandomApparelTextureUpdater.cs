using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomApparelTextureUpdater
{
    public static int CountExistingApparel()
    {
        return CollectExistingItems().Count;
    }

    public static int GetAvailableSourceCount()
    {
        return ResolveAvailableSources().Count;
    }

    public static int RerollExistingApparel(out int processed)
    {
        List<Thing> existingItems = CollectExistingItems();
        processed = existingItems.Count;

        int changed = 0;
        HashSet<Pawn> affectedWearers = new();

        foreach (Thing thing in existingItems)
        {
            bool itemChanged = false;
            if (thing is Apparel apparel)
            {
                RandomTextureComp comp = apparel.TryGetComp<RandomTextureComp>();
                itemChanged = comp != null && comp.TrySelectNewSource();
                if (itemChanged && apparel.Wearer != null)
                    affectedWearers.Add(apparel.Wearer);
            }
            else if (thing is ThingWithComps weapon)
            {
                RandomTextureWeaponComp comp = weapon.TryGetComp<RandomTextureWeaponComp>();
                itemChanged = comp != null && comp.TrySelectNewSource();
            }

            if (itemChanged)
                changed++;
        }

        foreach (Pawn wearer in affectedWearers)
            wearer.apparel?.Notify_ApparelChanged();

        return changed;
    }

    private static List<Thing> CollectExistingItems()
    {
        List<Thing> result = new();
        if (Current.ProgramState != ProgramState.Playing
            || Find.Maps == null || Find.Maps.Count == 0)
            return result;

        HashSet<Thing> uniqueItems = new();
        foreach (Map map in Find.Maps)
        {
            if (map == null)
                continue;

            List<Thing> mapItems = new();
            ThingOwnerUtility.GetAllThingsRecursively(
                map, ThingRequest.ForGroup(ThingRequestGroup.Apparel), mapItems,
                allowUnreal: true, passCheck: null, alsoGetSpawnedThings: true);
            ThingOwnerUtility.GetAllThingsRecursively(
                map, ThingRequest.ForGroup(ThingRequestGroup.Weapon), mapItems,
                allowUnreal: true, passCheck: null, alsoGetSpawnedThings: true);

            foreach (Thing thing in mapItems)
            {
                if (thing == null || thing.Destroyed)
                    continue;

                bool hasApparelComp = thing is Apparel
                    && thing.TryGetComp<RandomTextureComp>() != null;
                bool hasWeaponComp = thing is ThingWithComps
                    && thing.TryGetComp<RandomTextureWeaponComp>() != null;
                if (hasApparelComp || hasWeaponComp)
                    uniqueItems.Add(thing);
            }
        }

        result.AddRange(uniqueItems);
        return result;
    }

    private static List<ThingDef> ResolveAvailableSources()
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
            return new List<ThingDef>();

        settings.FrameworkPresetLibrary.EnsureDefaults();
        IEnumerable<string> configuredNames = settings.TexturePoolPresets
            .Where(preset => preset != null)
            .SelectMany(preset => preset.SourceDefNames ?? new List<string>())
            .Concat(LillyRandomApparelMod.GetActiveTexturePoolDefNames()
                ?? new List<string>());

        return configuredNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(def => RandomTextureComp.IsCompatibleSource(def)
                || RandomTextureWeaponComp.IsCompatibleSource(def))
            .ToList();
    }
}
