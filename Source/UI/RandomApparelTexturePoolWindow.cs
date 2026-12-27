using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

public sealed class RandomApparelTexturePoolWindow : Window
{
    private readonly List<string> workingPool;

    public RandomApparelTexturePoolWindow()
    {
        RandomApparelSettings settings = LillyRandomApparelMod.Settings;
        workingPool = (settings?.SourceDefNames ?? new List<string>())
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        forcePause = false;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;
        doCloseX = true;
        doCloseButton = false;
        draggable = true;
        resizeable = true;
    }

    public override Vector2 InitialSize =>
        new(
            Mathf.Clamp(UI.screenWidth * 0.94f, 1280f, 1900f),
            Mathf.Clamp(UI.screenHeight * 0.90f, 800f, 1200f));

    public override void DoWindowContents(Rect inRect)
    {
        const float footerHeight = 38f;
        const float footerGap = 8f;
        Rect editorRect = new(
            inRect.x, inRect.y, inRect.width,
            Mathf.Max(0f, inRect.height - footerHeight - footerGap));

        RandomApparelSettingsTabProvider.DrawEditorPanel(editorRect, workingPool);

        const float buttonWidth = 132f;
        float buttonY = inRect.yMax - footerHeight;
        Rect applyRect = new(inRect.xMax - buttonWidth, buttonY, buttonWidth, footerHeight);
        Rect cancelRect = new(applyRect.x - footerGap - buttonWidth,
            buttonY, buttonWidth, footerHeight);

        if (Widgets.ButtonText(cancelRect, "LillyRandomApparel_CancelChanges".Translate()))
            Close();

        if (Widgets.ButtonText(applyRect, "LillyRandomApparel_ApplyChanges".Translate()))
        {
            RandomApparelSettings settings = LillyRandomApparelMod.Settings;
            if (settings != null)
            {
                settings.SourceDefNames = workingPool
                    .Where(name => !string.IsNullOrWhiteSpace(name))
                    .Select(name => name.Trim())
                    .Distinct(StringComparer.Ordinal)
                    .ToList();
                settings.SourceDefNamesInitialized = true;
                LillyRandomApparelMod.SaveSettings();
            }

            Close();
        }
    }
}
