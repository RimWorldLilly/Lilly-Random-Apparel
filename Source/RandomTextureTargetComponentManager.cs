using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomTextureTargetComponentManager
{
    private static readonly Dictionary<string, string> AssignedPresetIds =
        new(StringComparer.Ordinal);
    private static string lastAssignmentSignature;

    public static IEnumerable<ThingDef> GetTargetPickerTargets()
    {
        return DefDatabase<ThingDef>.AllDefsListForReading
            .Where(IsSupportedTarget);
    }

    public static IEnumerable<ThingDef> GetRequiredTargetPickerTargets()
    {
        return GetTargetPickerTargets().Where(HasRequiredTextureComponent);
    }

    public static bool IsPresetManagedTarget(ThingDef target)
    {
        if (target == null)
            return false;

        return AssignedPresetIds.ContainsKey(EquipmentPresetLibrary.GetTargetKey(target));
    }

    public static List<string> GetTexturePoolDefNamesForTarget(ThingDef target)
    {
        if (target == null || LillyRandomApparelMod.Settings == null)
            return null;

        string key = EquipmentPresetLibrary.GetTargetKey(target);
        if (!AssignedPresetIds.TryGetValue(key, out string presetId))
            return null;

        return LillyRandomApparelMod.Settings.GetTexturePoolForPreset(presetId).SourceDefNames;
    }

    public static void SyncPresetManagedComponents()
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        EquipmentPresetLibrary library = settings?.FrameworkPresetLibrary;
        if (library == null)
            return;

        library.EnsureDefaults();

        Dictionary<string, string> assignments = library.TargetAssignments
            .Where(item => item != null
                && !string.IsNullOrWhiteSpace(item.DefKey)
                && library.GetPreset(item.PresetId) != null)
            .GroupBy(item => item.DefKey, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last().PresetId,
                StringComparer.Ordinal);

        string signature = string.Join("\n", assignments
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => pair.Key + "=" + pair.Value));
        if (string.Equals(signature, lastAssignmentSignature, StringComparison.Ordinal))
            return;

        AssignedPresetIds.Clear();
        foreach (KeyValuePair<string, string> assignment in assignments)
            AssignedPresetIds[assignment.Key] = assignment.Value;

        List<ThingDef> assignedTargets = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => IsSupportedTarget(def)
                && AssignedPresetIds.ContainsKey(EquipmentPresetLibrary.GetTargetKey(def)))
            .ToList();

        var apparelTargets = new HashSet<ThingDef>();
        var weaponTargets = new HashSet<ThingDef>();
        foreach (ThingDef target in assignedTargets)
        {
            if (target.IsApparel)
            {
                EnsurePresetManagedApparelComp(target);
                apparelTargets.Add(target);
            }
            else if (target.IsWeapon)
            {
                EnsurePresetManagedWeaponComp(target);
                weaponTargets.Add(target);
            }
        }

        AttachToExistingItems(apparelTargets, weaponTargets);
        lastAssignmentSignature = signature;
    }

    private static bool IsSupportedTarget(ThingDef def)
    {
        if (def == null)
            return false;

        if (def.IsApparel)
        {
            // Component-backed apparel remains eligible even when its source graphic
            // metadata is incomplete. This includes this mod's own random apparel Def.
            return def.GetCompProperties<RandomTextureCompProperties>() != null
                || !string.IsNullOrWhiteSpace(def.apparel?.wornGraphicPath)
                || !string.IsNullOrWhiteSpace(def.graphicData?.texPath);
        }

        if (def.IsWeapon)
        {
            return def.GetCompProperties<RandomTextureWeaponCompProperties>() != null
                || !string.IsNullOrWhiteSpace(def.graphicData?.texPath);
        }

        return false;
    }

    private static bool HasRequiredTextureComponent(ThingDef def)
    {
        if (def == null)
            return false;
        if (def.IsApparel)
            return def.GetCompProperties<RandomTextureCompProperties>() != null;
        return def.IsWeapon
            && def.GetCompProperties<RandomTextureWeaponCompProperties>() != null;
    }

    private static RandomTextureCompProperties EnsurePresetManagedApparelComp(ThingDef target)
    {
        RandomTextureCompProperties properties =
            target.GetCompProperties<RandomTextureCompProperties>();
        if (properties == null)
        {
            properties = new RandomTextureCompProperties();
            target.comps.Add(properties);
        }

        properties.presetManaged = true;
        return properties;
    }

    private static RandomTextureWeaponCompProperties EnsurePresetManagedWeaponComp(ThingDef target)
    {
        RandomTextureWeaponCompProperties properties =
            target.GetCompProperties<RandomTextureWeaponCompProperties>();
        if (properties == null)
        {
            properties = new RandomTextureWeaponCompProperties();
            target.comps.Add(properties);
        }

        properties.presetManaged = true;
        return properties;
    }

    private static void AttachToExistingItems(
        HashSet<ThingDef> apparelTargets,
        HashSet<ThingDef> weaponTargets)
    {
        if (Current.ProgramState != ProgramState.Playing
            || Find.Maps == null || Find.Maps.Count == 0
            || (apparelTargets.Count == 0 && weaponTargets.Count == 0))
            return;

        foreach (Map map in Find.Maps)
        {
            if (map == null)
                continue;

            List<Thing> items = new();
            if (apparelTargets.Count > 0)
            {
                ThingOwnerUtility.GetAllThingsRecursively(
                    map, ThingRequest.ForGroup(ThingRequestGroup.Apparel), items,
                    allowUnreal: true, passCheck: null, alsoGetSpawnedThings: true);
            }

            if (weaponTargets.Count > 0)
            {
                ThingOwnerUtility.GetAllThingsRecursively(
                    map, ThingRequest.ForGroup(ThingRequestGroup.Weapon), items,
                    allowUnreal: true, passCheck: null, alsoGetSpawnedThings: true);
            }

            foreach (Thing item in items)
            {
                if (item is not ThingWithComps thingWithComps || item.Destroyed)
                    continue;

                if (item is Apparel && apparelTargets.Contains(item.def))
                {
                    EnsureThingComp(
                        thingWithComps,
                        item.def.GetCompProperties<RandomTextureCompProperties>());
                }
                else if (weaponTargets.Contains(item.def))
                {
                    EnsureThingComp(
                        thingWithComps,
                        item.def.GetCompProperties<RandomTextureWeaponCompProperties>());
                }
            }
        }
    }

    private static void EnsureThingComp(ThingWithComps thing, CompProperties properties)
    {
        if (thing == null || properties?.compClass == null
            || thing.AllComps.Any(comp => comp != null
                && properties.compClass.IsAssignableFrom(comp.GetType())))
            return;

        try
        {
            if (thing.AllComps.Count == 0)
            {
                thing.InitializeComps();
                foreach (ThingComp initializedComp in thing.AllComps.ToList())
                    initializedComp.PostPostMake();
                return;
            }

            ThingComp created = (ThingComp)Activator.CreateInstance(properties.compClass);
            created.parent = thing;
            thing.AllComps.Add(created);
            created.Initialize(properties);
            created.PostPostMake();
        }
        catch (Exception exception)
        {
            Log.Error("[Lilly Random Apparel] Could not add a preset-managed texture component to existing item "
                + thing.ThingID + " (" + thing.def?.defName + "): " + exception);
        }
    }
}
