using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel.Patches;

[HarmonyPatch(typeof(Building), nameof(Building.GetGizmos))]
internal static class RandomApparelTailoringBenchGizmoPatch
{
    private static void Postfix(Building __instance, ref IEnumerable<Gizmo> __result)
    {
        if (__instance is not Building_WorkTable table
            || table.def == null
            || table.def.defName != "LillyRandomApparel_TailoringBench"
            || !string.Equals(table.def.modContentPack?.PackageId,
                LillyRandomApparelMod.PackageId, System.StringComparison.OrdinalIgnoreCase)
            || table.Faction != Faction.OfPlayer)
            return;

        __result = AppendGizmo(__result, table);
    }

    private static IEnumerable<Gizmo> AppendGizmo(
        IEnumerable<Gizmo> original, Building_WorkTable table)
    {
        if (original != null)
        {
            foreach (Gizmo gizmo in original)
                yield return gizmo;
        }

        yield return new Command_Action
        {
            defaultLabel = "LillyRandomApparel_RegisterRecipesAtThisBench".Translate(),
            defaultDesc = "LillyRandomApparel_RegisterRecipesAtThisBenchTooltip".Translate(),
            icon = ContentFinder<Texture2D>.Get("Lilly_64", false),
            action = () =>
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "LillyRandomApparel_ConfirmRegisterRecipesAtThisBench".Translate(),
                    () =>
                    {
                        bool success = RandomApparelRecipeManager.ReRegisterAtWorkbench(
                            table, out int recipes, out int removed, out int added);
                        if (!success)
                        {
                            Messages.Message(
                                "LillyRandomApparel_WorkbenchRegistrationUnavailable".Translate(),
                                MessageTypeDefOf.RejectInput, false);
                            return;
                        }

                        Messages.Message(
                            "LillyRandomApparel_WorkbenchRecipesRegistered".Translate(
                                recipes, removed, added),
                            MessageTypeDefOf.PositiveEvent, false);
                    },
                    true));
            }
        };
    }
}
