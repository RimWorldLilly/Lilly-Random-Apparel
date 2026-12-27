using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureRenderDiagnostics
{
    private static readonly HashSet<string> LoggedEvents = new(StringComparer.Ordinal);

    public static bool HasRandomTextureComponent(Apparel apparel)
    {
        RandomTextureComp comp = apparel?.TryGetComp<RandomTextureComp>();
        return comp != null && comp.IsActive;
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

        Log.Message("[Lilly Random Apparel][TextureTrace] " + stage
            + ": thingID=" + apparel.thingIDNumber
            + "; itemDef=" + apparel.def?.defName
            + "; itemMod=" + (apparel.def?.modContentPack?.PackageId ?? "<unknown>")
            + "; selectedSourceDef=" + (selectedSourceDefName ?? "<none>")
            + "; sourceWornGraphicPath=" + (apparel.WornGraphicPath ?? "<null>")
            + "; bodyType=" + (bodyType ?? "<none>")
            + "; resolvedTexturePath=" + (resolvedPath ?? "<none>")
            + "; outcome=" + outcome);
    }
}
