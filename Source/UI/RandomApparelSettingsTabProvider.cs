using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.Core;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

public static class RandomApparelSettingsTabProvider
{
    private const float ModPaneWidth = 210f;
    private const float CategoryPaneWidth = 190f;
    private const float LayerPaneWidth = 230f;
    private const string AllTexturePoolCategoriesKey = "__ALL_TEXTURE_POOL_CATEGORIES__";
    private const string UncategorizedTexturePoolCategoriesKey = "__UNCATEGORIZED_TEXTURE_POOL_CATEGORIES__";
    private const float PaneGap = 8f;
    private const float TileGap = 6f;
    private const float TileHeight = 122f;
    private const float MinimumTileWidth = 118f;

    private static Vector2 modScroll;
    private static Vector2 categoryScroll;
    private static Vector2 apparelScroll;
    private static Vector2 layerScroll;
    private static string modSearch = string.Empty;
    private static string apparelSearch = string.Empty;
    private static string selectedModName = string.Empty;
    private static string selectedCategoryKey = AllTexturePoolCategoriesKey;
    private static readonly HashSet<string> collapsedCategoryNames = new(StringComparer.Ordinal);
    private static readonly Dictionary<ThingDef, HashSet<string>> texturePoolCategoryKeysByDef = new();
    private static readonly Dictionary<string, ThingCategoryDef> texturePoolCategoriesByKey =
        new(StringComparer.Ordinal);
    private static bool texturePoolCategoryCacheInitialized;

    private sealed class TexturePoolCategoryTreeRow
    {
        public string Key;
        public string Label;
        public int Depth;
        public bool HasChildren;
    }

    private enum TexturePoolFilter
    {
        All,
        Selected,
        NotSelected
    }

    private static TexturePoolFilter texturePoolFilter = TexturePoolFilter.All;
    private static string selectedBodyTypeName = "Thin";
    private static Rot4 previewDirection = Rot4.South;
    private static readonly HashSet<string> selectedLayerNames = new(StringComparer.Ordinal);
    private static List<ThingDef> cachedAllApparel;

    // Live shared view used by the optional Lilly-Clothes integration tab.
    public static void DrawPanel(Rect rect)
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
        {
            Widgets.Label(rect, "LillyRandomApparel_SettingsUnavailable".Translate());
            return;
        }

