using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace Lilly.RandomApparel;

public sealed class LillyRandomApparelMod : Mod
{
    public const string PackageId = "Lilly.RandomApparel";
    public static LillyRandomApparelMod Instance { get; private set; }
    public static RandomApparelSettings Settings { get; private set; }

    public LillyRandomApparelMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<RandomApparelSettings>();
        Settings.EnsureDefaults();
        new Harmony(PackageId).PatchAll(Assembly.GetExecutingAssembly());
        LongEventHandler.ExecuteWhenFinished(InitializeSettings);
    }

    public override string SettingsCategory() =>
        "LillyRandomApparel_SettingsCategory".Translate();

    public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
    {
        Settings.EnsureDefaults();
        const float gap = 8f;
        const float buttonHeight = 34f;
        float halfWidth = (inRect.width - gap) * 0.5f;

        UnityEngine.Rect poolRect = new(inRect.x, inRect.y, halfWidth, buttonHeight);
        UnityEngine.Rect statsRect = new(poolRect.xMax + gap, inRect.y, halfWidth, buttonHeight);
        if (Widgets.ButtonText(poolRect, "LillyRandomApparel_OpenTexturePool".Translate()))
            Find.WindowStack.Add(new RandomApparelTexturePoolWindow());
        if (Widgets.ButtonText(statsRect, "LillyRandomApparel_OpenStatSettings".Translate()))
            Find.WindowStack.Add(new RandomApparelStatSettingsWindow());

        Widgets.Label(new UnityEngine.Rect(inRect.x, inRect.y + 40f, inRect.width, 40f),
            "LillyRandomApparel_SettingsHint".Translate());

        float actionY = inRect.y + 88f;
        UnityEngine.Rect registerRect = new(inRect.x, actionY, inRect.width, buttonHeight);
        if (Widgets.ButtonText(registerRect, "LillyRandomApparel_RegisterAllRecipes".Translate()))
        {
            int recipes = RandomApparelRecipeManager.RegisterAll(
                out int workbenches, out int bills);
            Messages.Message(
                "LillyRandomApparel_RegisterAllResult".Translate(recipes, workbenches, bills),
                recipes > 0 ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                false);
        }

        UnityEngine.Rect removeRect = new(
            inRect.x, actionY + buttonHeight + 6f, inRect.width, buttonHeight);
        if (Widgets.ButtonText(removeRect, "LillyRandomApparel_RemoveAllRecipes".Translate()))
        {
            Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                "LillyRandomApparel_ConfirmRemoveAllRecipes".Translate(),
                () =>
                {
                    RandomApparelRecipeManager.RemoveAll(
                        out int workbenches, out int bills);
                    Messages.Message(
                        "LillyRandomApparel_RemoveAllResult".Translate(workbenches, bills),
                        MessageTypeDefOf.PositiveEvent, false);
                },
                true));
        }
    }

    private void InitializeSettings()
    {
        if (Settings == null)
            return;

        bool changed = false;
        Settings.EnsureDefaults();

        if (!Settings.SourceDefNamesInitialized)
        {
            if (TryImportLegacyPool(out List<string> legacyNames))
            {
                Settings.SourceDefNames = legacyNames;
                Settings.SourceDefNamesInitialized = true;
                changed = true;
            }
            else
            {
                string[] initialDefNames =
                {
                    "Lilly_Lilly_Dress", "Lilly_Lilly_BlueDress",
                    "Lilly_Lilly_RedDress", "Lilly_Lilly_GreenDress"
                };
                foreach (string defName in initialDefNames)
                {
                    ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                    if (RandomTextureComp.IsCompatibleSource(def)
                        && !Settings.SourceDefNames.Contains(defName))
                    {
                        Settings.SourceDefNames.Add(defName);
                        changed = true;
                    }
                }
                if (Settings.SourceDefNames.Count > 0)
                {
                    Settings.SourceDefNamesInitialized = true;
                    changed = true;
                }
            }
        }

        Settings.EnsureDefaults();
        RandomApparelStatApplier.ApplyCurrentSettings();
        RandomApparelRecipeManager.RefreshRecipes();
        if (changed)
            WriteSettings();
    }

    private static bool TryImportLegacyPool(out List<string> names)
    {
        names = new List<string>();
        try
        {
            Assembly clothesAssembly = AppDomain.CurrentDomain.GetAssemblies()
                .FirstOrDefault(assembly => assembly.GetName().Name == "Lilly.Clothes");
            Type modType = clothesAssembly?.GetType("Lilly.Clothes.LillyClothesMod", false);
            object legacySettings = modType?
                .GetProperty("Settings", BindingFlags.Public | BindingFlags.Static)?
                .GetValue(null);
            if (legacySettings == null)
                return false;

            Type settingsType = legacySettings.GetType();
            FieldInfo initializedField = settingsType.GetField(
                "RandomTextureSourceDefsInitialized", BindingFlags.Public | BindingFlags.Instance);
            FieldInfo namesField = settingsType.GetField(
                "RandomTextureSourceDefNames", BindingFlags.Public | BindingFlags.Instance);
            bool initialized = initializedField?.GetValue(legacySettings) is bool value && value;
            if (!initialized || namesField?.GetValue(legacySettings) is not IEnumerable<string> legacyNames)
                return false;

            names = legacyNames.Where(name => !string.IsNullOrWhiteSpace(name))
                .Distinct(StringComparer.Ordinal).ToList();
            return true;
        }
        catch (Exception exception)
        {
            Log.Warning("[Lilly Random Apparel] Could not import legacy texture-pool settings: " + exception);
            return false;
        }
    }

    internal static void SaveSettings()
    {
        Instance?.WriteSettings();
        RandomApparelStatApplier.ApplyCurrentSettings();
    }
}
