using System.Collections.Generic;
using Avalonia.Media;
using Avalonia.Controls;

namespace AvGallery.Services;

public sealed class ThemeResourceEntry
{
    public string Key { get; }
    public string Value { get; }
    public ThemeResourceEntry(string key, string value)
    {
        Key = key;
        Value = value;
    }
}

/// <summary>
/// Holds last built demo theme data (TOML + resource snapshot) for UI display.
/// </summary>
public static class AvThemeDemoState
{
    public static string? Toml { get; set; }
    public static List<ThemeResourceEntry> Resources { get; } = new();

    public static void CaptureResources(Avalonia.Controls.ResourceDictionary dict)
    {
        Resources.Clear();
        foreach (var kv in dict)
        {
            if (kv.Key is not string sk) continue;
            if (sk == "Tag") continue;
            if (!sk.StartsWith("Av.")) continue; // only theme entries
            string valueStr = kv.Value switch
            {
                Color c => $"#{c.A:X2}{c.R:X2}{c.G:X2}{c.B:X2}",
                SolidColorBrush b => b.Color is var bc ? $"Brush #{bc.A:X2}{bc.R:X2}{bc.G:X2}{bc.B:X2}" : b.ToString()!,
                _ => kv.Value?.ToString() ?? "<null>"
            };
            Resources.Add(new ThemeResourceEntry(sk, valueStr));
        }
        Resources.Sort((a,b)=>string.CompareOrdinal(a.Key,b.Key));
    }
}
