using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureRenderTrace
{
    private static readonly Dictionary<int, string> LastItemGraphicStates = new();

    internal static void LogPatchStatus()
    {
        try
        {
            MethodBase renderMethod = AccessTools.Method(
                typeof(PawnRenderNode_Apparel), "GraphicsFor", new[] { typeof(Pawn) });
            MethodBase cacheMethod = AccessTools.Method(
                typeof(PawnRenderNode), nameof(PawnRenderNode.EnsureInitialized),
                new[] { typeof(PawnRenderFlags) });
            MethodBase recordMethod = AccessTools.Method(
                typeof(ApparelGraphicRecordGetter),
                nameof(ApparelGraphicRecordGetter.TryGetGraphicApparel));
            MethodBase itemGraphicMethod = typeof(Thing)
                .GetProperty(nameof(Thing.Graphic), BindingFlags.Instance | BindingFlags.Public)
                ?.GetGetMethod();

            LogTarget("PawnRenderNode_Apparel.GraphicsFor", renderMethod, "postfix");
            LogTarget("PawnRenderNode.EnsureInitialized", cacheMethod, "postfix");
            LogTarget("ApparelGraphicRecordGetter.TryGetGraphicApparel", recordMethod, "prefix");
            LogTarget("Thing.get_Graphic", itemGraphicMethod, "postfix");

            if (renderMethod == null)
                Log.Error("[Lilly Random Apparel][TextureTrace] Render-node target method was not found. Worn texture override cannot run.");
            if (AccessTools.Field(typeof(PawnRenderNode), "initialized") == null)
                Log.Warning("[Lilly Random Apparel][TextureTrace] PawnRenderNode.initialized field was not found; cache-rebuild trace may be incomplete.");
        }
        catch (Exception exception)
        {
            Log.Error("[Lilly Random Apparel][TextureTrace] Failed to inspect Harmony patch registration: " + exception);
        }
    }

    private static void LogTarget(string label, MethodBase target, string expectedKind)
    {
        if (target == null)
        {
            Log.Warning("[Lilly Random Apparel][TextureTrace] PATCH_TARGET " + label + " = NOT FOUND");
            return;
        }

        HarmonyLib.Patches info = Harmony.GetPatchInfo(target);
        IEnumerable<Patch> patches = expectedKind == "prefix"
            ? info?.Prefixes
            : info?.Postfixes;
        bool ours = patches != null && patches.Any(p => p.owner == LillyRandomApparelMod.PackageId);
        string prefixes = DescribePatches(info?.Prefixes);
        string postfixes = DescribePatches(info?.Postfixes);
        string transpilers = DescribePatches(info?.Transpilers);
        string finalizers = DescribePatches(info?.Finalizers);

        Log.Message(
            "[Lilly Random Apparel][TextureTrace] PATCH_TARGET "
            + label
            + " found=YES own" + expectedKind + "=" + (ours ? "YES" : "NO")
            + " | prefixes=[" + prefixes + "]"
            + " | postfixes=[" + postfixes + "]"
            + " | transpilers=[" + transpilers + "]"
            + " | finalizers=[" + finalizers + "]");
    }

    private static string DescribePatches(IEnumerable<Patch> patches)
    {
        if (patches == null)
            return "none";

        string[] values = patches.Select(p =>
            p.owner + "@" + (p.PatchMethod?.DeclaringType?.Name ?? "?")
            + "." + (p.PatchMethod?.Name ?? "?")
            + "(priority=" + p.priority + ")").ToArray();
        return values.Length == 0 ? "none" : string.Join(", ", values);
    }

    internal static string DescribePaths(IEnumerable<Graphic> graphics)
    {
        if (graphics == null)
            return "<null>";

        try
        {
            string[] paths = graphics
                .Where(graphic => graphic != null)
                .Select(graphic => graphic.path ?? "<no-path>")
                .ToArray();
            return paths.Length == 0 ? "<empty>" : string.Join(" | ", paths);
        }
        catch (Exception exception)
        {
            return "<enumeration-error:" + exception.GetType().Name + ">";
        }
    }

    internal static void LogWornRender(
        Apparel apparel,
        Pawn pawn,
        string sourceDefName,
        string bodyTypeName,
        string previousPath,
        string finalPath,
        bool applied,
        string reason)
    {
        Log.Message(
            "[Lilly Random Apparel][TextureTrace] WORN_RENDER "
            + (applied ? "APPLIED" : "FALLBACK")
            + " itemId=" + apparel.thingIDNumber
            + " apparelDef=" + apparel.def?.defName
            + " apparelMod=" + (apparel.def?.modContentPack?.PackageId ?? "<unknown>")
            + " pawn=" + (pawn?.LabelShort ?? "<none>")
            + " apparelMod=" + (apparel.def?.modContentPack?.PackageId ?? "<unknown>")
            + " sourceDef=" + (sourceDefName ?? "<none>")
            + " bodyType=" + (bodyTypeName ?? "<none>")
            + " previousResult=[" + (previousPath ?? "<null>") + "]"
            + " finalPath=[" + (finalPath ?? "<null>") + "]"
            + " reason=" + reason);
    }

    internal static void LogCachedNode(PawnRenderNode_Apparel node)
    {
        Apparel apparel = node?.apparel;
        if (apparel?.TryGetComp<RandomTextureComp>() == null)
            return;

        Pawn pawn = node.tree?.pawn;
        RandomTextureComp comp = apparel.TryGetComp<RandomTextureComp>();
        ThingDef sourceDef = comp?.SelectedSourceDef;
        BodyTypeDef bodyType = pawn?.story?.bodyType ?? BodyTypeDefOf.Thin;
        string expectedPath = RandomTextureComp.IsCompatibleSource(sourceDef)
            ? RandomTextureGraphicUtility.GetWornTexturePath(sourceDef, bodyType)
            : null;
        string actualPaths = DescribePaths(node.Graphics);
        bool matched = !string.IsNullOrWhiteSpace(expectedPath)
            && node.Graphics != null
            && node.Graphics.Any(graphic => graphic != null
                && string.Equals(graphic.path, expectedPath, StringComparison.Ordinal));

        string status = sourceDef == null
            ? "NO_SOURCE"
            : matched ? "MATCH" : "MISMATCH";
        string message =
            "[Lilly Random Apparel][TextureTrace] RENDER_CACHE " + status
            + " itemId=" + apparel.thingIDNumber
            + " pawn=" + (pawn?.LabelShort ?? "<none>")
            + " sourceDef=" + (sourceDef?.defName ?? "<none>")
            + " expectedPath=[" + (expectedPath ?? "<none>") + "]"
            + " cachedPaths=[" + actualPaths + "]";

        if (sourceDef != null && !matched)
            Log.Warning(message);
        else
            Log.Message(message);
    }

    internal static void LogItemGraphic(
        Apparel apparel,
        string sourceDefName,
        string finalPath,
        bool applied,
        string reason)
    {
        if (apparel == null)
            return;

        string state = (applied ? "APPLIED" : "FALLBACK")
            + "|" + (sourceDefName ?? "<none>")
            + "|" + (finalPath ?? "<none>")
            + "|" + reason;
        if (LastItemGraphicStates.TryGetValue(apparel.thingIDNumber, out string previous)
            && string.Equals(previous, state, StringComparison.Ordinal))
            return;

        LastItemGraphicStates[apparel.thingIDNumber] = state;
        Log.Message(
            "[Lilly Random Apparel][TextureTrace] ITEM_GRAPHIC " + state
            + " itemId=" + apparel.thingIDNumber
            + " apparelDef=" + apparel.def?.defName
            + " apparelMod=" + (apparel.def?.modContentPack?.PackageId ?? "<unknown>"));
    }
}
