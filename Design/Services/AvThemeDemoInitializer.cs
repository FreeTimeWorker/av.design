using Av.Theme.Coloring;
using Av.Theme.Palettes;
using Av.Theme.Runtime;
using Av.Theme.Tokens;
using Av.Theme.Semantic;
using Av.Theme.Serialization;
using Av.Theme.Contrast;
using System.Collections.Generic;
using System.IO;
using Avalonia;
using Avalonia.Controls;

namespace Design.Services;

/// <summary>
/// Demo initializer now demonstrates full Phase 1-6 pipeline and captures TOML + resources.
/// </summary>
public static class AvThemeDemoInitializer
{
    public static void ApplyDemoTheme(bool isDark)
    {
        // 1. Load keys.toml (copied to output directory)
        var keysPath = Path.Combine(Directory.GetCurrentDirectory(), "Themes", "keys.toml");
        if (!File.Exists(keysPath)) return;
        var keysContent = File.ReadAllText(keysPath);

        // 2. Parse token graph
        var graph = KeysTomlParser.Parse(keysContent, keysPath);

        // 3. Build palettes (Primary from base, plus Neutral derived from grayish base)
        var basePrimary = new OklchColor(0.66, 0.14, 220);
        var baseNeutral = new OklchColor(isDark ? 0.55 : 0.60, 0.02, 220); // very low chroma near-gray
        var primaryPalette = PaletteGenerator.Generate(basePrimary, isDark);
        var neutralPalette = PaletteGenerator.Generate(baseNeutral, isDark);

        var palettes = new Dictionary<string, Dictionary<string, OklchColor>>
        {
            ["Primary"] = primaryPalette,
            ["Neutral"] = neutralPalette
        };

        // 4. Semantic mapping
        var tempTheme = new ThemeDefinition($"Demo {isDark}", isDark, basePrimary, palettes);
        var semantic = SemanticMapper.Map(tempTheme, graph, new DefaultContrastAdjuster());
        var theme = new ThemeDefinition($"Demo {isDark}", isDark, basePrimary, palettes, semantic);

        // 5. Serialize + Deserialize (round-trip)
        var toml = ThemeTomlSerializer.Serialize(theme);
        var roundTripped = ThemeTomlSerializer.Deserialize(toml);

        // 6. Apply
        ThemeManager.Instance.Apply(roundTripped);

        // Capture applied dictionary for display
        var app = Application.Current;
        if (app != null)
        {
            foreach (var md in app.Resources.MergedDictionaries)
            {
                if (md is ResourceDictionary rd && rd.TryGetResource("Tag", null, out var tagVal) && Equals(tagVal, "AvTheme"))
                {
                    AvThemeDemoState.Toml = toml;
                    AvThemeDemoState.CaptureResources(rd);
                    break;
                }
            }
        }
    }
}
