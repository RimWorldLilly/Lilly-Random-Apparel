using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureGraphicUtility
{
    public static string GetWornTexturePath(ThingDef sourceDef, BodyTypeDef bodyType)
    {
        string path = sourceDef?.apparel?.wornGraphicPath;
        if (string.IsNullOrWhiteSpace(path))
            path = sourceDef?.graphicData?.texPath;
        if (string.IsNullOrWhiteSpace(path))
            return null;
        if (sourceDef.apparel?.LastLayer?.defName == "Overhead")
            return path;

        string requestedPath = path + "_" + (bodyType?.defName ?? BodyTypeDefOf.Thin.defName);
        if (HasDirectionalTextures(requestedPath))
            return requestedPath;

        string thinPath = path + "_" + BodyTypeDefOf.Thin.defName;
        if (HasDirectionalTextures(thinPath))
            return thinPath;

        return path;
    }

    public static string GetItemTexturePath(ThingDef sourceDef)
    {
        string path = sourceDef?.graphicData?.texPath;
        if (string.IsNullOrWhiteSpace(path))
            path = sourceDef?.apparel?.wornGraphicPath;
        return string.IsNullOrWhiteSpace(path) ? null : path;
    }

    public static bool HasDirectionalTextures(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        return ContentFinder<Texture2D>.Get(path + "_north", false) != null
            || ContentFinder<Texture2D>.Get(path + "_east", false) != null
            || ContentFinder<Texture2D>.Get(path + "_south", false) != null;
    }

    public static Graphic GetWornGraphic(Apparel apparel, ThingDef sourceDef, BodyTypeDef bodyType)
    {
        string path = GetWornTexturePath(sourceDef, bodyType);
        if (string.IsNullOrWhiteSpace(path) || sourceDef?.graphicData == null)
            return null;

        return GraphicDatabase.Get<Graphic_Multi>(
            path, ShaderDatabase.Cutout, sourceDef.graphicData.drawSize, apparel.DrawColor);
    }

    public static Graphic GetItemGraphic(Apparel apparel, ThingDef sourceDef)
    {
        string path = GetItemTexturePath(sourceDef);
        if (string.IsNullOrWhiteSpace(path) || sourceDef?.graphicData == null)
            return null;

        return GraphicDatabase.Get<Graphic_Multi>(
            path, ShaderDatabase.Cutout, sourceDef.graphicData.drawSize, apparel.DrawColor);
    }

    public static Graphic GetWeaponGraphic(ThingWithComps weapon, ThingDef sourceDef)
    {
        GraphicData data = sourceDef?.graphicData;
        if (weapon == null || data == null || string.IsNullOrWhiteSpace(data.texPath))
            return null;

        Type graphicClass = data.graphicClass ?? typeof(Graphic_Single);
        Shader shader = data.shaderType?.Shader ?? ShaderDatabase.Cutout;
        return GraphicDatabase.Get(
            graphicClass, data.texPath, shader, data.drawSize,
            weapon.DrawColor, weapon.DrawColorTwo, data,
            data.shaderParameters, data.maskPath);
    }
}
