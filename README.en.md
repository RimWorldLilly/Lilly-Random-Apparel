# Lilly Random Apparel

A random apparel mod for RimWorld 1.7. Lilly Framework and Harmony 3.0 are required dependencies. Lilly Apparel Layer Manager is optional and supplies conditional render metadata only when installed.

## Independent ownership

- Owns its random apparel Def and abstract apparel base.
- Owns a dedicated apparel layer, storage category, and manual unpowered tailoring bench.
- Optionally uses Lilly Apparel Layer Manager's ThingDef extension for upper/lower torso coverage and Behind metadata when that Manager is installed.
- Lilly Framework 1.1.345 or later automatically attaches custom layers ending in _Overhead / _EyeCover to the head render node. The current default layer is Outer; use the suffix convention when adding headwear Defs.
- Owns per-preset random texture pools and per-item source appearance selection.
- On first launch after the split, migrates the former shared Lilly-Clothes tailoring-bench reference to the dedicated Random-Apparel bench in every preset while preserving other user-selected worktables.
- Uses Lilly Framework's common equipment settings and preset system for stats and recipe worktables.
- Lilly-Clothes is optional and is used only for its convenience texture-manager tab integration.

## Random texture manager

Open **Apparel settings and presets** from this mod's Mod Options, then select the **Texture Pool** tab. It has body-type and direction preview controls at the top, followed by four columns: a mod list, a ThingCategoryDef hierarchy matching the Target Picker category column, apparel and weapon source tiles, and a worn-layer filter. The category column shows parent and child categories as a tree and lists uncategorized items separately. Selecting a parent category also includes items assigned to its child categories. Apparel and weapons share each preset's texture pool, but each component selects sources matching its own equipment type. Each equipment preset stores its own source apparel pool.

The selection-state filter can show All, Selected, or Not selected source items. Selecting a worn-layer filter limits the grid to apparel; clearing the layer filter also shows weapons. Add/remove-all-visible actions affect only the current results after search, worn-layer, and selection-state filters. Tile clicks and bulk changes modify the active preset's temporary working list. Use the Framework footer's **Apply Current Tab** action to save the texture pool. Closing the window without applying discards pending edits. **Apply Enabled Tabs** applies only the common tabs selected in the right-click checklist; the custom Texture Pool tab is not part of that batch. Tiles use a selected-state highlight instead of a text status label, and their tooltips show the Def name, owning mod, and worn apparel layers. The layer filter lists only layers actually used by apparel in the currently selected mod and search results. It supports multiple selections; when one or more layers are selected, only apparel using at least one selected layer appears in the center grid. Changing the mod or search text clears the category and layer filter selections.

Body type and direction are preview-only. Changing a texture pool does not automatically alter existing items. To re-roll existing items, use **Change textures of existing random apparel** in Mod Options. After confirmation, the active preset's pool is used for random apparel on all currently loaded maps, including apparel worn or carried by pawns and apparel stored in containers. Items remain unchanged when no different compatible source is available.

## Common apparel settings and presets

Open **Apparel settings and presets** from Mod Options to display Lilly Framework's common Equipment Settings window.

- The Stats tab manages Stat Bases, Equipped Stat Factors, and Equipped Stat Offsets.
- The Recipe Worktables tab selects which worktables can craft this random apparel.
- The Texture Pool tab manages the source apparel list associated with the active preset. Switching presets switches the active pool as well.
- The preset manager supports multiple profiles. The Target Picker tab can assign apparel, accessories, and weapon Defs from other mods to the active preset. The candidate list starts with nothing selected, so targets must be explicitly selected before assignment.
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

## Optional Lilly Apparel Layer Manager metadata

- Optional integration only: About.xml may keep Lilly.ApparelLayerManager in loadAfter, but must not declare it in modDependencies. Every Manager extension li in Def XML must use `MayRequire="Lilly.ApparelLayerManager"`, so RimWorld ignores the extension when the Manager is absent. No C# compile-time or project reference is used.
- When the optional Manager is installed, LillyClothes_RandomTextureApparel declares TorsoUpper and TorsoLower and explicitly sets Behind to false. Without it, the apparel keeps its normal vanilla/Framework layer and body-part behavior.
- Areas are semantic metadata chosen by the mod author, not values inferred from texture pixels or body parts. The Manager's area-based occlusion behavior is not implemented yet, so this list does not currently hide other apparel.
- The existing LillyRandomApparel_Layer_Outer, bodyPartGroups, source-texture selection, and save data remain unchanged.

## Texture rendering

