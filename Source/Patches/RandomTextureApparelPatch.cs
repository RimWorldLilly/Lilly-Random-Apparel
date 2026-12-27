using HarmonyLib;
using RimWorld;
using UnityEngine;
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

// Thing.Graphic is used for ground, inventory and several item-icon paths.
// Keep it in sync with the per-item source chosen for the worn graphic.
[HarmonyPatch(typeof(Thing), nameof(Thing.Graphic), MethodType.Getter)]
internal static class RandomTextureApparelItemGraphicPatch
{
    [HarmonyPostfix]
    private static void Postfix(Thing __instance, ref Graphic __result)
    {
        if (__instance is not Apparel apparel)
            return;

        RandomTextureComp comp = apparel.TryGetComp<RandomTextureComp>();
        ThingDef sourceDef = comp?.SelectedSourceDef;
        if (!RandomTextureComp.IsCompatibleSource(sourceDef))
            return;

        Graphic graphic = RandomTextureGraphicUtility.GetItemGraphic(apparel, sourceDef);
        if (graphic != null)
            __result = graphic;
    }
}
