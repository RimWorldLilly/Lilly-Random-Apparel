using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Lilly.Framework.UI;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.RandomApparel;

public sealed class LillyRandomApparelMod : Mod
{
    public const string PackageId = "Lilly.RandomApparel";
    private const string ApparelDefName = "LillyClothes_RandomTextureApparel";
    public static LillyRandomApparelMod Instance { get; private set; }
    public static RandomApparelSettings Settings { get; private set; }

    private readonly RandomApparelFrameworkSettingsHost frameworkSettingsHost;

    public LillyRandomApparelMod(ModContentPack content) : base(content)
    {
        Instance = this;
        Settings = GetSettings<RandomApparelSettings>();
        Settings.EnsureDefaults();
        frameworkSettingsHost = new RandomApparelFrameworkSettingsHost(this);

        new Harmony(PackageId).PatchAll(Assembly.GetExecutingAssembly());
        RandomTextureRenderTrace.LogPatchStatus();
        LongEventHandler.ExecuteWhenFinished(InitializeSettings);
    }

    public override string SettingsCategory() =>
        "LillyRandomApparel_SettingsCategory".Translate();

    internal static List<string> GetActiveTexturePoolDefNames() =>
        Settings?.GetActiveTexturePoolPreset()?.SourceDefNames;

    internal static List<string> GetTexturePoolDefNamesForTarget(ThingDef target) =>
        RandomTextureTargetComponentManager.GetTexturePoolDefNamesForTarget(target);

    internal static bool IsTargetAssignedToPreset(ThingDef target) =>
        RandomTextureTargetComponentManager.IsPresetManagedTarget(target);

    public override void DoSettingsWindowContents(UnityEngine.Rect inRect)
    {
        const float buttonHeight = 38f;
        UnityEngine.Rect settingsRect = new(inRect.x, inRect.y, inRect.width, buttonHeight);

        if (Widgets.ButtonText(settingsRect, "LillyRandomApparel_OpenEquipmentSettings".Translate()))
            Find.WindowStack.Add(new EquipmentSettingsWindow(frameworkSettingsHost));

        UnityEngine.Rect rerollRect = new(
            inRect.x, inRect.y + 44f, inRect.width, buttonHeight);
        if (Widgets.ButtonText(rerollRect, "LillyRandomApparel_RerollExistingApparel".Translate()))
            ShowRerollExistingApparelConfirmation();

        Widgets.Label(new UnityEngine.Rect(inRect.x, inRect.y + 88f, inRect.width, 42f),
            "LillyRandomApparel_SettingsHint".Translate());
    }

    private static void ShowRerollExistingApparelConfirmation()
    {
        if (Current.ProgramState != ProgramState.Playing)
        {
            Find.WindowStack.Add(new Dialog_MessageBox(
                "LillyRandomApparel_RerollRequiresLoadedGame".Translate()));
            return;
        }

        int existingCount = RandomApparelTextureUpdater.CountExistingApparel();
        if (existingCount == 0)
        {
            Find.WindowStack.Add(new Dialog_MessageBox(
                "LillyRandomApparel_NoExistingApparel".Translate()));
            return;
        }

        if (RandomApparelTextureUpdater.GetAvailableSourceCount() == 0)
        {
            Find.WindowStack.Add(new Dialog_MessageBox(
                "LillyRandomApparel_NoAvailableTextureSources".Translate()));
            return;
        }

        Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
            "LillyRandomApparel_RerollConfirmation".Translate(existingCount),
            () =>
            {
                int changed = RandomApparelTextureUpdater.RerollExistingApparel(out int processed);
                int unchanged = Math.Max(0, processed - changed);
                Messages.Message(
                    "LillyRandomApparel_RerollResult".Translate(changed, unchanged),
                    changed > 0
                        ? RimWorld.MessageTypeDefOf.PositiveEvent
                        : RimWorld.MessageTypeDefOf.NeutralEvent);
            },
            destructive: true,
            title: "LillyRandomApparel_RerollTitle".Translate()));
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

        bool texturePoolMigrated = Settings.MigrateLegacyTexturePoolToDefaultPreset();
        bool statsMigrated = MigrateLegacyStatSettings();
        bool worktablesMigrated = Settings.MigrateLegacyRecipeWorkbenchReferences();
        Settings.EnsureDefaults();
        frameworkSettingsHost.PresetLibrary.EnsureDefaults();
        RandomTextureTargetComponentManager.SyncPresetManagedComponents();

        // The Framework applies only this mod's apparel Def and synchronizes implied recipes.
        frameworkSettingsHost.ApplyTargets(frameworkSettingsHost.GetTargets().ToList());
        RandomApparelRecipeManager.RefreshRecipes();

        if (changed || texturePoolMigrated || statsMigrated || worktablesMigrated)
            WriteSettings();
    }

    private static bool MigrateLegacyStatSettings()
    {
        if (Settings == null || Settings.FrameworkPresetMigrationCompleted)
            return false;

        EquipmentPresetLibrary library = Settings.FrameworkPresetLibrary;
        library.EnsureDefaults();
        EquipmentSettingsProfile profile = library.GetDefaultPreset()?.Profile;
        if (profile == null)
            return false;

        MigrateStatGroup(Settings.StatBaseSettings, profile.StatBases);
        MigrateStatGroup(Settings.StatFactorSettings, profile.StatFactors);
        MigrateStatGroup(Settings.StatOffsetSettings, profile.StatOffsets);

        // The dedicated tailoring bench remains the initial recipe user.
        if (profile.RecipeUserMode == EquipmentRecipeUserMode.KeepOriginal)
        {
            profile.RecipeUserMode = EquipmentRecipeUserMode.Replace;
            profile.RecipeUserDefNames = new List<string>
            {
                "LillyRandomApparel_TailoringBench"
            };
        }

        Settings.FrameworkPresetMigrationCompleted = true;
        return true;
    }

    private static void MigrateStatGroup(
        IEnumerable<RandomApparelStatValueSetting> legacy,
        List<EquipmentStatValue> destination)
    {
        foreach (RandomApparelStatValueSetting oldEntry in legacy
            ?? Enumerable.Empty<RandomApparelStatValueSetting>())
        {
            if (oldEntry == null || !oldEntry.Enabled
                || string.IsNullOrWhiteSpace(oldEntry.StatDefName))
                continue;

            EquipmentStatValue entry = destination.FirstOrDefault(item =>
                item != null && string.Equals(item.StatDefName,
                    oldEntry.StatDefName, StringComparison.Ordinal));
            if (entry == null)
            {
                entry = new EquipmentStatValue(oldEntry.StatDefName);
                destination.Add(entry);
            }

            if (entry.Mode != EquipmentStatMode.KeepOriginal)
                continue;

            entry.Mode = EquipmentStatMode.SetValue;
            entry.Value = oldEntry.Value;
        }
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
