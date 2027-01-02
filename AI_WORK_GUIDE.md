# AI Work Guide — Lilly Random Apparel

## Ownership and dependencies

- Target RimWorld 1.7 only.
- PackageId: Lilly.RandomApparel.
- Required dependencies: Lilly.Framework and Harmony 3.0. Framework is required at runtime and compile time. Lilly.ApparelLayerManager is optional and may only provide conditional Def metadata; do not add it to modDependencies or project references.
- This mod owns the random apparel ThingDef, abstract apparel base, apparel layer, storage category, dedicated tailoring bench, per-preset random source pools, per-item appearance data, and its own Framework preset library.
- InitializeSettings performs a one-time preset migration from the former shared Lilly-Clothes_TailoringBench reference to LillyRandomApparel_TailoringBench. It changes only that old name and preserves other selected worktables.
- Optional Lilly-Clothes integration is texture-pool UI only. Lilly-Clothes may wrap RandomApparelSettingsTabProvider.DrawPanel(Rect) through its own Framework custom-tab API.
- Never use the Lilly-Clothes preset library for this mod's own settings.

## Def and save identity

- Keep the legacy random apparel DefName LillyClothes_RandomTextureApparel for saved item compatibility.
- Keep ThingComp Scribe keys lillyRandomTextureSourceDefName and lillyRandomTexturePath stable.
- New independent DefNames use the LillyRandomApparel_ prefix: abstract apparel base, layer, category, and tailoring bench.
- The random apparel Def must inherit from this repository's own LillyRandomApparel_ClothingBase.
- When adding a head-attached custom apparel layer, end its DefName with `_Overhead` or `_EyeCover` and use Lilly Framework 1.1.345 or later. Framework handles the global render-node redirection; do not add a consumer Harmony transpiler. Use `EquipmentApparelLayerUtility.IsHeadAttachedLayer(layer)` for code-level classification. The current `Apparel_Layers.xml` defines only `LillyRandomApparel_Layer_Outer`.
- Its XML recipeUsers default remains LillyRandomApparel_TailoringBench.

## Apparel Layer Manager integration

- Lilly.ApparelLayerManager is optional. It may remain in About.xml loadAfter, but never in modDependencies. Every XML li referencing a Manager class must carry `MayRequire="Lilly.ApparelLayerManager"` so the extension is skipped safely when the mod is absent. Do not add a C# using, assembly reference, or build-workflow checkout for it.
- When the optional Manager is installed, the concrete LillyClothes_RandomTextureApparel ThingDef conditionally declares Lilly.ApparelLayerManager.ApparelRenderCoverageExtension with TorsoUpper and TorsoLower areas and explicit Behind=false. The vanilla/Framework apparel Def behavior must remain valid without this extension.
- Keep the current LillyRandomApparel_Layer_Outer, bodyPartGroups, comps, worn graphic path, and saved item texture-selection behavior unchanged unless a separate requirement explicitly changes them.
- Coverage areas are author-defined semantic metadata. Do not claim texture/body-part inference or active area occlusion; the Manager guide states that area-based occlusion is not implemented yet.
- Behind=false is intentional: the generic outer-body apparel is rendered in front of the base pawn graphic. Do not omit the field, because an omitted C# bool would default to false but would make the intended public XML contract less explicit.

## Framework equipment settings

- Use EquipmentSettingsPresetHostBase and EquipmentSettingsWindow.
- Persist EquipmentPresetLibrary in this mod's RandomApparelSettings.
- `GetTargets()` remains limited to this mod's random apparel template Def because the common Stats and Recipe Worktables tabs must not apply to external targets. The host separately implements `IEquipmentSettingsTargetPickerProvider.GetTargetPickerTargets()` to list supported `ThingDef.IsApparel` and `ThingDef.IsWeapon` targets across loaded mods. Do not exclude `LillyClothes_RandomTextureApparel`: its existing RandomTextureComp is a valid TargetPicker candidate.
- Set `SelectAllTargetsByDefault => false` so first use does not connect every ordinary candidate to a preset.
- Implement `IEquipmentSettingsTargetPickerRequiredSelectionProvider.GetRequiredTargetPickerTargets()` to provide supported Defs that already contain the matching RandomTextureCompProperties or RandomTextureWeaponCompProperties. Framework keeps these component-backed candidates checked and prevents them being cleared, including XML-integrated targets and this mod's own random-apparel Def.
- Enable only EquipmentSettingsFeatures.Stats and EquipmentSettingsFeatures.RecipeWorktables.
- Use the Framework profile for Stat Base, Equipped Stat Factor, Equipped Stat Offset, and recipe worktable settings.
- Migrate pre-Framework stat settings once into the default Framework preset. Preserve legacy ModSettings fields and Scribe keys for this migration.
- Framework manages stat snapshots, factor extensions, implied RecipeDef synchronization, and worktable selection.
- Do not apply a separate RandomApparelStatFactorsExtension or a separate stat-factor Harmony patch.

## Crafting ownership

