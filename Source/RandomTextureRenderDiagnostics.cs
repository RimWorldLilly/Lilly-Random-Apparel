using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureRenderDiagnostics
{
    private const string RandomApparelDefName = "LillyClothes_RandomTextureApparel";
    private static readonly HashSet<string> LoggedEvents = new(StringComparer.Ordinal);

    public static bool IsRandomApparel(Apparel apparel)
    {
        return apparel?.def?.defName == RandomApparelDefName;
    }

    public static void LogPatchStatus(string harmonyOwner)
    {
        MethodInfo[] getterMethods = typeof(ApparelGraphicRecordGetter)
            .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
            .Where(method => method.Name == nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel))
            .ToArray();

        if (getterMethods.Length == 0)
        {
            Log.Warning("[Lilly Random Apparel][Trace] WORN_GETTER_TARGET_MISSING: "
                + "ApparelGraphicRecordGetter.TryGetGraphicApparel was not found.");
        }
        else
        {
            foreach (MethodInfo method in getterMethods)
                LogTargetPatchStatus("WORN_GETTER", method, harmonyOwner);
        }

        MethodInfo renderNodeMethod = AccessTools.Method(
            typeof(PawnRenderNode_Apparel), "GraphicsFor", new[] { typeof(Pawn) });
        LogTargetPatchStatus("RENDER_NODE", renderNodeMethod, harmonyOwner);

        MethodInfo itemGraphicMethod = AccessTools.PropertyGetter(
            typeof(Thing), nameof(Thing.Graphic));
        LogTargetPatchStatus("ITEM_GRAPHIC", itemGraphicMethod, harmonyOwner);
    }

    private static void LogTargetPatchStatus(string stage, MethodBase target, string harmonyOwner)
    {
        if (target == null)
        {
            Log.Warning("[Lilly Random Apparel][Trace] " + stage
                + "_TARGET_MISSING: Harmony target could not be resolved.");
            return;
        }

        var patchInfo = Harmony.GetPatchInfo(target);
        string prefixOwners = patchInfo == null
            ? "<none>"
            : string.Join(",", patchInfo.Prefixes.Select(patch => patch.owner));
        bool ownPrefix = patchInfo?.Prefixes.Any(patch =>
            string.Equals(patch.owner, harmonyOwner, StringComparison.Ordinal)) == true;

        string message = "[Lilly Random Apparel][Trace] " + stage
            + "_PATCH_STATUS: target=" + target
            + "; ownPrefix=" + ownPrefix
            + "; prefixOwners=" + prefixOwners;

        if (ownPrefix)
            Log.Message(message);
        else
            Log.Warning(message + "; Random-Apparel prefix is NOT installed on this target.");
    }

    public static void LogOnce(
        string stage,
        Apparel apparel,
        string selectedSourceDefName,
        string resolvedPath,
        string bodyType,
        string outcome)
    {
        if (apparel == null)
            return;

        string key = string.Join("|",
            stage ?? string.Empty,
            apparel.thingIDNumber.ToString(),
            selectedSourceDefName ?? "<none>",
            resolvedPath ?? "<none>",
            bodyType ?? "<none>");

        if (!LoggedEvents.Add(key))
            return;

        Log.Message("[Lilly Random Apparel][Trace] " + stage
            + ": thingID=" + apparel.thingIDNumber
            + "; itemDef=" + apparel.def?.defName
            + "; selectedSourceDef=" + (selectedSourceDefName ?? "<none>")
            + "; sourceWornGraphicPath=" + (apparel.WornGraphicPath ?? "<null>")
            + "; bodyType=" + (bodyType ?? "<none>")
            + "; resolvedTexturePath=" + (resolvedPath ?? "<none>")
            + "; outcome=" + outcome);
    }
}
