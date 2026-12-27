using UnityEngine;
using Verse;

namespace Lilly.RandomApparel;

public sealed class RandomApparelTexturePoolWindow : Window
{
    public RandomApparelTexturePoolWindow()
    {
        forcePause = false;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;
        doCloseX = true;
        doCloseButton = false;
        draggable = true;
    }

    public override Vector2 InitialSize => new(1200f, 820f);

    public override void DoWindowContents(Rect inRect)
    {
        RandomApparelSettingsTabProvider.DrawPanel(inRect);
    }
}
