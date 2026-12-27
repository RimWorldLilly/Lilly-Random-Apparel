using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomApparelTextureUpdater
{
    private const string RandomApparelDefName = "LillyClothes_RandomTextureApparel";

    public static int CountExistingApparel()
    {
        return CollectExistingApparel().Count;
    }

    public static int GetAvailableSourceCount()
    {
        return ResolveAvailableSources().Count;
    }

    public static int RerollExistingApparel(out int processed)
    {
        List<Thing> existingApparel = CollectExistingApparel();
        processed = existingApparel.Count;

        List<ThingDef> availableSources = ResolveAvailableSources();
        if (existingApparel.Count == 0 || availableSources.Count == 0)
            return 0;

        int changed = 0;
        HashSet<Pawn> affectedWearers = new();

        foreach (Thing thing in existingApparel)
        {
            RandomTextureComp comp = thing.TryGetComp<RandomTextureComp>();
            if (comp == null || !comp.TrySelectNewSource(availableSources))
                continue;

            changed++;
            if (thing is Apparel apparel && apparel.Wearer != null)
                affectedWearers.Add(apparel.Wearer);
        }

        // Rebuild the pawn render tree and invalidate its cached atlas frame.
        // Without this notification, already initialized apparel nodes keep
        // drawing the old four-direction graphic after the saved Def changes.
        foreach (Pawn wearer in affectedWearers)
            wearer.apparel?.Notify_ApparelChanged();

        return changed;
    }

    private static List<Thing> CollectExistingApparel()
    {
        List<Thing> result = new();
        if (Current.ProgramState != ProgramState.Playing)
            return result;

        ThingDef apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(RandomApparelDefName);
        if (apparelDef == null || Find.Maps == null || Find.Maps.Count == 0)
            return result;

        HashSet<Thing> uniqueApparel = new();
        foreach (Map map in Find.Maps)
        {
            if (map == null)
                continue;

            List<Thing> mapApparel = new();
            ThingOwnerUtility.GetAllThingsRecursively(
                map, ThingRequest.ForDef(apparelDef), mapApparel,
                allowUnreal: true, passCheck: null, alsoGetSpawnedThings: true);

            foreach (Thing thing in mapApparel)
            {
                if (thing != null && !thing.Destroyed
                    && thing.def == apparelDef
                    && thing.TryGetComp<RandomTextureComp>() != null)
                {
                    uniqueApparel.Add(thing);
                }
            }
        }

        result.AddRange(uniqueApparel);
        return result;
    }

    private static List<ThingDef> ResolveAvailableSources()
    {
        List<string> configuredNames = LillyRandomApparelMod.GetActiveTexturePoolDefNames();
        if (configuredNames == null || configuredNames.Count == 0)
            return new List<ThingDef>();

        return configuredNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct()
            .Select(name => DefDatabase<ThingDef>.GetNamedSilentFail(name))
            .Where(RandomTextureComp.IsCompatibleSource)
            .ToList();
    }
}
