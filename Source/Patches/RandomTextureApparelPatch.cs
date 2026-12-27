using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel.Patches;

// Keep the original pre-split behavior for code paths that still request an
// ApparelGraphicRecord (for example, outfit stands).
[HarmonyPatch(typeof(ApparelGraphicRecordGetter), nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))]
internal static class RandomTextureApparelWornGraphicPatch
{
    [HarmonyPrefix]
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

// RimWorld 1.7 pawns render apparel through PawnRenderNode_Apparel.GraphicsFor,
// not through ApparelGraphicRecordGetter. Replace the render-node graphic
// directly so all four directional textures come from the item's saved source.
[HarmonyPatch]
internal static class RandomTextureApparelRenderNodeGraphicPatch
{
    private static MethodBase TargetMethod()
    {
        return AccessTools.Method(
            typeof(PawnRenderNode_Apparel),
            "GraphicsFor",
            new[] { typeof(Pawn) });
    }

    [HarmonyPrefix]
    private static bool Prefix(
        PawnRenderNode_Apparel __instance,
        Pawn __0,
        ref IEnumerable<Graphic> __result)
    {
        Apparel apparel = __instance?.apparel;
        RandomTextureComp comp = apparel?.TryGetComp<RandomTextureComp>();
        ThingDef sourceDef = comp?.SelectedSourceDef;
        if (!RandomTextureComp.IsCompatibleSource(sourceDef))
            return true;

        BodyTypeDef bodyType = __0?.story?.bodyType ?? BodyTypeDefOf.Thin;
        Graphic graphic = RandomTextureGraphicUtility.GetWornGraphic(
            apparel, sourceDef, bodyType);
        if (graphic == null)
            return true;

        __result = new[] { graphic };
        return false;
    }
}

// Thing.Graphic is used for ground, inventory and several item-icon paths.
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
