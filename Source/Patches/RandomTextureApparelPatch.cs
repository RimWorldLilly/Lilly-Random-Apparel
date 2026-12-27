using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel.Patches;

[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class RandomTextureApparelWornGraphicPatch
{
    // Run after other postfixes so the per-item source appearance is the final apparel record.
    [HarmonyPostfix]
    [HarmonyPriority(Priority.Last)]
    private static void Postfix(Apparel __0, BodyTypeDef __1,
        ref ApparelGraphicRecord __2, ref bool __result)
    {
        Apparel apparel = __0;
        RandomTextureComp comp = apparel?.TryGetComp<RandomTextureComp>();
        ThingDef sourceDef = comp?.SelectedSourceDef;
        if (!RandomTextureComp.IsCompatibleSource(sourceDef))
            return;

        Graphic graphic = RandomTextureGraphicUtility.GetWornGraphic(apparel, sourceDef, __1);
        if (graphic == null)
            return;

        __2 = new ApparelGraphicRecord(graphic, apparel);
        __result = true;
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
