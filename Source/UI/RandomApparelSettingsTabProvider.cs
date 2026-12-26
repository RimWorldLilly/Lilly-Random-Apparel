using System;
using System.Collections.Generic;
using System.Linq;
using Lilly.Framework.UI;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

public static class RandomApparelSettingsTabProvider
{
    private const string TabId = "LillyRandomApparel_TexturePool";
    private const float ModPaneWidth = 220f;
    private const float TileGap = 6f;
    private const float TileHeight = 142f;
    private const float MinimumTileWidth = 118f;

    private static Vector2 modScroll;
    private static Vector2 apparelScroll;
    private static string modSearch = string.Empty;
    private static string apparelSearch = string.Empty;
    private static string selectedModName = string.Empty;
    private static string selectedBodyTypeName = "Thin";
    private static Rot4 previewDirection = Rot4.South;
    private static List<ThingDef> cachedAllApparel;

    public static IEnumerable<EquipmentSettingsTab> CreateTabs()
    {
        return new[]
        {
            new EquipmentSettingsTab(
                TabId,
                "LillyRandomApparel_TabTitle".Translate(),
                DrawTab,
                EquipmentSettingsTabPlacement.After,
                Lilly.Framework.UI.EquipmentSettingsTabRegistry.CommonTabIds.First(tabId => tabId == "ApparelAppearance"),
                1)
        };
    }

    private static void DrawTab(Rect rect, EquipmentSettingsContext context)
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
        {
            Widgets.Label(rect, "LillyRandomApparel_SettingsUnavailable".Translate());
            return;
        }

        settings.EnsureDefaults();
        Rect content = rect.ContractedBy(4f);
        DrawPreviewControls(new Rect(content.x, content.y, content.width, 30f));

        float bodyY = content.y + 36f;
        Rect modRect = new Rect(content.x, bodyY, ModPaneWidth, content.yMax - bodyY);
        Rect apparelRect = new Rect(
            modRect.xMax + 8f, bodyY,
            content.width - ModPaneWidth - 8f, content.yMax - bodyY);

