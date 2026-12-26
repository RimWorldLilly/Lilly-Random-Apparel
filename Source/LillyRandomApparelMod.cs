using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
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
        Widgets.Label(inRect, "LillyRandomApparel_SettingsHint".Translate());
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
    }
}
