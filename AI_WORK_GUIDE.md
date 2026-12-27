# AI Work Guide — Lilly Random Apparel

## Ownership and dependencies

- Target RimWorld 1.7 only.
- PackageId: Lilly.RandomApparel.
- This mod independently owns the random apparel ThingDef, abstract apparel base, apparel layer, storage category, tailoring workbench, implied recipes, source texture pool, per-item appearance data, and stat settings.
- Required code dependency: Harmony 3.0 only. Do not add hard compile-time or metadata dependencies on Lilly-Clothes or Lilly Framework.
- Optional Lilly-Clothes integration is texture-pool UI only. This provider must not reference Lilly Framework types. Lilly-Clothes may wrap its public DrawPanel(Rect) method through its own Framework custom-tab API.
- Lilly-Clothes must not apply its preset stats or recipe settings to this mod's apparel Def.

## Def and save identity

- Keep the legacy random apparel DefName LillyClothes_RandomTextureApparel for saved item compatibility.
- Keep ThingComp Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath stable.
- New independent DefNames use the LillyRandomApparel_ prefix: abstract apparel base, layer, category, and tailoring bench.
- The random apparel Def must inherit from this repository's own LillyRandomApparel_ClothingBase, never from LillyClothes_ClothingBase.
- The Def recipeUsers list must contain only LillyRandomApparel_TailoringBench.

## Texture selection

- Store the chosen source DefName on each created apparel item. Do not reroll during rendering or after a save reload.
- Source Defs must have ApparelProperties, GraphicData, and a worn graphic path.
- Exclude this mod's random apparel Def and vanilla Overhead last-layer items.
- Only borrow source worn texture path, source draw size, and apparel instance draw color. Never copy source stats, materials, recipes, apparel layers, body coverage, or comps.
- Keep the old Scribe keys for migration.

## Texture-pool UI

- RandomApparelSettingsTabProvider.DrawPanel(Rect) renders the same texture-pool UI in this mod's standalone window and in an optional Lilly-Clothes preset tab.
- This assembly must not reference Lilly Framework types.
- Keep the body-type dropdown and four direction buttons on one horizontal top row.
- Changing body type or direction refreshes the entire apparel tile list.
- Keep the left mod filter and right apparel tile grid, with search and add/remove all visible actions.
- Apparel tiles are click surfaces with a clear selected-state highlight; do not add child checkboxes.
- Keep row virtualization. Do not create per-item button objects for every Def.
- Body-type lookup tries the selected body type, then Thin, then the unsuffixed path.
- Missing textures fall back to the source Def icon.

## Independent stat configuration

- RandomApparelSettings owns Stat Base, Equipped Stat Factor, and Equipped Stat Offset lists.
- RandomApparelStatApplier may mutate only the random apparel Def whose PackageId is Lilly.RandomApparel and DefName is LillyClothes_RandomTextureApparel.
- Capture original StatBases and EquippedStatOffsets before the first mutation, restore them before each re-apply, then apply enabled settings.
- Use a RandomApparel-specific DefModExtension and StatWorker patch for Equipped Stat Factors.
- The factor patch must affect only this mod's random apparel when worn.
- Never edit stats on vanilla apparel or other mods' apparel.

## Crafting ownership

- Own the abstract apparel base and dedicated LillyRandomApparel_TailoringBench Def.
- Keep the workbench manual, unpowered, 1x1, bill-enabled, and linkable to Tool Cabinets.
- Recipes must be generated from the random apparel's own recipeMaker and restricted to this mod's workbench.
- Bill registration/removal must identify only recipes whose products are this mod's random apparel. Never remove Bills owned by another mod.
- The workbench gizmo re-registers this mod's Bills on that workbench only.

## Build and logging

- Use .NET SDK 10 and Source/LillyRandomApparel.csproj.
- RimWorld references come from RimWorldModBase dll: Assembly-CSharp.dll, UnityStubs.dll, and Harmony 3.0.
- Build paths must be relative to the mod root. Do not hardcode a drive letter.
- Use RimWorld/Harmony/RimWorks logging. Avoid per-item logging in rendering code.
- Report compilation, generated DLL commit, and in-game runtime verification as distinct states.
