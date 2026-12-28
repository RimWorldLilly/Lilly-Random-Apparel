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
            useFrameworkScroll: false);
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

        const float footerHeight = 38f;
        const float footerGap = 6f;
        Rect editorRect = new Rect(rect.x, rect.y,
            rect.width, Mathf.Max(0f, rect.height - footerHeight - footerGap));
        RandomApparelSettingsTabProvider.DrawEditorPanel(editorRect, workingTexturePool);

        float buttonWidth = 128f;
        float buttonGap = 8f;
        float buttonY = rect.yMax - footerHeight;
        Rect cancelRect = new Rect(rect.xMax - buttonWidth * 2f - buttonGap,
            buttonY, buttonWidth, footerHeight);
        Rect applyRect = new Rect(rect.xMax - buttonWidth,
            buttonY, buttonWidth, footerHeight);

        string presetName = PresetLibrary.GetPreset(presetId)?.Name ?? string.Empty;
        Widgets.Label(new Rect(rect.x, buttonY, Mathf.Max(80f, rect.width - buttonWidth * 2f - buttonGap - 8f),
            footerHeight),
            "LillyRandomApparel_TexturePoolPresetHint".Translate(presetName));

        bool dirty = !workingTexturePool.SequenceEqual(pool.SourceDefNames);
        if (Widgets.ButtonText(cancelRect, "LillyRandomApparel_CancelChanges".Translate()))
        {
            workingTexturePool = new List<string>(pool.SourceDefNames);
        }

        if (Widgets.ButtonText(applyRect, "LillyRandomApparel_ApplyChanges".Translate(),
            true, true, dirty))
        {
            settings.SetTexturePoolForPreset(presetId, workingTexturePool);
            LillyRandomApparelMod.SaveSettings();
            workingTexturePool = new List<string>(
                settings.GetTexturePoolForPreset(presetId).SourceDefNames);
        }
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
