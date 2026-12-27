using System;
using System.Collections.Generic;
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
            + "; selectedSourceDef=" + (selectedSourceDefName ?? "<none>")
            + "; sourceWornGraphicPath=" + (apparel.WornGraphicPath ?? "<null>")
            + "; bodyType=" + (bodyType ?? "<none>")
            + "; resolvedTexturePath=" + (resolvedPath ?? "<none>")
            + "; outcome=" + outcome);
    }
}
