using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

internal static class RandomApparelRecipeManager
{
    private const string ApparelDefName = "LillyClothes_RandomTextureApparel";
    private const string WorkbenchDefName = "LillyRandomApparel_TailoringBench";

    private static readonly FieldInfo AllRecipesCache =
        typeof(ThingDef).GetField("allRecipesCached", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo PremultipliedIngredients =
        typeof(RecipeDef).GetField("premultipliedSmallIngredients", BindingFlags.Instance | BindingFlags.NonPublic);

    public static int RegisterAll(out int workbenchCount, out int addedBillCount)
    {
        workbenchCount = 0;
        addedBillCount = 0;
        ThingDef workbenchDef = GetWorkbenchDef();
        List<RecipeDef> recipes = GetOwnedRecipes(workbenchDef);
        if (workbenchDef == null || recipes.Count == 0 || Current.Game?.Maps == null)
            return recipes.Count;

        foreach (Map map in Current.Game.Maps)
        {
            foreach (Building_WorkTable table in map.listerBuildings
                .AllBuildingsColonistOfDef(workbenchDef).OfType<Building_WorkTable>())
            {
                if (table?.BillStack == null)
                    continue;
                workbenchCount++;
                foreach (RecipeDef recipe in recipes)
                {
                    if (table.BillStack.Bills.Any(bill => bill?.recipe == recipe))
                        continue;
                    table.BillStack.AddBill(recipe.MakeNewBill());
                    addedBillCount++;
                }
            }
        }

        Log.Message("[Lilly Random Apparel] 전체 작업대 레시피 등록: RecipeDef "
            + recipes.Count + "개, 작업대 " + workbenchCount
            + "개, 신규 Bill " + addedBillCount + "개.");
        return recipes.Count;
    }

    public static bool ReRegisterAtWorkbench(
        Building_WorkTable table, out int recipeCount, out int removedBillCount, out int addedBillCount)
    {
        recipeCount = 0;
        removedBillCount = 0;
        addedBillCount = 0;
        ThingDef workbenchDef = GetWorkbenchDef();
        if (table == null || !table.Spawned || table.def != workbenchDef
            || table.Faction != Faction.OfPlayer || table.BillStack == null)
            return false;

        List<RecipeDef> recipes = GetOwnedRecipes(workbenchDef);
        recipeCount = recipes.Count;
        List<Bill> oldBills = table.BillStack.Bills
            .Where(bill => bill != null && IsOwnedRecipe(bill.recipe))
            .ToList();
        foreach (Bill bill in oldBills)
        {
            table.BillStack.Delete(bill);
            removedBillCount++;
        }
        foreach (RecipeDef recipe in recipes)
        {
            table.BillStack.AddBill(recipe.MakeNewBill());
            addedBillCount++;
        }
        return true;
    }

    public static void RemoveAll(out int workbenchCount, out int removedBillCount)
    {
        workbenchCount = 0;
        removedBillCount = 0;
        if (Current.Game?.Maps == null)
            return;

        foreach (Map map in Current.Game.Maps)
        {
            foreach (Building_WorkTable table in map.listerBuildings
                .AllBuildingsColonistOfClass<Building_WorkTable>())
            {
                if (table?.BillStack == null)
                    continue;
                workbenchCount++;
                List<Bill> bills = table.BillStack.Bills
                    .Where(bill => bill != null && IsOwnedRecipe(bill.recipe))
                    .ToList();
                foreach (Bill bill in bills)
                {
                    table.BillStack.Delete(bill);
                    removedBillCount++;
                }
            }
        }

        Log.Message("[Lilly Random Apparel] 전체 작업대 레시피 제거: 작업대 "
            + workbenchCount + "개, 제거 Bill " + removedBillCount + "개.");
    }

    public static void RefreshRecipes()
    {
        ThingDef apparelDef = GetApparelDef();
        if (apparelDef?.recipeMaker == null)
            return;

        string recipeName = "Make_" + apparelDef.defName;
        List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading
            .Where(recipe => recipe != null
                && (recipe.defName == recipeName
                    || recipe.defName.StartsWith(recipeName + "Bulk", StringComparison.Ordinal))
                && recipe.products != null
                && recipe.products.Any(product => product?.thingDef == apparelDef))
            .ToList();

        foreach (RecipeDef recipe in recipes)
        {
            int adjustedCount = Math.Max(1, recipe.adjustedCount);
            recipe.products.Clear();
            recipe.products.Add(new ThingDefCountClass(
                apparelDef, apparelDef.recipeMaker.productCount * adjustedCount));
            recipe.fixedIngredientFilter = new ThingFilter();
            recipe.productHasIngredientStuff = false;
            RecipeDefGenerator.SetIngredients(recipe, apparelDef, adjustedCount);
            recipe.useIngredientsForColor = false;
            recipe.regenerateOnDifficultyChange = apparelDef.costListForDifficulty != null;
            recipe.workAmount = apparelDef.recipeMaker.workAmount * adjustedCount;
            recipe.defaultIngredientFilter = apparelDef.recipeMaker.defaultIngredientFilter;
            recipe.ResolveReferences();
            recipe.recipeUsers = apparelDef.recipeMaker.recipeUsers == null
                ? new List<ThingDef>()
                : new List<ThingDef>(apparelDef.recipeMaker.recipeUsers);
            PremultipliedIngredients?.SetValue(recipe, null);
        }

        RefreshWorkbenchCaches();
    }

    private static List<RecipeDef> GetOwnedRecipes(ThingDef workbenchDef)
    {
        RefreshRecipes();
        return DefDatabase<RecipeDef>.AllDefsListForReading
            .Where(recipe => recipe != null
                && recipe.recipeUsers != null
                && (workbenchDef == null || recipe.recipeUsers.Contains(workbenchDef))
                && IsOwnedRecipe(recipe))
            .OrderBy(recipe => recipe.defName, StringComparer.Ordinal)
            .ToList();
    }

    private static bool IsOwnedRecipe(RecipeDef recipe)
    {
        return recipe?.products != null
            && recipe.products.Any(product => product?.thingDef != null
                && product.thingDef.defName == ApparelDefName
                && string.Equals(product.thingDef.modContentPack?.PackageId,
                    LillyRandomApparelMod.PackageId, StringComparison.OrdinalIgnoreCase));
    }

    private static ThingDef GetApparelDef() =>
        DefDatabase<ThingDef>.GetNamedSilentFail(ApparelDefName);

    private static ThingDef GetWorkbenchDef() =>
        DefDatabase<ThingDef>.GetNamedSilentFail(WorkbenchDefName);

    private static void RefreshWorkbenchCaches()
    {
        if (AllRecipesCache == null)
            return;
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def?.IsWorkTable == true)
                AllRecipesCache.SetValue(def, null);
        }
    }
}
