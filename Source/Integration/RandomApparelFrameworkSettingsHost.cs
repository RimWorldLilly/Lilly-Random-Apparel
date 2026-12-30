using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using Lilly.Framework.UI;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

internal sealed class RandomApparelFrameworkSettingsHost : EquipmentSettingsPresetHostBase,
    IEquipmentSettingsWindowLifecycleHost,
    IEquipmentSettingsWorktableProvider,
    IEquipmentSettingsTargetPickerProvider,
    IEquipmentSettingsTargetPickerRequiredSelectionProvider
{
    private List<string> workingTexturePool;
    private string workingTexturePoolPresetId;
    private readonly LillyRandomApparelMod mod;

    public RandomApparelFrameworkSettingsHost(LillyRandomApparelMod mod)
    {
        this.mod = mod;
    }

    public override string WindowTitle =>
        "LillyRandomApparel_FrameworkSettingsTitle".Translate();

    public override ModContentPack Content => mod.Content;

    public override EquipmentPresetLibrary PresetLibrary =>
        LillyRandomApparelMod.Settings.FrameworkPresetLibrary;

    public override EquipmentSettingsFeatures EnabledFeatures =>
        EquipmentSettingsFeatures.Stats
        | EquipmentSettingsFeatures.RecipeWorktables
        | EquipmentSettingsFeatures.TargetPicker;

    public IEnumerable<ThingDef> GetAdditionalWorktables()
    {
        ThingDef bench = DefDatabase<ThingDef>.GetNamedSilentFail(
            "LillyRandomApparel_TailoringBench");
        if (bench != null && bench.IsWorkTable)
            yield return bench;
    }

    public override IEnumerable<EquipmentSettingsTab> GetCustomTabs()
    {
        yield return new EquipmentSettingsTab(
            "Lilly.RandomApparel.TexturePool",
            "LillyRandomApparel_TexturePoolTab".Translate().ToString(),
            DrawTexturePoolTab,
            EquipmentSettingsTabPlacement.After,
            EquipmentSettingsTabIds.RecipeWorktables,
            useFrameworkScroll: false,
            applyContent: ApplyTexturePoolTab);
    }

    public void OnEquipmentSettingsWindowOpened()
    {
        workingTexturePool = null;
        workingTexturePoolPresetId = null;
    }

    public void OnEquipmentSettingsWindowClosing()
    {
        workingTexturePool = null;
        workingTexturePoolPresetId = null;
    }

    private void DrawTexturePoolTab(Rect rect, EquipmentSettingsContext context)
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
        {
            Widgets.Label(rect, "LillyRandomApparel_SettingsUnavailable".Translate());
            return;
        }

        string presetId = PresetLibrary.ActivePresetId;
        RandomApparelTexturePoolPreset pool = settings.GetTexturePoolForPreset(presetId);
        if (workingTexturePool == null || workingTexturePoolPresetId != presetId)
        {
            workingTexturePoolPresetId = presetId;
            workingTexturePool = new List<string>(pool.SourceDefNames);
        }

        RandomApparelSettingsTabProvider.DrawEditorPanel(rect, workingTexturePool);
    }

    private void ApplyTexturePoolTab(EquipmentSettingsContext context)
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null || workingTexturePool == null
            || string.IsNullOrWhiteSpace(workingTexturePoolPresetId))
            return;

        settings.SetTexturePoolForPreset(workingTexturePoolPresetId, workingTexturePool);
        workingTexturePool = new List<string>(
            settings.GetTexturePoolForPreset(workingTexturePoolPresetId).SourceDefNames);
    }

    public IEnumerable<ThingDef> GetTargetPickerTargets() =>
        RandomTextureTargetComponentManager.GetTargetPickerTargets();

    public bool SelectAllTargetsByDefault => false;

    public IEnumerable<ThingDef> GetRequiredTargetPickerTargets() =>
        RandomTextureTargetComponentManager.GetRequiredTargetPickerTargets();

    public override IEnumerable<ThingDef> GetTargets()
    {
        ThingDef apparel = DefDatabase<ThingDef>.GetNamedSilentFail(
            "LillyClothes_RandomTextureApparel");
        if (apparel != null && apparel.apparel != null && apparel.modContentPack == Content)
            yield return apparel;
    }

    public override void WriteSettings()
    {
        RandomTextureTargetComponentManager.SyncPresetManagedComponents();
        LillyRandomApparelMod.SaveSettings();
    }
}
