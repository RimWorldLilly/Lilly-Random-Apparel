using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureGraphicUtility
{
    private static readonly Dictionary<string, bool> ApparelTextureAvailability = new(StringComparer.Ordinal);
    private static readonly Dictionary<string, bool> WeaponTextureAvailability = new(StringComparer.Ordinal);

    public static string GetWornTexturePath(ThingDef sourceDef, BodyTypeDef bodyType)
    {
        string path = sourceDef?.apparel?.wornGraphicPath;
        if (string.IsNullOrWhiteSpace(path))
            path = sourceDef?.graphicData?.texPath;
        if (string.IsNullOrWhiteSpace(path))
            return null;

        string requestedPath = path + "_" + (bodyType?.defName ?? BodyTypeDefOf.Thin.defName);
        if (HasDirectionalTextures(requestedPath))
            return requestedPath;

        string thinPath = path + "_" + BodyTypeDefOf.Thin.defName;
        if (HasDirectionalTextures(thinPath))
            return thinPath;

        return HasDirectionalTextures(path) ? path : null;
    }

    public static string GetItemTexturePath(ThingDef sourceDef)
    {
        string path = sourceDef?.graphicData?.texPath;
        if (HasTextureAtPath(path))
            return path;

        string wornPath = GetWornTexturePath(sourceDef, BodyTypeDefOf.Thin);
        if (HasTextureAtPath(wornPath))
            return wornPath;

        string rootPath = sourceDef?.apparel?.wornGraphicPath;
        if (string.IsNullOrWhiteSpace(rootPath))
            rootPath = sourceDef?.graphicData?.texPath;
        if (HasDirectionalTextures(rootPath))
            return rootPath;

        foreach (BodyTypeDef candidate in DefDatabase<BodyTypeDef>.AllDefsListForReading)
        {
            if (candidate == null)
                continue;
            string candidatePath = rootPath + "_" + candidate.defName;
            if (HasDirectionalTextures(candidatePath))
                return candidatePath;
        }

        return null;
    }

    public static bool HasDirectionalTextures(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        // RimWorld Graphic_Multi requires north, east, and south; west mirrors east.
        return ContentFinder<Texture2D>.Get(path + "_north", false) != null
            && ContentFinder<Texture2D>.Get(path + "_east", false) != null
            && ContentFinder<Texture2D>.Get(path + "_south", false) != null;
    }

    public static bool HasTextureAtPath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        return ContentFinder<Texture2D>.Get(path, false) != null
            || HasDirectionalTextures(path);
    }

    public static bool HasUsableApparelTextures(ThingDef sourceDef)
    {
        if (sourceDef == null || string.IsNullOrWhiteSpace(sourceDef.defName))
            return false;
        if (ApparelTextureAvailability.TryGetValue(sourceDef.defName, out bool cached))
            return cached;

        bool available = HasAnyWornTexture(sourceDef)
            && HasTextureAtPath(GetItemTexturePath(sourceDef));
        ApparelTextureAvailability[sourceDef.defName] = available;
        return available;
    }

    public static bool HasUsableApparelTextures(ThingDef sourceDef, BodyTypeDef bodyType)
    {
        if (sourceDef == null || string.IsNullOrWhiteSpace(sourceDef.defName))
            return false;

        string key = sourceDef.defName + "|" + (bodyType?.defName ?? "<none>");
        if (ApparelTextureAvailability.TryGetValue(key, out bool cached))
            return cached;

        string wornPath = GetWornTexturePath(sourceDef, bodyType);
        bool available = !string.IsNullOrWhiteSpace(wornPath)
            && HasDirectionalTextures(wornPath)
            && HasTextureAtPath(GetItemTexturePath(sourceDef));
        ApparelTextureAvailability[key] = available;
        return available;
    }

    private static bool HasAnyWornTexture(ThingDef sourceDef)
    {
        string rootPath = sourceDef?.apparel?.wornGraphicPath;
        if (string.IsNullOrWhiteSpace(rootPath))
            rootPath = sourceDef?.graphicData?.texPath;
        if (string.IsNullOrWhiteSpace(rootPath))
            return false;

        if (HasDirectionalTextures(rootPath))
            return true;

        foreach (BodyTypeDef bodyType in DefDatabase<BodyTypeDef>.AllDefsListForReading)
        {
            if (bodyType != null && HasDirectionalTextures(rootPath + "_" + bodyType.defName))
                return true;
        }

        return false;
    }

    public static bool HasUsableWeaponTexture(ThingDef sourceDef)
    {
        if (sourceDef == null || string.IsNullOrWhiteSpace(sourceDef.defName))
            return false;
        if (WeaponTextureAvailability.TryGetValue(sourceDef.defName, out bool cached))
            return cached;

        bool available = HasTextureAtPath(sourceDef.graphicData?.texPath);
        if (available && !string.IsNullOrWhiteSpace(sourceDef.graphicData?.maskPath))
            available = ContentFinder<Texture2D>.Get(sourceDef.graphicData.maskPath, false) != null;

        WeaponTextureAvailability[sourceDef.defName] = available;
        return available;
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
        if (weapon == null || data == null || !HasUsableWeaponTexture(sourceDef))
            return null;

        Type graphicClass = data.graphicClass ?? typeof(Graphic_Single);
        Shader shader = data.shaderType?.Shader ?? ShaderDatabase.Cutout;
        return GraphicDatabase.Get(
            graphicClass, data.texPath, shader, data.drawSize,
            weapon.DrawColor, weapon.DrawColorTwo, data,
            data.shaderParameters, data.maskPath);
    }
}
