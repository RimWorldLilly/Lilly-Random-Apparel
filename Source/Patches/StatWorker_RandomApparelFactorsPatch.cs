using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel.Patches;

[HarmonyPatch(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))]
internal static class StatWorker_RandomApparelFactorsPatch
{
    private static void Postfix(StatRequest req, StatDef ___stat, ref float __result)
    {
        Pawn pawn = req.Pawn;
        if (pawn?.apparel == null || ___stat == null || pawn.apparel.WornApparel == null)
            return;
        if (__result < 0f && !___stat.applyFactorsIfNegative)
            return;

        foreach (Apparel apparel in pawn.apparel.WornApparel)
        {
            if (apparel?.def == null
                || apparel.def.defName != "LillyClothes_RandomTextureApparel"
                || !string.Equals(apparel.def.modContentPack?.PackageId,
                    LillyRandomApparelMod.PackageId, System.StringComparison.OrdinalIgnoreCase))
                continue;

            RandomApparelStatFactorsExtension extension =
                apparel.def.GetModExtension<RandomApparelStatFactorsExtension>();
            if (extension?.statFactors == null)
                continue;

            foreach (StatModifier modifier in extension.statFactors)
            {
                if (modifier != null && modifier.stat == ___stat)
                    __result *= modifier.value;
            }
        }
    }
}