        RandomApparelTexturePoolPreset pool = settings.GetActiveTexturePoolPreset();
        DrawPanel(rect, pool.SourceDefNames, true);
    }

    // Standalone window view: edits a private working copy and never saves it.
    public static void DrawEditorPanel(Rect rect, List<string> workingPool)
    {
        if (LillyRandomApparelMod.Settings == null || workingPool == null)
        {
            Widgets.Label(rect, "LillyRandomApparel_SettingsUnavailable".Translate());
            return;
        }

        DrawPanel(rect, workingPool, false);
    }

    private static void DrawPanel(Rect rect, List<string> sourceDefNames, bool saveImmediately)
    {
        Rect content = rect.ContractedBy(4f);
        DrawPreviewControls(new Rect(content.x, content.y, content.width, 30f));
        DrawApparelSearch(new Rect(content.x, content.y + 35f, content.width, 26f));

        float bodyY = content.y + 67f;
        float bodyHeight = content.yMax - bodyY;
        float availableSideWidth = Mathf.Max(0f,
            content.width - 240f - PaneGap * 3f);
        float preferredSideWidth = ModPaneWidth + CategoryPaneWidth + LayerPaneWidth;
        float sideScale = preferredSideWidth > 0f
            ? Mathf.Min(1f, availableSideWidth / preferredSideWidth)
            : 1f;
        float modWidth = ModPaneWidth * sideScale;
        float categoryWidth = CategoryPaneWidth * sideScale;
        float layerWidth = LayerPaneWidth * sideScale;

        Rect modRect = new(content.x, bodyY, modWidth, bodyHeight);
        Rect categoryRect = new(modRect.xMax + PaneGap, bodyY, categoryWidth, bodyHeight);
        Rect layerRect = new(content.xMax - layerWidth, bodyY, layerWidth, bodyHeight);
        Rect apparelRect = new(
            categoryRect.xMax + PaneGap, bodyY,
            Mathf.Max(0f, layerRect.x - categoryRect.xMax - PaneGap * 2f), bodyHeight);

        DrawModPane(modRect);
        List<ThingDef> searchTargets = GetApparelForSelectedMod()
            .Where(def => MatchesSearch(def, apparelSearch))
            .ToList();
        DrawCategoryPane(categoryRect, searchTargets, sourceDefNames);
        DrawApparelPane(apparelRect, searchTargets, sourceDefNames, saveImmediately);
        DrawLayerPane(layerRect, searchTargets);
    }

    private static void DrawPreviewControls(Rect rect)
    {
        float x = rect.x;
        const float gap = 6f;
        const float bodyLabelWidth = 45f;
        const float bodyButtonWidth = 175f;
        const float directionLabelWidth = 68f;

        Widgets.Label(new Rect(x, rect.y, bodyLabelWidth, rect.height),
            "LillyRandomApparel_BodyType".Translate());
        x += bodyLabelWidth + gap;

        BodyTypeDef bodyType = GetSelectedBodyType();
        Rect bodyButton = new(x, rect.y, bodyButtonWidth, rect.height);
        if (Widgets.ButtonText(bodyButton, GetBodyTypeLabel(bodyType) + "  ▼"))
        {
            List<FloatMenuOption> options = DefDatabase<BodyTypeDef>.AllDefsListForReading
                .OrderBy(GetBodyTypeLabel, StringComparer.OrdinalIgnoreCase)
                .Select(def => new FloatMenuOption(GetBodyTypeLabel(def),
                    () => selectedBodyTypeName = def.defName))
                .ToList();
            Find.WindowStack.Add(new FloatMenu(options));
        }
        x = bodyButton.xMax + 16f;

        Widgets.Label(new Rect(x, rect.y, directionLabelWidth, rect.height),
            "LillyRandomApparel_Direction".Translate());
        x += directionLabelWidth + gap;

        Rot4[] directions = { Rot4.North, Rot4.East, Rot4.South, Rot4.West };
        string[] labels =
        {
            "LillyRandomApparel_North".Translate(),
            "LillyRandomApparel_East".Translate(),
            "LillyRandomApparel_South".Translate(),
            "LillyRandomApparel_West".Translate()
        };

        float availableWidth = Mathf.Max(220f, rect.xMax - x);
        const float buttonGap = 4f;
        float buttonWidth = Mathf.Min(110f, (availableWidth - buttonGap * 3f) / 4f);
        for (int i = 0; i < directions.Length; i++)
        {
            Rect button = new(x + i * (buttonWidth + buttonGap),
                rect.y, buttonWidth, rect.height);
            if (previewDirection == directions[i])
                Widgets.DrawHighlightSelected(button);
            if (Widgets.ButtonText(button, labels[i]))
                previewDirection = directions[i];
        }
    }

    private static string GetBodyTypeLabel(BodyTypeDef bodyType)
    {
        if (bodyType == null)
            return "Thin";

        string label = bodyType.LabelCap.ToString();
        if (string.IsNullOrWhiteSpace(label)
            || string.Equals(label, "Miss label", StringComparison.OrdinalIgnoreCase))
            label = bodyType.defName;

        return string.IsNullOrWhiteSpace(label) ? "Thin" : label;
    }

    private static BodyTypeDef GetSelectedBodyType()
    {
        BodyTypeDef selected = DefDatabase<BodyTypeDef>.GetNamedSilentFail(selectedBodyTypeName);
        if (selected != null)
            return selected;

        selected = BodyTypeDefOf.Thin;
        selectedBodyTypeName = selected?.defName ?? "Thin";
        return selected;
    }

    private static void DrawApparelSearch(Rect rect)
    {
        Widgets.Label(new Rect(rect.x, rect.y, 58f, rect.height),
            "LillyRandomApparel_SearchLabel".Translate());

        string previousSearch = apparelSearch ?? string.Empty;
        apparelSearch = Widgets.TextField(
            new Rect(rect.x + 62f, rect.y, Mathf.Max(0f, rect.width - 62f), rect.height),
            previousSearch);

        if (!string.Equals(previousSearch, apparelSearch, StringComparison.Ordinal))
        {
            selectedCategoryKey = AllTexturePoolCategoriesKey;
            selectedLayerNames.Clear();
            categoryScroll = Vector2.zero;
            apparelScroll = Vector2.zero;
            layerScroll = Vector2.zero;
        }
    }

    private static void DrawModPane(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect content = rect.ContractedBy(8f);
        Widgets.Label(new Rect(content.x, content.y, content.width, 24f),
            "LillyRandomApparel_ModSearch".Translate());
        modSearch = Widgets.TextField(
            new Rect(content.x, content.y + 25f, content.width, 26f),
            modSearch ?? string.Empty);

        List<string> modNames = GetAllApparel()
            .Select(GetModName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToList();
        List<string> visibleMods = modNames
            .Where(name => string.IsNullOrWhiteSpace(modSearch)
                || name.IndexOf(modSearch, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();

        Rect listRect = new(content.x, content.y + 58f,
            content.width, content.height - 58f);
        const float rowHeight = 32f;
        Rect viewRect = new(0f, 0f, listRect.width - 16f,
            Mathf.Max(listRect.height, (visibleMods.Count + 1) * rowHeight));
        Widgets.BeginScrollView(listRect, ref modScroll, viewRect);

        DrawModEntry(new Rect(0f, 0f, viewRect.width, rowHeight - 2f),
            string.Empty, "LillyRandomApparel_AllMods".Translate());

        for (int i = 0; i < visibleMods.Count; i++)
        {
            DrawModEntry(new Rect(0f, (i + 1) * rowHeight,
                viewRect.width, rowHeight - 2f), visibleMods[i], visibleMods[i]);
        }
        Widgets.EndScrollView();
    }

    private static void DrawModEntry(Rect rect, string modName, string label)
    {
        bool selected = string.Equals(
            selectedModName, modName, StringComparison.OrdinalIgnoreCase);
        if (selected)
            Widgets.DrawHighlightSelected(rect);

        Widgets.Label(new Rect(rect.x + 6f, rect.y, rect.width - 12f, rect.height), label);
        if (Widgets.ButtonInvisible(rect))
        {
            selectedModName = modName;
            selectedCategoryKey = AllTexturePoolCategoriesKey;
            selectedLayerNames.Clear();
            categoryScroll = Vector2.zero;
            apparelScroll = Vector2.zero;
            layerScroll = Vector2.zero;
        }
    }

    private static void DrawCategoryPane(
        Rect rect, List<ThingDef> searchTargets, List<string> sourceDefNames)
    {
        Widgets.DrawMenuSection(rect);
        Rect content = rect.ContractedBy(4f);
        Widgets.Label(new Rect(content.x, content.y, content.width, 22f),
            "LillyFramework_TargetPickerCategories".Translate());

        EnsureTexturePoolCategoryCache();
        HashSet<string> availableCategoryKeys = new(StringComparer.Ordinal);
        bool hasUncategorized = false;
        foreach (ThingDef target in searchTargets ?? new List<ThingDef>())
        {
            if (!texturePoolCategoryKeysByDef.TryGetValue(
                target, out HashSet<string> categoryKeys) || categoryKeys.Count == 0)
            {
                hasUncategorized = true;
                continue;
            }

            foreach (string key in categoryKeys)
                availableCategoryKeys.Add(key);
        }

        List<ThingCategoryDef> categories = texturePoolCategoriesByKey
            .Where(entry => availableCategoryKeys.Contains(entry.Key))
            .Select(entry => entry.Value)
            .Where(category => category != null)
            .OrderBy(category => ThingCategoryHierarchyUtility.GetPath(category),
                StringComparer.OrdinalIgnoreCase)
            .ThenBy(category => category.defName, StringComparer.Ordinal)
            .ToList();
        List<TexturePoolCategoryTreeRow> allRows = BuildTexturePoolCategoryTreeRows(categories);
        List<ThingDef> uncategorizedTargets = hasUncategorized
            ? searchTargets.Where(HasNoTexturePoolCategory).ToList()
            : new List<ThingDef>();

        Rect listRect = new(content.x, content.y + 24f,
            content.width, Mathf.Max(0f, content.height - 24f));
        const float rowHeight = 26f;
        bool expandForSearch = !string.IsNullOrWhiteSpace(apparelSearch);
        List<TexturePoolCategoryTreeRow> visibleRows = new();
        int hiddenByCollapsedDepth = -1;
        foreach (TexturePoolCategoryTreeRow candidate in allRows)
        {
            if (!expandForSearch && hiddenByCollapsedDepth >= 0)
            {
                if (candidate.Depth > hiddenByCollapsedDepth)
                    continue;
                hiddenByCollapsedDepth = -1;
            }

            visibleRows.Add(candidate);
            if (!expandForSearch && candidate.HasChildren
                && collapsedCategoryNames.Contains(candidate.Key))
                hiddenByCollapsedDepth = candidate.Depth;
        }

        int rowCount = 1 + visibleRows.Count + (hasUncategorized ? 1 : 0);
        Rect viewRect = new(0f, 0f, Mathf.Max(0f, listRect.width - 16f),
            Mathf.Max(listRect.height, rowCount * rowHeight + 4f));
        Widgets.BeginScrollView(listRect, ref categoryScroll, viewRect);

        DrawTexturePoolCategorySummaryRow(
            new Rect(0f, 0f, viewRect.width, rowHeight),
            "LillyFramework_TargetPickerAllCategories".Translate(),
            searchTargets ?? new List<ThingDef>(),
            sourceDefNames,
            selectedCategoryKey == AllTexturePoolCategoriesKey,
            () =>
            {
                selectedCategoryKey = AllTexturePoolCategoriesKey;
                apparelScroll = Vector2.zero;
            },
            "LillyFramework_TargetPickerAllCategoriesTooltip".Translate().ToString());

        int firstRow = Mathf.Max(0, Mathf.FloorToInt(categoryScroll.y / rowHeight) - 1);
        int lastRow = Mathf.Min(rowCount,
            Mathf.CeilToInt((categoryScroll.y + listRect.height) / rowHeight) + 1);
        for (int row = firstRow; row < lastRow; row++)
        {
            if (row == 0)
                continue;

            float rowY = row * rowHeight;
            if (row <= visibleRows.Count)
            {
                TexturePoolCategoryTreeRow treeRow = visibleRows[row - 1];
                ThingCategoryDef category = texturePoolCategoriesByKey.TryGetValue(
                    treeRow.Key, out ThingCategoryDef resolvedCategory)
                    ? resolvedCategory
                    : null;
                List<ThingDef> categoryTargets = searchTargets
                    .Where(target => HasTexturePoolCategory(target, treeRow.Key))
                    .ToList();
                DrawTexturePoolCategoryTreeRow(
                    new Rect(0f, rowY, viewRect.width, rowHeight),
                    treeRow,
                    categoryTargets,
                    sourceDefNames,
                    selectedCategoryKey == treeRow.Key,
                    allRows,
                    expandForSearch,
                    category);
            }
            else if (hasUncategorized && row == visibleRows.Count + 1)
            {
                DrawTexturePoolCategorySummaryRow(
                    new Rect(0f, rowY, viewRect.width, rowHeight),
                    "LillyFramework_TargetPickerUncategorized".Translate(),
                    uncategorizedTargets,
                    sourceDefNames,
                    selectedCategoryKey == UncategorizedTexturePoolCategoriesKey,
                    () =>
                    {
                        selectedCategoryKey = UncategorizedTexturePoolCategoriesKey;
                        apparelScroll = Vector2.zero;
                    },
                    "LillyFramework_TargetPickerUncategorizedTooltip".Translate().ToString());
            }
        }

        if (rowCount == 1 && (searchTargets == null || searchTargets.Count == 0))
        {
            Widgets.Label(new Rect(4f, rowHeight + 2f,
                viewRect.width - 8f, 24f), "LillyFramework_NoResults".Translate());
        }

        Widgets.EndScrollView();
    }

    private static void DrawTexturePoolCategorySummaryRow(
        Rect rect,
        string label,
        List<ThingDef> groupTargets,
        List<string> sourceDefNames,
        bool activeFilter,
        Action selectFilter,
        string tooltip)
    {
        if (activeFilter)
            Widgets.DrawHighlightSelected(rect);
        else if (Mouse.IsOver(rect))
            Widgets.DrawHighlight(rect);

        int selectedCount = CountTexturePoolItems(groupTargets, sourceDefNames);
        string rowLabel = label + " (" + selectedCount + "/" + groupTargets.Count + ")";
        Rect labelRect = new(rect.x + 4f, rect.y + 2f,
            Mathf.Max(0f, rect.width - 8f), rect.height - 4f);
        Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, rowLabel));
        if (Widgets.ButtonInvisible(rect))
            selectFilter?.Invoke();

        TooltipHandler.TipRegion(rect,
            tooltip + "\n" + "LillyRandomApparel_PoolCount"
                .Translate(selectedCount, groupTargets.Count).ToString());
    }

    private static void DrawTexturePoolCategoryTreeRow(
        Rect rect,
        TexturePoolCategoryTreeRow row,
        List<ThingDef> categoryTargets,
        List<string> sourceDefNames,
        bool activeFilter,
        List<TexturePoolCategoryTreeRow> allRows,
        bool expandForSearch,
        ThingCategoryDef category)
    {
        if (activeFilter)
            Widgets.DrawHighlightSelected(rect);
        else if (Mouse.IsOver(rect))
            Widgets.DrawHighlight(rect);

        int selectedCount = CountTexturePoolItems(categoryTargets, sourceDefNames);
        string rowLabel = row.Label + " (" + selectedCount + "/" + categoryTargets.Count + ")";
        float indent = Mathf.Min(row.Depth * 11f, rect.width * 0.35f);
        Rect disclosureRect = new(rect.x + 5f + indent, rect.y + 4f, 18f, 18f);
        bool expanded = expandForSearch || !collapsedCategoryNames.Contains(row.Key);

        if (row.HasChildren)
        {
            Texture2D disclosureTexture = expanded ? TexButton.Collapse : TexButton.Reveal;
            bool disclosureClicked = Widgets.ButtonImage(disclosureRect, disclosureTexture, true, null);
            if (!expandForSearch && disclosureClicked)
            {
                if (expanded)
                {
                    collapsedCategoryNames.Add(row.Key);
                    if (IsTexturePoolCategoryDescendant(allRows, row.Key, selectedCategoryKey))
                        selectedCategoryKey = row.Key;
                }
                else
                {
                    collapsedCategoryNames.Remove(row.Key);
                }

                categoryScroll = Vector2.zero;
                apparelScroll = Vector2.zero;
            }
        }

        Rect labelRect = new(disclosureRect.xMax, rect.y + 2f,
            Mathf.Max(0f, rect.xMax - disclosureRect.xMax - 4f), rect.height - 4f);
        Widgets.Label(labelRect, Text.ClampTextWithEllipsis(labelRect, rowLabel));
        if (Widgets.ButtonInvisible(labelRect))
        {
            selectedCategoryKey = row.Key;
            apparelScroll = Vector2.zero;
        }

        string tooltip = category == null
            ? row.Label
            : ThingCategoryHierarchyUtility.GetPath(category)
                + "\nDefName: " + category.defName;
        TooltipHandler.TipRegion(rect,
            tooltip + "\n" + "LillyRandomApparel_PoolCount"
                .Translate(selectedCount, categoryTargets.Count).ToString());
    }

    private static List<TexturePoolCategoryTreeRow> BuildTexturePoolCategoryTreeRows(
        List<ThingCategoryDef> categories)
    {
        Dictionary<string, ThingCategoryDef> categoriesByKey =
            new(StringComparer.Ordinal);
        foreach (ThingCategoryDef category in categories ?? new List<ThingCategoryDef>())
        {
            if (category != null && !string.IsNullOrWhiteSpace(category.defName)
                && !categoriesByKey.ContainsKey(category.defName))
                categoriesByKey.Add(category.defName, category);
        }

        Dictionary<string, List<ThingCategoryDef>> childrenByParent =
            new(StringComparer.Ordinal);
        foreach (ThingCategoryDef category in categoriesByKey.Values)
        {
            ThingCategoryDef parent = category.parent;
            string parentKey = parent != null && parent != ThingCategoryDefOf.Root
                && categoriesByKey.ContainsKey(parent.defName)
                ? parent.defName
                : string.Empty;
            if (!childrenByParent.TryGetValue(parentKey, out List<ThingCategoryDef> children))
                childrenByParent[parentKey] = children = new List<ThingCategoryDef>();
            children.Add(category);
        }

        foreach (List<ThingCategoryDef> children in childrenByParent.Values)
        {
            children.Sort((left, right) =>
            {
                int label = StringComparer.OrdinalIgnoreCase.Compare(
                    GetTexturePoolCategoryLabel(left), GetTexturePoolCategoryLabel(right));
                return label != 0
                    ? label
                    : StringComparer.Ordinal.Compare(left.defName, right.defName);
            });
        }

        List<TexturePoolCategoryTreeRow> rows = new();
        HashSet<string> visited = new(StringComparer.Ordinal);
        if (childrenByParent.TryGetValue(string.Empty, out List<ThingCategoryDef> roots))
        {
            foreach (ThingCategoryDef root in roots)
                AddTexturePoolCategoryTreeNode(root, 0, childrenByParent, visited, rows);
        }

        // Include disconnected or cyclic category nodes deterministically without looping forever.
        foreach (ThingCategoryDef category in categoriesByKey.Values
            .Where(item => !visited.Contains(item.defName))
            .OrderBy(GetTexturePoolCategoryLabel, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.defName, StringComparer.Ordinal))
            AddTexturePoolCategoryTreeNode(category, 0, childrenByParent, visited, rows);

        return rows;
    }

    private static void AddTexturePoolCategoryTreeNode(
        ThingCategoryDef category,
        int depth,
        Dictionary<string, List<ThingCategoryDef>> childrenByParent,
        HashSet<string> visited,
        List<TexturePoolCategoryTreeRow> rows)
    {
        if (category == null || !visited.Add(category.defName))
            return;

        bool hasChildren = childrenByParent.TryGetValue(category.defName,
            out List<ThingCategoryDef> children) && children.Count > 0;
        rows.Add(new TexturePoolCategoryTreeRow
        {
            Key = category.defName,
            Label = GetTexturePoolCategoryLabel(category),
            Depth = depth,
            HasChildren = hasChildren
        });

        if (!hasChildren)
            return;

        foreach (ThingCategoryDef child in children)
            AddTexturePoolCategoryTreeNode(child, depth + 1, childrenByParent, visited, rows);
    }

    private static bool IsTexturePoolCategoryDescendant(
        List<TexturePoolCategoryTreeRow> rows,
        string ancestorKey,
        string candidateKey)
    {
        if (string.IsNullOrWhiteSpace(candidateKey)
            || string.Equals(ancestorKey, candidateKey, StringComparison.Ordinal))
            return false;

        int ancestorIndex = rows.FindIndex(row => row.Key == ancestorKey);
        if (ancestorIndex < 0)
            return false;

        int ancestorDepth = rows[ancestorIndex].Depth;
        for (int i = ancestorIndex + 1; i < rows.Count; i++)
        {
            if (rows[i].Depth <= ancestorDepth)
                break;
            if (string.Equals(rows[i].Key, candidateKey, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    private static int CountTexturePoolItems(
        IEnumerable<ThingDef> targets, List<string> sourceDefNames)
    {
        if (targets == null || sourceDefNames == null)
            return 0;

        return targets.Count(target => target != null
            && sourceDefNames.Contains(target.defName));
    }

    private static string GetTexturePoolCategoryLabel(ThingCategoryDef category)
    {
        if (category == null)
            return string.Empty;

        string label = category.LabelCap.ToString();
        return string.IsNullOrWhiteSpace(label) ? category.defName : label;
    }

    private static void EnsureTexturePoolCategoryCache()
    {
        if (texturePoolCategoryCacheInitialized)
            return;

        texturePoolCategoryCacheInitialized = true;
        foreach (ThingDef target in GetAllApparel())
        {
            HashSet<string> keys = new(StringComparer.Ordinal);
            if (target?.thingCategories != null)
            {
                foreach (ThingCategoryDef directCategory in target.thingCategories)
                {
                    foreach (ThingCategoryDef ancestor
                        in ThingCategoryHierarchyUtility.GetAncestors(directCategory))
                    {
                        if (ancestor == null || ancestor == ThingCategoryDefOf.Root
                            || string.IsNullOrWhiteSpace(ancestor.defName))
                            continue;

                        keys.Add(ancestor.defName);
                        texturePoolCategoriesByKey[ancestor.defName] = ancestor;
                    }
                }
            }

            texturePoolCategoryKeysByDef[target] = keys;
        }
    }

    private static bool HasNoTexturePoolCategory(ThingDef target)
    {
        return !texturePoolCategoryKeysByDef.TryGetValue(
            target, out HashSet<string> keys) || keys.Count == 0;
    }

    private static bool HasTexturePoolCategory(ThingDef target, string categoryKey)
    {
        return texturePoolCategoryKeysByDef.TryGetValue(
            target, out HashSet<string> keys) && keys.Contains(categoryKey);
    }

    private static bool MatchesSelectedTexturePoolCategory(ThingDef target)
    {
        if (selectedCategoryKey == AllTexturePoolCategoriesKey)
            return true;
        if (selectedCategoryKey == UncategorizedTexturePoolCategoriesKey)
            return HasNoTexturePoolCategory(target);
        return HasTexturePoolCategory(target, selectedCategoryKey);
    }

    private static void DrawLayerPane(Rect rect, List<ThingDef> searchTargets)
    {
        Widgets.DrawMenuSection(rect);
        Rect content = rect.ContractedBy(8f);
        Widgets.Label(new Rect(content.x, content.y, content.width, 24f),
            "LillyRandomApparel_LayerFilter".Translate());

        Rect clearRect = new(content.x, content.y + 26f, content.width, 26f);
        if (Widgets.ButtonText(clearRect, "LillyRandomApparel_ShowAllLayers".Translate()))
        {
            selectedLayerNames.Clear();
            apparelScroll = Vector2.zero;
        }

        List<ApparelLayerDef> layers = GetAvailableLayers(searchTargets);
        Rect listRect = new(content.x, content.y + 58f,
            content.width, content.height - 58f);
        const float rowHeight = 30f;

        if (layers.Count == 0)
        {
            Widgets.Label(new Rect(listRect.x, listRect.y + 8f,
                listRect.width, 30f), "LillyRandomApparel_NoLayers".Translate());
            return;
        }

        Rect viewRect = new(0f, 0f, listRect.width - 16f,
            Mathf.Max(listRect.height, layers.Count * rowHeight));
        Widgets.BeginScrollView(listRect, ref layerScroll, viewRect);

        int first = Mathf.Max(0, Mathf.FloorToInt(layerScroll.y / rowHeight) - 1);
        int last = Mathf.Min(layers.Count,
            Mathf.CeilToInt((layerScroll.y + listRect.height) / rowHeight) + 1);
        for (int i = first; i < last; i++)
        {
            ApparelLayerDef layer = layers[i];
            Rect row = new(0f, i * rowHeight, viewRect.width, rowHeight);
            bool selected = selectedLayerNames.Contains(layer.defName);
            bool next = selected;
            Widgets.Checkbox(new Vector2(row.x + 4f, row.y + 5f), ref next);
            if (next != selected)
            {
                if (next)
                    selectedLayerNames.Add(layer.defName);
                else
                    selectedLayerNames.Remove(layer.defName);
                apparelScroll = Vector2.zero;
            }

            if (selected)
                Widgets.DrawHighlightSelected(row);
            Widgets.Label(new Rect(row.x + 32f, row.y, row.width - 36f, row.height),
                layer.LabelCap + " [" + layer.defName + "]");
        }

        Widgets.EndScrollView();
        string status = selectedLayerNames.Count == 0
            ? "LillyRandomApparel_AllLayerFilterActive".Translate()
            : "LillyRandomApparel_ActiveLayerFilter".Translate(selectedLayerNames.Count);
        Widgets.Label(new Rect(content.x, content.yMax - 22f, content.width, 20f), status);
    }

    private static void DrawApparelPane(
        Rect rect, List<ThingDef> searchTargets, List<string> sourceDefNames, bool saveImmediately)
    {
        Widgets.DrawMenuSection(rect);
        Rect content = rect.ContractedBy(8f);

        float filterY = content.y + 31f;
        Widgets.Label(new Rect(content.x, filterY, 70f, 26f),
            "LillyRandomApparel_PoolFilterLabel".Translate());
        float filterOptionsX = content.x + 74f;
        float filterOptionsWidth = Mathf.Max(0f, content.width - 74f);
        float filterOptionWidth = filterOptionsWidth / 3f;
        DrawPoolFilterOption(
            new Rect(filterOptionsX, filterY, filterOptionWidth, 26f),
            "LillyRandomApparel_PoolFilterAll".Translate(), TexturePoolFilter.All);
        DrawPoolFilterOption(
            new Rect(filterOptionsX + filterOptionWidth, filterY, filterOptionWidth, 26f),
            "LillyRandomApparel_PoolFilterSelected".Translate(), TexturePoolFilter.Selected);
        DrawPoolFilterOption(
            new Rect(filterOptionsX + filterOptionWidth * 2f, filterY, filterOptionWidth, 26f),
            "LillyRandomApparel_PoolFilterNotSelected".Translate(), TexturePoolFilter.NotSelected);

        List<ThingDef> visible = (searchTargets ?? new List<ThingDef>())
            .Where(MatchesSelectedTexturePoolCategory)
            .Where(MatchesLayerFilter)
            .Where(def => MatchesPoolFilter(def, sourceDefNames))
            .ToList();

        Rect countRect = new(content.x, content.y, content.width, 26f);
        Widgets.Label(countRect,
            "LillyRandomApparel_PoolCount".Translate(sourceDefNames.Count, visible.Count));

        float bulkY = filterY + 31f;
        const float bulkGap = 6f;
        float bulkWidth = (content.width - bulkGap) * 0.5f;
        Rect addRect = new(content.x, bulkY, bulkWidth, 27f);
        Rect removeRect = new(content.x + bulkWidth + bulkGap, bulkY, bulkWidth, 27f);

        if (Widgets.ButtonText(addRect, "LillyRandomApparel_AddVisible".Translate()))
        {
            ChangeVisiblePool(visible, sourceDefNames, true);
            PersistPoolChanges(sourceDefNames, saveImmediately);
        }
        if (Widgets.ButtonText(removeRect, "LillyRandomApparel_RemoveVisible".Translate()))
        {
            ChangeVisiblePool(visible, sourceDefNames, false);
            PersistPoolChanges(sourceDefNames, saveImmediately);
        }

        Rect listRect = new(content.x, bulkY + 32f,
            content.width, content.yMax - (bulkY + 32f));
        if (visible.Count == 0)
        {
            Widgets.Label(new Rect(listRect.x, listRect.y + 8f, listRect.width, 30f),
                "LillyRandomApparel_NoApparel".Translate());
            return;
        }

        float viewWidth = Mathf.Max(0f, listRect.width - 16f);
        int columns = Mathf.Max(1,
            Mathf.FloorToInt((viewWidth + TileGap) / (MinimumTileWidth + TileGap)));
        float tileWidth = Mathf.Max(0f,
            (viewWidth - (columns - 1) * TileGap) / columns);
        int rows = Mathf.CeilToInt(visible.Count / (float)columns);
        float rowStride = TileHeight + TileGap;
        float contentHeight = rows > 0
            ? rows * TileHeight + (rows - 1) * TileGap : 0f;
        Rect viewRect = new(0f, 0f, viewWidth,
            Mathf.Max(listRect.height, contentHeight));
        Widgets.BeginScrollView(listRect, ref apparelScroll, viewRect);

        int firstRow = Mathf.Max(0, Mathf.FloorToInt(apparelScroll.y / rowStride) - 1);
        int lastRow = Mathf.Min(rows,
            Mathf.CeilToInt((apparelScroll.y + listRect.height) / rowStride) + 1);
        for (int rowIndex = firstRow; rowIndex < lastRow; rowIndex++)
        {
            int firstIndex = rowIndex * columns;
            int lastIndex = Mathf.Min(visible.Count, firstIndex + columns);
            for (int index = firstIndex; index < lastIndex; index++)
            {
                ThingDef def = visible[index];
                int column = index - firstIndex;
                Rect tile = new(column * (tileWidth + TileGap),
                    rowIndex * rowStride, tileWidth, TileHeight);

                bool inPool = sourceDefNames.Contains(def.defName);
                if (Widgets.ButtonInvisible(tile))
                {
                    if (inPool)
                        sourceDefNames.RemoveAll(name => name == def.defName);
                    else if (!sourceDefNames.Contains(def.defName))
                        sourceDefNames.Add(def.defName);
                    inPool = !inPool;
                    PersistPoolChanges(sourceDefNames, saveImmediately);
                }

                Widgets.DrawMenuSection(tile);
                if (inPool)
                    Widgets.DrawHighlightSelected(tile);
                DrawDirectionalPreview(def,
                    new Rect(tile.x + 4f, tile.y + 4f, tile.width - 8f, 92f));

                TextAnchor previousAnchor = Text.Anchor;
                bool previousWordWrap = Text.WordWrap;
                Text.Anchor = TextAnchor.MiddleCenter;
                Text.WordWrap = false;
                Rect itemNameRect = new(tile.x + 4f, tile.y + 98f,
                    tile.width - 8f, 20f);
                Widgets.Label(itemNameRect,
                    Text.ClampTextWithEllipsis(itemNameRect, def.LabelCap.ToString()));

                Text.Anchor = previousAnchor;
                Text.WordWrap = previousWordWrap;

                TooltipHandler.TipRegion(tile,
                    def.LabelCap + "\n" + def.defName + "\n" + GetModName(def)
                    + "\n" + GetApparelLayerTooltip(def));
            }
        }

        Widgets.EndScrollView();
    }

    private static void DrawDirectionalPreview(ThingDef def, Rect rect)
    {
        try
        {
            Graphic graphic = RandomTextureComp.IsUsableSource(def)
                ? GraphicDatabase.Get<Graphic_Multi>(
                    RandomTextureGraphicUtility.GetWornTexturePath(def, GetSelectedBodyType()),
                    ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white)
                : def?.graphicData?.Graphic;

            Texture texture = graphic?.MatAt(previewDirection)?.mainTexture;
            if (texture != null)
            {
                Widgets.DrawTextureFitted(rect, texture, 1f);
                return;
            }
        }
        catch (Exception)
        {
            // Fall back to the source Def icon when a graphic uses an unsupported class.
        }

        Widgets.DefIcon(rect, def, null, 1f, null, true);
    }

    private static void ChangeVisiblePool(
        List<ThingDef> visible, List<string> sourceDefNames, bool include)
    {
        foreach (ThingDef def in visible)
        {
            if (include)
            {
                if (!sourceDefNames.Contains(def.defName))
                    sourceDefNames.Add(def.defName);
            }
            else
            {
                sourceDefNames.RemoveAll(name => name == def.defName);
            }
        }
    }

    private static void PersistPoolChanges(List<string> sourceDefNames, bool saveImmediately)
    {
        if (!saveImmediately)
            return;

        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
            return;

        settings.SetTexturePoolForPreset(
            settings.FrameworkPresetLibrary.ActivePresetId,
            sourceDefNames);
        LillyRandomApparelMod.SaveSettings();
    }

    private static void DrawPoolFilterOption(Rect rect, string label, TexturePoolFilter filter)
    {
        bool selected = texturePoolFilter == filter;
        Rect radioRect = new(rect.x + 3f, rect.y + 1f, 24f, 24f);
        if (Widgets.RadioButton(new Vector2(radioRect.x, radioRect.y), selected))
            SetPoolFilter(filter);

        Rect labelRect = new(rect.x + 31f, rect.y, Mathf.Max(0f, rect.width - 31f), rect.height);
        Widgets.Label(labelRect, label);
        if (Widgets.ButtonInvisible(labelRect) && !selected)
            SetPoolFilter(filter);

        TooltipHandler.TipRegion(rect, label);
    }

    private static string GetPoolFilterLabel()
    {
        return texturePoolFilter switch
        {
            TexturePoolFilter.Selected => "LillyRandomApparel_PoolFilterSelected".Translate(),
            TexturePoolFilter.NotSelected => "LillyRandomApparel_PoolFilterNotSelected".Translate(),
            _ => "LillyRandomApparel_PoolFilterAll".Translate()
        };
    }

    private static void SetPoolFilter(TexturePoolFilter filter)
    {
        texturePoolFilter = filter;
        apparelScroll = Vector2.zero;
    }

    private static bool MatchesPoolFilter(ThingDef def, List<string> sourceDefNames)
    {
        bool selected = sourceDefNames != null && sourceDefNames.Contains(def.defName);
        return texturePoolFilter switch
        {
            TexturePoolFilter.Selected => selected,
            TexturePoolFilter.NotSelected => !selected,
            _ => true
        };
    }

    private static bool MatchesLayerFilter(ThingDef def)
    {
        if (selectedLayerNames.Count == 0)
            return true;

        return def?.apparel?.layers != null
            && def.apparel.layers.Any(layer => layer != null
                && selectedLayerNames.Contains(layer.defName));
    }

    private static List<ApparelLayerDef> GetAvailableLayers(IEnumerable<ThingDef> targets)
    {
        return (targets ?? Enumerable.Empty<ThingDef>())
            .Where(def => def?.apparel?.layers != null)
            .SelectMany(def => def.apparel.layers)
            .Where(layer => layer != null)
            .Distinct()
            .OrderBy(layer => layer.drawOrder)
            .ThenBy(layer => layer.label, StringComparer.OrdinalIgnoreCase)
            .ThenBy(layer => layer.defName, StringComparer.Ordinal)
            .ToList();
    }

    private static List<ThingDef> GetApparelForSelectedMod()
    {
        return GetAllApparel()
            .Where(def => string.IsNullOrEmpty(selectedModName)
                || string.Equals(GetModName(def), selectedModName,
                    StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private static List<ThingDef> GetAllApparel()
    {
        return cachedAllApparel ??= DefDatabase<ThingDef>.AllDefsListForReading
            .Where(def => RandomTextureComp.IsUsableSource(def)
                || RandomTextureWeaponComp.IsUsableSource(def))
            .OrderBy(GetModName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.defName, StringComparer.Ordinal)
            .ToList();
    }

    private static string GetApparelLayerTooltip(ThingDef def)
    {
        List<ApparelLayerDef> layers = def?.apparel?.layers?
            .Where(layer => layer != null)
            .OrderBy(layer => layer.drawOrder)
            .ToList();

        if (layers == null || layers.Count == 0)
            return "LillyRandomApparel_TooltipNoLayers".Translate();

        string labels = string.Join(", ", layers.Select(layer => layer.LabelCap.ToString()));
        return "LillyRandomApparel_TooltipLayers".Translate(labels);
    }

    private static string GetModName(ThingDef def) => def?.modContentPack?.Name ?? "Core";

    private static bool MatchesSearch(ThingDef def, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return true;
        if (def == null)
            return false;

        if ((def.label ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
            || def.defName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0)
            return true;

        EnsureTexturePoolCategoryCache();
        if (!texturePoolCategoryKeysByDef.TryGetValue(
            def, out HashSet<string> categoryKeys))
            return false;

        foreach (string key in categoryKeys)
        {
            if (!texturePoolCategoriesByKey.TryGetValue(
                key, out ThingCategoryDef category) || category == null)
                continue;

            if (category.defName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
                || GetTexturePoolCategoryLabel(category).IndexOf(
                    search, StringComparison.OrdinalIgnoreCase) >= 0
                || ThingCategoryHierarchyUtility.GetPath(category).IndexOf(
                    search, StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
        }

        return false;
    }
}