        DrawModPane(modRect);
        DrawApparelPane(apparelRect, settings);
    }

    // Preview choices deliberately occupy one horizontal row above the two panes.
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
        Rect bodyButton = new Rect(x, rect.y, bodyButtonWidth, rect.height);
        if (Widgets.ButtonText(bodyButton,
            (bodyType?.LabelCap.ToString() ?? "Thin") + "  ▼"))
        {
            List<FloatMenuOption> options = DefDatabase<BodyTypeDef>.AllDefsListForReading
                .OrderBy(def => def.LabelCap.ToString(), StringComparer.OrdinalIgnoreCase)
                .Select(def => new FloatMenuOption(def.LabelCap.ToString(),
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
        float buttonWidth = Mathf.Min(96f, (availableWidth - buttonGap * 3f) / 4f);
        for (int i = 0; i < directions.Length; i++)
        {
            Rect button = new Rect(x + i * (buttonWidth + buttonGap),
                rect.y, buttonWidth, rect.height);
            if (previewDirection == directions[i])
                Widgets.DrawHighlightSelected(button);
            if (Widgets.ButtonText(button, labels[i]))
                previewDirection = directions[i];
        }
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

        Rect listRect = new Rect(content.x, content.y + 58f,
            content.width, content.height - 58f);
        const float rowHeight = 32f;
        Rect viewRect = new Rect(0f, 0f, listRect.width - 16f,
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
            apparelScroll = Vector2.zero;
        }
    }

    private static void DrawApparelPane(Rect rect, RandomApparelSettings settings)
    {
        Widgets.DrawMenuSection(rect);
        Rect content = rect.ContractedBy(8f);

        float controlY = content.y;
        Widgets.Label(new Rect(content.x, controlY, 58f, 26f),
            "LillyRandomApparel_SearchLabel".Translate());
        const float countWidth = 210f;
        float searchWidth = Mathf.Max(120f, content.width - 58f - countWidth - 8f);
        apparelSearch = Widgets.TextField(
            new Rect(content.x + 62f, controlY, searchWidth, 26f),
            apparelSearch ?? string.Empty);

        List<ThingDef> visible = GetApparelForSelectedMod()
            .Where(def => MatchesSearch(def, apparelSearch))
            .ToList();
        int poolCount = settings.SourceDefNames?.Count ?? 0;
        Rect countRect = new Rect(content.x + 66f + searchWidth,
            controlY, countWidth, 26f);
        Widgets.Label(countRect,
            "LillyRandomApparel_PoolCount".Translate(poolCount, visible.Count));

        float bulkY = controlY + 31f;
        const float bulkGap = 6f;
        float bulkWidth = (content.width - bulkGap) * 0.5f;
        Rect addRect = new Rect(content.x, bulkY, bulkWidth, 27f);
        Rect removeRect = new Rect(content.x + bulkWidth + bulkGap, bulkY, bulkWidth, 27f);
        if (Widgets.ButtonText(addRect, "LillyRandomApparel_AddVisible".Translate()))
            ChangeVisiblePool(visible, settings, true);
        if (Widgets.ButtonText(removeRect, "LillyRandomApparel_RemoveVisible".Translate()))
            ChangeVisiblePool(visible, settings, false);

        Rect listRect = new Rect(content.x, bulkY + 32f,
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
        Rect viewRect = new Rect(0f, 0f, viewWidth,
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
                Rect tile = new Rect(column * (tileWidth + TileGap),
                    rowIndex * rowStride, tileWidth, TileHeight);

                bool inPool = settings.SourceDefNames.Contains(def.defName);
                if (Widgets.ButtonInvisible(tile))
                {
                    if (inPool)
                        settings.SourceDefNames.RemoveAll(name => name == def.defName);
                    else if (!settings.SourceDefNames.Contains(def.defName))
                        settings.SourceDefNames.Add(def.defName);
                    inPool = !inPool;
                    LillyRandomApparelMod.SaveSettings();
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
                Rect itemNameRect = new Rect(tile.x + 4f, tile.y + 98f,
                    tile.width - 8f, 20f);
                Widgets.Label(itemNameRect,
                    Text.ClampTextWithEllipsis(itemNameRect, def.LabelCap.ToString()));

                string status = inPool
                    ? "LillyRandomApparel_PoolEnabled".Translate()
                    : "LillyRandomApparel_PoolDisabled".Translate();
                Rect statusRect = new Rect(tile.x + 4f, tile.y + 118f,
                    tile.width - 8f, 20f);
                Widgets.Label(statusRect, Text.ClampTextWithEllipsis(statusRect, status));
                Text.Anchor = previousAnchor;
                Text.WordWrap = previousWordWrap;

                TooltipHandler.TipRegion(tile,
                    def.LabelCap + "\n" + def.defName + "\n" + GetModName(def) + "\n" + status);
            }
        }
        Widgets.EndScrollView();
    }

    private static void DrawDirectionalPreview(ThingDef def, Rect rect)
    {
        string path = RandomTextureGraphicUtility.GetWornTexturePath(def, GetSelectedBodyType());
        if (!string.IsNullOrWhiteSpace(path))
        {
            try
            {
                Graphic graphic = GraphicDatabase.Get<Graphic_Multi>(
                    path, ShaderDatabase.Cutout, def.graphicData.drawSize, Color.white);
                Texture texture = graphic.MatAt(previewDirection)?.mainTexture;
                if (texture != null)
                {
                    Widgets.DrawTextureFitted(rect, texture, 1f);
                    return;
                }
            }
            catch (Exception)
            {
                // Fall back to the Def icon for non-standard apparel graphics.
            }
        }
        Widgets.DefIcon(rect, def, null, 1f, null, true);
    }

    private static void ChangeVisiblePool(
        List<ThingDef> visible, RandomApparelSettings settings, bool include)
    {
        settings.SourceDefNames ??= new List<string>();
        foreach (ThingDef def in visible)
        {
            if (include)
            {
                if (!settings.SourceDefNames.Contains(def.defName))
                    settings.SourceDefNames.Add(def.defName);
            }
            else
            {
                settings.SourceDefNames.RemoveAll(name => name == def.defName);
            }
        }
        LillyRandomApparelMod.SaveSettings();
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
            .Where(RandomTextureComp.IsCompatibleSource)
            .OrderBy(def => GetModName(def), StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.label ?? def.defName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(def => def.defName, StringComparer.Ordinal)
            .ToList();
    }

    private static string GetModName(ThingDef def) => def?.modContentPack?.Name ?? "Core";

    private static bool MatchesSearch(ThingDef def, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return true;
        return (def.label ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
            || def.defName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