- Own the abstract apparel base and dedicated LillyRandomApparel_TailoringBench Def.
- Keep the workbench manual, unpowered, 1x1, bill-enabled, and linkable to Tool Cabinets.
- The host implements IEquipmentSettingsTargetPickerProvider and IEquipmentSettingsTargetPickerRequiredSelectionProvider for preset candidates and mandatory component-backed targets, plus IEquipmentSettingsWorktableProvider for its dedicated bench. `WriteSettings()` calls RandomTextureTargetComponentManager.SyncPresetManagedComponents before saving, so newly assigned candidates receive their type-specific component. Common settings Apply targets remain only the random apparel template.
- Register a dedicated WorkGiverDef for the tailoring bench: use WorkGiver_DoBill, set workType to Tailoring, and include LillyRandomApparel_TailoringBench in fixedBillGiverDefs. recipeMaker.recipeUsers alone does not register the pawn's work type or make the bench discoverable to the bill WorkGiver.
- The Framework Recipe Worktables tab controls recipeMaker.recipeUsers for this mod's apparel Def.
- Do not add global or per-workbench BillStack registration/removal buttons or gizmos.
- Framework worktable selection changes valid recipe users and implied recipes only; it must not bulk-mutate existing BillStacks.

## Texture-pool UI

- RandomApparelSettingsTabProvider.DrawPanel(Rect) renders the active-preset texture-pool UI for the optional Lilly-Clothes tab and saves live changes to that preset.
- RandomApparelSettingsTabProvider.DrawEditorPanel(Rect, List<string>) renders a caller-owned working list and never saves it.
- RandomApparelFrameworkSettingsHost registers the Texture Pool tab after Recipe Worktables with EquipmentSettingsTab(useFrameworkScroll: false).
- The Framework settings-window lifecycle callbacks create and discard a working copy. The custom tab uses the EquipmentSettingsTab constructor overload with `ApplyTexturePoolTab` as its fourth argument. The callback writes the working list into its associated active preset when the shared Framework footer's Apply Current Tab action is used. Closing the window without applying discards pending edits. Do not add a duplicate tab-local Apply or Cancel footer. The common Apply Enabled Tabs batch and right-click checklist do not include custom tabs.
- RandomApparelSettings migrates the legacy global SourceDefNames list into the default Framework preset exactly once. New presets start with a copy of the default preset's pool.
- The standalone RandomApparelTexturePoolWindow has been removed.
- Use an enlarged four-pane layout: mod list, ThingCategoryDef hierarchy, apparel tile grid, and worn-layer filter from left to right. Match the Framework Target Picker category column: include ancestor categories, show parent/child nesting, and provide an Uncategorized row.
- Category and layer filters are view-only and use the current mod/search candidate set. A selected parent category includes targets assigned to its descendants. Layer choices are collected from apparel in that same candidate set; changing the mod or search clears both category and layer selections. Layer filters can select multiple ApparelLayerDefs; an empty layer selection shows all compatible apparel.
- Keep the body-type dropdown and four direction buttons on one horizontal top row.
- Tile clicks and add/remove-all-visible actions change only the supplied working list; save only in the live integration view or on standalone Apply.
- Apparel tiles are click surfaces with selected-state highlighting; do not add child checkboxes.
- Keep row virtualization. Do not create per-item button objects for every Def.
- Provide an apparel-pool state filter for All, Selected, and Not selected. Bulk add/remove affects only the currently filtered visible items.
- Body-type lookup tries the selected body type, then Thin, then the unsuffixed path.

## External equipment component API

- RandomTextureCompProperties / RandomTextureComp are public Apparel integration types. RandomTextureWeaponCompProperties / RandomTextureWeaponComp are public Weapon integration types.
- Apparel and accessory Defs opt in with `<li Class="Lilly.RandomApparel.RandomTextureCompProperties" />`; weapon Defs opt in with `<li Class="Lilly.RandomApparel.RandomTextureWeaponCompProperties" />` in the existing comps list.
- The consumer mod must declare a dependency on packageId Lilly.RandomApparel and load after Random-Apparel so the component type is available during Def loading.
- All active Apparel Things with RandomTextureComp and all active weapon Things with RandomTextureWeaponComp are eligible. Never gate these render paths or existing-item re-roll by the legacy LillyClothes_RandomTextureApparel DefName. Preset-managed comps are active only while their ThingDef is assigned to a preset.
- Each created target item stores its selected source apparel DefName in its own Scribe data. Use the active Random-Apparel preset's shared source texture pool. Do not change the target item's apparel properties, layers, body-part coverage, stats, recipes, or labels.
- Exclude the target item's own ThingDef from its source candidates. Source candidates must pass IsCompatibleSource.
- Existing-item re-roll scans loaded maps with both ThingRequestGroup.Apparel and ThingRequestGroup.Weapon, including nested pawn inventories and storage via ThingOwnerUtility.GetAllThingsRecursively. Preset-managed items use the texture pool of their assigned preset; XML components use the active preset. Invalidate every affected apparel wearer once after updating.
- Public integration documentation belongs in About.xml and both localized README files, including dependency/load-order requirements and the XML component snippet.

## Target Picker and preset-managed components

