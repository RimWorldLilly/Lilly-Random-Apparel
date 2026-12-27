using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

public sealed class RandomApparelStatSettingsWindow : Window
{
    private enum StatGroup { Base, Factor, Offset }
    private StatGroup activeGroup;
    private Vector2 scrollPosition;
    private string searchText = string.Empty;
    private readonly Dictionary<string, string> valueBuffers = new(StringComparer.Ordinal);
    private const float RowHeight = 32f;

    public RandomApparelStatSettingsWindow()
    {
        forcePause = false;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;
        doCloseX = true;
        doCloseButton = false;
        draggable = true;
    }

    public override Vector2 InitialSize => new(900f, 720f);

    public override void DoWindowContents(Rect inRect)
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        if (settings == null)
        {
            Widgets.Label(inRect, "LillyRandomApparel_SettingsUnavailable".Translate());
            return;
        }

        settings.EnsureDefaults();
        Rect content = inRect.ContractedBy(8f);
        Widgets.Label(new Rect(content.x, content.y, content.width, 28f),
            "LillyRandomApparel_StatSettingsTitle".Translate());

        float tabY = content.y + 34f;
        float tabWidth = (content.width - 12f) / 3f;
        DrawTab(new Rect(content.x, tabY, tabWidth, 30f),
            "LillyRandomApparel_StatBaseTab".Translate(), StatGroup.Base);
        DrawTab(new Rect(content.x + tabWidth + 6f, tabY, tabWidth, 30f),
            "LillyRandomApparel_StatFactorTab".Translate(), StatGroup.Factor);
        DrawTab(new Rect(content.x + (tabWidth + 6f) * 2f, tabY, tabWidth, 30f),
            "LillyRandomApparel_StatOffsetTab".Translate(), StatGroup.Offset);

        float searchY = tabY + 38f;
        Widgets.Label(new Rect(content.x, searchY, 60f, 26f),
            "LillyRandomApparel_SearchLabel".Translate());
        searchText = Widgets.TextField(
            new Rect(content.x + 64f, searchY, content.width - 64f - 130f, 26f),
            searchText ?? string.Empty);
        if (Widgets.ButtonText(new Rect(content.xMax - 124f, searchY, 124f, 26f),
            "LillyRandomApparel_ResetStats".Translate()))
            ResetCurrentGroup(settings);

        List<RandomApparelStatValueSetting> entries = GetActiveEntries(settings);
        List<StatDef> visible = entries
            .Where(entry => MatchesSearch(entry, searchText))
            .Select(entry => DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName))
            .Where(stat => stat != null)
            .ToList();

        float listY = searchY + 32f;
        Rect listRect = new(content.x, listY, content.width, content.yMax - listY);
        float viewHeight = Mathf.Max(listRect.height, visible.Count * RowHeight);
        Rect viewRect = new(0f, 0f, listRect.width - 16f, viewHeight);
        Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);

        int first = Mathf.Max(0, Mathf.FloorToInt(scrollPosition.y / RowHeight) - 1);
        int last = Mathf.Min(visible.Count,
            Mathf.CeilToInt((scrollPosition.y + listRect.height) / RowHeight) + 1);
        for (int i = first; i < last; i++)
        {
            StatDef stat = visible[i];
            RandomApparelStatValueSetting entry =
                entries.First(item => item.StatDefName == stat.defName);
            DrawStatRow(new Rect(0f, i * RowHeight, viewRect.width, RowHeight), stat, entry);
        }
        Widgets.EndScrollView();
    }

    private void DrawTab(Rect rect, string label, StatGroup group)
    {
        Widgets.DrawMenuSection(rect);
        if (activeGroup == group)
            Widgets.DrawHighlightSelected(rect);
        if (Widgets.ButtonText(rect, label))
        {
            activeGroup = group;
            scrollPosition = Vector2.zero;
        }
    }

    private void DrawStatRow(Rect rect, StatDef stat, RandomApparelStatValueSetting entry)
    {
        bool oldEnabled = entry.Enabled;
        Widgets.Checkbox(new Vector2(rect.x + 4f, rect.y + 4f), ref entry.Enabled);
        Widgets.Label(new Rect(rect.x + 34f, rect.y, rect.width - 180f, rect.height),
            stat.LabelCap.ToString());

        string key = ((int)activeGroup).ToString(CultureInfo.InvariantCulture)
            + "|" + stat.defName;
        if (!valueBuffers.TryGetValue(key, out string buffer))
        {
            buffer = entry.Value.ToString("0.###", CultureInfo.InvariantCulture);
            valueBuffers[key] = buffer;
        }

        if (entry.Enabled)
        {
            Rect valueRect = new(rect.xMax - 132f, rect.y + 2f, 124f, rect.height - 4f);
            string next = Widgets.TextField(valueRect, buffer);
            if (next != buffer)
            {
                valueBuffers[key] = next;
                if (float.TryParse(next, NumberStyles.Float, CultureInfo.InvariantCulture,
                    out float parsed) && !float.IsNaN(parsed) && !float.IsInfinity(parsed)
                    && Math.Abs(entry.Value - parsed) > 0.0001f)
                {
                    entry.Value = parsed;
                    SaveAndApply();
                }
            }
        }

        if (oldEnabled != entry.Enabled)
            SaveAndApply();
    }

    private List<RandomApparelStatValueSetting> GetActiveEntries(RandomApparelSettings settings)
    {
        return activeGroup switch
        {
            StatGroup.Factor => settings.StatFactorSettings,
            StatGroup.Offset => settings.StatOffsetSettings,
            _ => settings.StatBaseSettings
        };
    }

    private static bool MatchesSearch(RandomApparelStatValueSetting entry, string search)
    {
        if (string.IsNullOrWhiteSpace(search))
            return true;
        StatDef stat = DefDatabase<StatDef>.GetNamedSilentFail(entry.StatDefName);
        return (stat?.label ?? string.Empty).IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0
            || entry.StatDefName.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private void ResetCurrentGroup(RandomApparelSettings settings)
    {
        foreach (RandomApparelStatValueSetting entry in GetActiveEntries(settings))
            entry.Enabled = false;
        SaveAndApply();
    }

    private static void SaveAndApply()
    {
        RandomApparelStatApplier.ApplyCurrentSettings();
        LillyRandomApparelMod.SaveSettings();
    }
}
