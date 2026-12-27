# Lilly Random Apparel

A random apparel mod for RimWorld 1.7. Lilly Framework is a required dependency.

## Independent ownership

- Owns its random apparel Def and abstract apparel base.
- Owns a dedicated apparel layer, storage category, and manual unpowered tailoring bench.
- Owns per-preset random texture pools and per-item source appearance selection.
- On first launch after the split, migrates the former shared Lilly-Clothes tailoring-bench reference to the dedicated Random-Apparel bench in every preset while preserving other user-selected worktables.
- Uses Lilly Framework's common equipment settings and preset system for stats and recipe worktables.
- Lilly-Clothes is optional and is used only for its convenience texture-manager tab integration.

## Random texture manager

Open **Apparel settings and presets** from this mod's Mod Options, then select the **Texture Pool** tab. It has body-type and direction preview controls at the top, a mod list on the left, apparel icon tiles in the center, and a worn-layer filter on the right. Each equipment preset stores its own source apparel pool.

The selection-state filter can show All, Selected, or Not selected apparel. Add/remove-all-visible actions affect only the current results after search, worn-layer, and selection-state filters. Tile clicks and bulk changes modify the active preset's temporary working list. **Apply** writes the list to that preset. **Cancel** or closing the Equipment Settings window discards pending edits. The layer filter supports multiple selections; when one or more layers are selected, only apparel using at least one selected layer appears in the center grid.

Body type and direction are preview-only. Changing a texture pool does not automatically alter existing items. To re-roll existing items, use **Change textures of existing random apparel** in Mod Options. After confirmation, the active preset's pool is used for random apparel on all currently loaded maps, including apparel worn or carried by pawns and apparel stored in containers. Items remain unchanged when no different compatible source is available.

## Common apparel settings and presets

Open **Apparel settings and presets** from Mod Options to display Lilly Framework's common Equipment Settings window.

- The Stats tab manages Stat Bases, Equipped Stat Factors, and Equipped Stat Offsets.
- The Recipe Worktables tab selects which worktables can craft this random apparel.
- The Texture Pool tab manages the source apparel list associated with the active preset. Switching presets switches the active pool as well.
- The preset manager supports multiple profiles and target assignment to this mod's random apparel Def.
- The preset library is stored in this mod's ModSettings, not in Lilly-Clothes.

Existing standalone stat settings are migrated once into the default preset. Enabled Stat Base, Equipped Factor, and Equipped Offset values are migrated as Framework SetValue entries; disabled entries remain unchanged.

## Crafting

- Dedicated workbench Def: LillyRandomApparel_TailoringBench
- Dedicated apparel layer: LillyRandomApparel_Layer_Outer
- The mod explicitly supplies its dedicated tailoring bench to the Framework worktable selector through IEquipmentSettingsWorktableProvider.
- Dedicated storage category: LillyRandomApparel_PresetCategory
- The legacy random apparel DefName LillyClothes_RandomTextureApparel is retained for save compatibility.
- The dedicated tailoring bench is the default recipe user. Add or change worktables in the Framework's Recipe Worktables tab.
- Worktable selection synchronizes recipeMaker.recipeUsers and implied RecipeDefs. It does not bulk-add or remove Bills from existing workbench BillStacks.

## Texture rendering

Each random apparel item stores its source apparel DefName. The pawn render node's four directional worn textures and ground/inventory icons use that same saved source. The existing-apparel re-roll command also invalidates the render cache of pawns wearing changed items. Editing the texture pool alone does not change existing selections.

## Render diagnostic logs

At startup, `[Lilly Random Apparel][TextureTrace] PATCH_TARGET` entries report whether the RimWorld 1.7 render-node methods are patched and list other Harmony owners on the same methods. When a random apparel render cache is rebuilt, `WORN_RENDER APPLIED` records the returned texture path, while `RENDER_CACHE MATCH` confirms the path retained by the PawnRenderNode. `RENDER_CACHE MISMATCH` warns that the cached path differs from the selected source. Ground and inventory icon updates are tracked separately through `ITEM_GRAPHIC`. These messages are emitted when graphics are generated or the render cache is rebuilt, not on every frame.

When `Lilly-Apparel-Layer-Manager` applies layer ordering, it refreshes worn-apparel sorting and the pawn render tree. Random Apparel now uses a last-priority render-node Postfix so the per-item saved source remains the final worn graphic after that refresh.

## Using the component from other apparel mods

Other apparel mods can opt their own apparel Defs into Random-Apparel's random texture system. The public `RandomTextureCompProperties` and `RandomTextureComp` classes are intended for this integration.

Add this entry to the existing `comps` list of the target apparel ThingDef:

```xml
<comps>
  <li Class="Lilly.RandomApparel.RandomTextureCompProperties" />
</comps>
```

When the ThingDef already has a `comps` list, add only the `li` entry to that list; do not create a duplicate `comps` node. The external apparel mod must declare `Lilly.RandomApparel` as a required dependency in its About.xml and load after Random-Apparel.

When an item is created, the component selects and saves one source apparel Def from the currently active Random-Apparel preset's texture pool. The saved source supplies the four directional worn graphics and the ground/inventory item graphics. External apparel shares the active Random-Apparel texture pool.

The external apparel Def keeps its own layers, body-part coverage, stats, recipes, label, and other gameplay settings. Only its visual graphics are replaced. Add compatible source apparel to the texture pool. A compatible source must be apparel with a wornGraphicPath and graphicData. A component-enabled apparel item is excluded from selecting its own Def as its source.

The Mod Options command **Change textures of existing component-enabled apparel** can also re-roll existing items on all currently loaded maps, including apparel worn or carried by pawns and apparel held in storage or nested containers.

## Lilly-Clothes integration

When Lilly-Clothes is also installed, its Apparel Preset Manager can optionally show a Random Apparel Texture tab. This shares only the texture-pool UI. Random apparel Defs, stats, crafting settings, workbench, and presets remain owned by this mod.

Existing item Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath are retained.

## Development

- RimWorld 1.7 only.
- .NET SDK 10.
- Build with the root Build.bat or .github/workflows/build.yml.
- References Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, and Lilly.Framework.dll.
- For local builds, clone Lilly-Framework as a sibling directory next to this mod folder.

## License

GPL-3.0-only.