- Implement the Framework `IEquipmentSettingsTargetPickerProvider` on the preset host. `GetTargetPickerTargets()` enumerates compatible Apparel and Weapon ThingDefs, excluding this mod's random-template Def.
- Set `SelectAllTargetsByDefault => false` because this list contains Defs from all loaded mods. The user must explicitly select candidates before assigning them to the active preset.
- Keep `GetTargets()` limited to the random-apparel template Def; it is the separate common-settings Apply list. Do not allow TargetPicker candidates to flow into Stats or Recipe Worktables Apply.
- After preset assignment, `SyncPresetManagedComponents()` inserts RandomTextureCompProperties on Apparel Defs or RandomTextureWeaponCompProperties on Weapon Defs. It also attaches missing comps to existing map items. A preset-managed component remains attached after unassignment but IsActive returns false; reassignment reactivates it.
- RandomTextureComp reads the assigned preset's apparel source list; RandomTextureWeaponComp reads the assigned preset's weapon source list. Both lists live in the same per-preset source pool UI but apply strict type filtering.
- Accessories represented by `ThingDef.IsApparel` use the Apparel component. Do not infer accessory type using label strings; category display follows the Def's ThingCategory membership.
- External XML components have `presetManaged=false` and use the current active preset. Require the external mod to declare Lilly.RandomApparel and load after it.
- Do not delete an existing target Def's `comps` list or overwrite other comp properties. Add or reuse only the matching component properties type.

## Random texture rendering

- RandomTextureComp stores one source apparel DefName per created item.
- `PostExposeData()` restores Scribe fields only. Never run `EnsureSelection`, `ContentFinder`, `GraphicDatabase`, or texture-availability checks from `PostLoadInit`, because save loading can execute on a background thread. Queue Apparel and Weapon validation through `LongEventHandler.ExecuteWhenFinished` and validate after the loading long event finishes on the main thread. Keep the queue thread-safe and isolate failures per item.
- Keep a valid source Def selection fixed for that item after creation and save/load. Exception: on load, if the saved source Def no longer exists or its required worn/item texture assets are missing, automatically select and save a usable replacement from that item's configured preset pool. If none exists, clear the stale source and leave the target's original graphic in place. Do not reroll valid selections merely because the pool changes.
- The Mod Options re-roll command uses the active preset's compatible texture pool and scans all currently loaded maps recursively with ThingOwnerUtility, including pawn apparel/inventory and nested storage containers. It does not change the pool or items on unloaded world locations.
- Apply the same selected source appearance to both ApparelGraphicRecordGetter.TryGetGraphicApparel and Thing.Graphic.
- For worn graphics use the source apparel wornGraphicPath and body-type suffix resolution. Verify the directional assets exist before accepting a source; prefer the current body-type path, then Thin, then the generic path. If no complete set exists, replace the source from the assigned preset pool instead of returning a known missing path.
- Patch RimWorld 1.7 PawnRenderNode_Apparel.GraphicsFor with a last-priority Postfix, not a Prefix. A competing Prefix may skip the original iterator, and another Postfix may replace its result. The saved per-item source must be assigned after those patches.
- Inspect PawnRenderNode.EnsureInitialized only when its private initialized flag is false or RecacheRequested is true. Compare the final node Graphics paths with the selected source's expected worn path. Keep successful APPLIED and MATCH states silent; emit warnings only for FALLBACK or MISMATCH state changes, deduplicated per apparel and pawn.
- At startup report Harmony registration and external patch owners for GraphicsFor, EnsureInitialized, ApparelGraphicRecordGetter.TryGetGraphicApparel, and Thing.Graphic. Keep successful hot render/cache paths silent so portrait and colonist-bar redraws do not flood the log.
- For ground/inventory item graphics use sourceDef.graphicData.texPath, falling back to source apparel wornGraphicPath.
- Do not mutate the shared random apparel ThingDef graphics per item.

## Build and logging

- Use .NET SDK 10 and Source/LillyRandomApparel.csproj.
- In PowerShell build checks, prefer `git merge-base <sourceCommit> <dllCommit>` and compare its returned SHA with `<sourceCommit>` to determine whether the DLL includes the latest C# sources. Avoid `git merge-base --is-ancestor` here because its expected exit code 1 can become the script's final process exit code even when the branch correctly decides to build.
- Reference Assembly-CSharp.dll, UnityStubs.dll, Harmony 3.0, and Lilly.Framework.dll.
- Build paths must be relative to the mod root. Do not hardcode a drive letter.
- Check out Lilly-Framework and build against its current Assemblies/Lilly.Framework.dll.
- Use RimWorld/Harmony/RimWorks logging. Avoid per-frame/per-draw spam and routine success INFO messages. Successful WORN_GETTER interception, expected vanilla fallback, successful Harmony patch registration, WORN_RENDER application, cache matches, and item-graphic application must remain silent. Log warnings only for graphic creation failures, render fallbacks, cache mismatches, item-graphic fallbacks, or missing required patches. Deduplicate repeated warnings by item and failure state. Never replace the last-priority GraphicsFor Postfix with a Prefix.
- Report compilation, generated DLL commit, and in-game runtime verification as distinct states.
