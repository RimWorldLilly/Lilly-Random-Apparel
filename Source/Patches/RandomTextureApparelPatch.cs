using HarmonyLib;
using Lilly.RandomApparel;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel.Patches;

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class RandomTextureApparelWornGraphicPatch
{
    private static bool Prefix(Apparel apparel, BodyTypeDef bodyType,
        ref ApparelGraphicRecord rec, ref bool __result)
    {
        RandomTextureComp comp = apparel?.TryGetComp<RandomTextureComp>();
        ThingDef sourceDef = comp?.SelectedSourceDef;
        if (!RandomTextureComp.IsCompatibleSource(sourceDef))
            return true;

        Graphic graphic = RandomTextureGraphicUtility.GetWornGraphic(apparel, sourceDef, bodyType);
        if (graphic == null)
            return true;

        rec = new ApparelGraphicRecord(graphic, apparel);
        __result = true;
        return false;
    }
}
