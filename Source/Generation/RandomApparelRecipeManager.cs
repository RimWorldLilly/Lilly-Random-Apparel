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

    private static readonly FieldInfo AllRecipesCache =
        typeof(ThingDef).GetField("allRecipesCached", BindingFlags.Instance | BindingFlags.NonPublic);
    private static readonly FieldInfo PremultipliedIngredients =
        typeof(RecipeDef).GetField("premultipliedSmallIngredients", BindingFlags.Instance | BindingFlags.NonPublic);

    // Keep generated bulk variants aligned with the apparel Def and its Framework-selected recipe users.
    public static void RefreshRecipes()
    {
        ThingDef apparelDef = DefDatabase<ThingDef>.GetNamedSilentFail(ApparelDefName);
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