Each random apparel item stores its source apparel DefName. The pawn render node's four directional worn textures and ground/inventory icons use that same saved source. If a saved source Def disappears after a mod is removed or changed, or its worn/item texture files are missing, the component automatically selects and saves another usable apparel source from the preset pool assigned to that item. If no replacement is available, it stops referencing the broken path and falls back to the target equipment's original graphic. Valid existing source selections are not changed just because the texture pool is edited. The existing-equipment re-roll command processes apparel and weapon components together and invalidates the render cache of pawns wearing changed apparel.

## Render diagnostic logs

Successful texture application, expected vanilla fallback, matching render caches, and correctly registered Harmony patches are silent. Logs are reserved for actionable problems: `WORN_GETTER_GRAPHIC_NULL`, `WORN_RENDER FALLBACK`, `RENDER_CACHE MISMATCH`, `ITEM_GRAPHIC FALLBACK`, or a required patch missing. Repeated warnings for the same apparel item and failure state are suppressed.

When `Lilly-Apparel-Layer-Manager` applies layer ordering, it refreshes worn-apparel sorting and the pawn render tree. Random Apparel now uses a last-priority render-node Postfix so the per-item saved source remains the final worn graphic after that refresh.

## Target picker and automatic component registration

The Lilly Framework **Target Picker** tab uses the shared four-column Mod / ThingCategory / Def tile / covered-parts selector. The item grid uses the same Framework All / Checked / Unchecked filter and left-side checkboxes as other Framework lists. It supports apparel and accessories as well as weapons. Defs that already contain a random-texture component are marked as required selections and cannot be cleared. This includes this mod's own `LillyClothes_RandomTextureApparel` random-apparel Def. Other candidates start unselected and must be chosen explicitly. Use **Assign Targets to Active Preset** in the footer to add the matching component to each selected Def.

- Apparel and accessory Defs receive `RandomTextureCompProperties`.
- Weapon Defs receive `RandomTextureWeaponCompProperties`.

This picker controls which Defs are assigned to a preset. The actual targets for common Stats and Recipe Worktables application remain this mod's original random-apparel template Def, so assigning an external item does not cause those common settings to overwrite its stats or recipes.

When a Def is unassigned, its preset-managed component remains attached but becomes inactive. Reassigning it enables the component again. Existing map items are also checked so missing components can be added to items created before assignment.

Accessories registered by RimWorld as Apparel use the apparel component. Their category placement follows the ThingCategoryDef membership provided by their owning mod.

## Using components directly from other mods

A consumer mod that does not use the Target Picker can add the matching component directly to an existing ThingDef comps list.

Apparel and accessories:
```xml
<comps>
  <li Class="Lilly.RandomApparel.RandomTextureCompProperties" />
</comps>
```

Weapons:
```xml
<comps>
  <li Class="Lilly.RandomApparel.RandomTextureWeaponCompProperties" />
</comps>
```

When a ThingDef already has a `comps` list, add only the `li` entry and do not create a duplicate block. The consumer mod must declare Lilly.RandomApparel as a required dependency in About.xml and load after Random-Apparel.

Components added explicitly through XML use the active Random-Apparel preset's texture pool. Components inserted by the Target Picker use the pool of the preset assigned to that Def. The apparel component selects only apparel sources; the weapon component selects only weapon sources.

Each created item saves its selected source DefName. Apparel replaces the four directional worn graphics and its ground/inventory graphics. Weapons use the source weapon's GraphicData for ground, inventory, and pawn-held graphics. The target Def's apparel layers, body-part coverage, stats, recipes, and gameplay settings are not changed.

The Mod Options command **Re-roll existing random-texture equipment** can re-roll both component types. It searches currently loaded maps recursively, including pawn equipment, inventories, storage, and nested containers. Preset-managed items use the texture pool assigned to their target Def.

## Lilly-Clothes integration

When Lilly-Clothes is also installed, its Apparel Preset Manager can optionally show a Random Apparel Texture tab. This shares only the texture-pool UI. Random apparel Defs, stats, crafting settings, workbench, and presets remain owned by this mod.

Existing item Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath are retained.

## Development

- RimWorld 1.7 only.
- .NET SDK 10.
- Build with the root Build.bat or .github/workflows/build.yml.
- References Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, and Lilly.Framework.dll.
- Lilly.ApparelLayerManager is optional. Its Def extension is guarded by MayRequire and no C# or build reference is required.
- For local builds, clone Lilly-Framework as a sibling directory next to this mod folder.

## License

GPL-3.0-only.
