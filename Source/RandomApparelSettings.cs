using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace Lilly.RandomApparel;

public sealed class RandomApparelSettings : ModSettings
{
    public List<string> SourceDefNames = new();
    public bool SourceDefNamesInitialized;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Collections.Look(ref SourceDefNames, "randomTextureSourceDefNames", LookMode.Value);
        Scribe_Values.Look(ref SourceDefNamesInitialized, "randomTextureSourceDefNamesInitialized", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            EnsureDefaults();
    }

    public void EnsureDefaults()
    {
        SourceDefNames ??= new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        SourceDefNames = SourceDefNames
            .Where(name => !string.IsNullOrWhiteSpace(name))
            .Select(name => name.Trim())
            .Where(seen.Add)
            .ToList();
    }
}
