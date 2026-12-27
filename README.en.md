# Lilly Random Apparel

A standalone random apparel mod for RimWorld 1.7.

## Independent ownership

- Owns its random apparel Def and abstract apparel base.
- Owns a dedicated apparel layer and storage category.
- Owns a dedicated manual tailoring bench. No electricity is required.
- Random apparel recipes are restricted to this mod's workbench.
- Owns the source texture pool and per-item source appearance selection data.
- Owns stat bases, equipped stat factors, and equipped stat offsets through its own stat settings window.
- Runs without Lilly-Clothes or Lilly Framework. Harmony is the only required code dependency.

## Random texture manager

Open **Manage random texture pool** from this mod's Mod Options. A body-type dropdown and four direction buttons share one top row. Changing either option refreshes the entire apparel tile grid. The manager supports mod filtering, search, and add/remove all visible actions.

Body type and direction are preview-only. They do not change the source pool or the selected source apparel saved on existing items.

## Stat settings

Open **Random apparel stat settings** from Mod Options to manage three independent groups:

- Stat Bases: overrides base stat values on the random apparel Def.
- Equipped Stat Factors: multiplies the selected stats of Pawns wearing this random apparel.
- Equipped Stat Offsets: sets the random apparel Def's equipped stat offset values.

Each setting is enabled by checkbox and accepts a numeric value. These changes apply only to this mod's random apparel Def.

## Crafting

- Dedicated workbench Def: LillyRandomApparel_TailoringBench
- Dedicated apparel layer: LillyRandomApparel_Layer_Outer
- Dedicated storage category: LillyRandomApparel_PresetCategory
- The legacy random apparel DefName LillyClothes_RandomTextureApparel is retained for save compatibility.
- Mod Options can register all Random Apparel Bills at its workbenches or remove those Bills from all workbenches.
- Each dedicated workbench has a gizmo to re-register its own Random Apparel Bills.

## Lilly-Clothes integration

When Lilly-Clothes is also installed, its Apparel Preset Manager can optionally show a Random Apparel Texture tab. This shares only the texture-pool UI. The random apparel Def, stats, crafting settings, workbench, and recipes remain owned by this mod.

Legacy texture-pool settings are imported from older Lilly-Clothes settings only when this mod's own pool has not yet been initialized. Existing item Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath are retained.

## Development

- RimWorld 1.7 only.
- .NET SDK 10.
- Build with the root Build.bat or .github/workflows/build.yml.
- References Assembly-CSharp.dll, UnityStubs.dll, and Harmony 3.0.
- Neither Lilly Framework nor Lilly-Clothes DLL is a build or runtime requirement.

## License

GPL-3.0-only.
