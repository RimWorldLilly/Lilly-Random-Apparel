using System.Collections.Generic;
using Lilly.Framework;
using Lilly.Framework.Integration;
using Lilly.Framework.Settings;
using Verse;

namespace Lilly.RandomApparel;

internal sealed class RandomApparelFrameworkSettingsHost : EquipmentSettingsPresetHostBase
{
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
        | EquipmentSettingsFeatures.RecipeWorktables;

    public override IEnumerable<ThingDef> GetTargets()
    {
        ThingDef apparel = DefDatabase<ThingDef>.GetNamedSilentFail(
            "LillyClothes_RandomTextureApparel");
        if (apparel != null && apparel.apparel != null && apparel.modContentPack == Content)
            yield return apparel;
    }

    public override void WriteSettings() => LillyRandomApparelMod.SaveSettings();
}
