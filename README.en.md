# Av.Design

Avalonia UI Government & Enterprise Business Component Library

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-brightgreen.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.x-brightgreen.svg)](https://avaloniaui.net/)

Av.Design is a Government & Enterprise Business Component Library based on the Avalonia UI framework. It ships as a **single NuGet package** containing 39 component assemblies and a built-in default theme (driven by TOML design tokens). Consumers do not need to prepare theme files or register component styles manually — a single `AvDesignHost.Configure()` call enables the whole library.

**Live Demo (Web)**: <https://freetimeworker.github.io/av.design/> — 41 component demo pages with light/dark theme switching.

## Features

- **39 Component Assemblies**: Covers forms, tables, navigation, feedback, date/time and other common business scenarios
- **Declarative Animations**: Token-based declarative transition animations
- **Theme Customization**: Built-in light/dark themes, theme variant switching, primary color customization and `*.user.toml` overrides
- **Accessibility & Keyboard**: Base semantics and keyboard interaction, continuously being extended
- **AI Usage Guide**: Text-based documentation and a Qwen Code skill bundled with the package

## Component List (39)

| Category | Components |
|---|---|
| Basic Input | `AvButton` `AvTextBox` `AvNumberInput` `AvCheckBox` `AvRadioButton` `AvSwitch` `AvSlider` |
| Date | `AvDatePicker` |
| Data Selection | `AvSelect` `AvSelectTable` `AvSelectTree` `AvDropdown` |
| Form | `AvForm` `AvFormItem` |
| Data Display | `AvDataGrid` `AvTree` `Columns` (column system) `AvCard` |
| Navigation | `AvNavMenu` `AvTopMenu` `AvTabs` `AvBreadcrumb` `AvSteps` |
| Feedback | `AvDialog` `AvDrawer` `AvToast` `AvNotification` `AvTooltip` `AvAlert` `AvLoading` |
| Status & Placeholder | `AvProgress` `AvSkeleton` `AvEmpty` `AvMarker` |
| Layout & Decoration | `AvDivider` |
| Pagination | `AvPagination` |
| Infrastructure | `Av.Theme` (theme system) `Av.Animation` (declarative animation) |
| Developer Tooling | `Av.Inspector` (visual tree debugging, triggered by env var `AV_INSPECT_PORT`, disabled in release builds) |

## Quick Start

### Fastest Path: Generate a Skeleton from the Template

```bash
dotnet new install Av.Design.Templates
dotnet new av-app -o MyApp
cd MyApp
dotnet run
```

The generated project already wires up component styles, the default theme and light/dark switching, with a navigation shell and two sample pages. Steps 1/2/3 below describe **manual integration into an existing project**.

### 1. Install the NuGet Package

```bash
dotnet add package Av.Design
```

> Consuming projects must target `net10.0`. The package and templates are distributed via the team's internal BaGet feed (which also mirrors upstream dependencies such as Avalonia, ReactiveUI and Tomlyn). See [Av.Design/README.md](Av.Design/README.md) for feed configuration.

### 2. One-Line Bootstrap (`App.axaml.cs`)

```csharp
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Av.Design;                      // ← add this line

namespace MyApp;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        AvDesignHost.Configure();     // ← the only required line: merges all component styles + applies the default theme + initializes animations

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            desktop.MainWindow = new MainWindow();

        base.OnFrameworkInitializationCompleted();
    }
}
```

`Configure()` is idempotent and must be called at this position (before `base` and before creating windows). `App.axaml` no longer needs `<StyleInclude>` for component styles; the default theme ships with the package. Just declare `RequestedThemeVariant` (e.g. `Light` / `Dark`) as needed.

### 3. Use Components (`MainWindow.axaml`)

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui"
        Title="Av.Design Example">
    <StackPanel Margin="20" Spacing="12">
        <av:AvButton Content="Submit" Variant="Primary" Size="Lg" />
        <av:AvTextBox Watermark="Please enter a name" />
        <av:AvSelect ItemsSource="{Binding Items}" />
    </StackPanel>
</Window>
```

All components under `Av.Design` share the single XAML namespace `https://av.design/ui` (do not mix it with `https://github.com/avaloniaui`).

## Project Structure

```
av-design/
├── Av.Design/              # Single-package entry (AvDesignHost), bundled docs and API reference
├── Av.*/                   # 39 component assembly projects (e.g. Av.Button, Av.Select, Av.DataGrid)
├── Av.*.Tests/             # Unit tests per component
├── Av.Design.Skill/        # AI coding assistant guide (Qwen Code skill)
├── Av.Design.Templates/    # dotnet new project templates (av-app / av-gallery)
├── Gallery/                # Full sample app (41 demo pages + theme editor)
├── Themes/                 # Default theme TOML design tokens
├── scripts/                # One-command verification script
└── README.md
```

## Animation System

Av.Animation provides declarative transition animations:

```xml
<Button classes.ripple="Av.Transition.press"
         classes.scale="Av.Transition.hover">
  Hover Me
</Button>
```

Available transition types:
- `press` / `release` - Press/Release
- `hover` / `hover-out` - Hover
- `ripple` - Ripple Effect
- `wave` - Wave Effect
- `pulsate` - Pulsate Effect

## Theme Customization

### Switch Light/Dark Theme

```csharp
// Switch to Dark Theme
AvDesignHost.SetThemeVariant(isDark: true);

// Switch to Light Theme
AvDesignHost.SetThemeVariant(isDark: false);
```

### Use a Custom Theme

Export `*.user.toml` from the "Theme Editor" in `av-gallery`, place it in your project's `Themes/` directory, and hook it up with one call at startup:

```csharp
AvDesignHost.Configure();

var themeDir = Path.Combine(AppContext.BaseDirectory, "Themes");
var userTheme = Directory.Exists(themeDir)
    ? Directory.EnumerateFiles(themeDir, "*.user.toml").OrderBy(f => f, StringComparer.Ordinal).FirstOrDefault()
    : null;
if (userTheme != null) AvDesignHost.UseUserTheme(userTheme);
```

Afterwards `AvDesignHost.SetThemeVariant(isDark)` preserves this override when switching themes. See [`documentation/guides/user-theme.md`](Av.Design/documentation/guides/user-theme.md) and [`documentation/guides/theme-customization.md`](Av.Design/documentation/guides/theme-customization.md) for details.

## Documentation

See [Av.Design/README.md](Av.Design/README.md) and [documentation/index.md](Av.Design/documentation/index.md) for detailed documentation. Component quick references are in [Av.Design.Skill](Av.Design.Skill/):

- [Component Quick Reference Guide](Av.Design.Skill/references/00-type-inventory.md)
- [Integration & Global Conventions](Av.Design.Skill/references/01-setup-and-conventions.md)
- [Input Controls](Av.Design.Skill/references/02-input-controls.md)
- [Date & Time Controls](Av.Design.Skill/references/03-date-controls.md)
- [Data Selection Controls](Av.Design.Skill/references/04-select-and-dropdown.md)
- [Forms & Validation](Av.Design.Skill/references/05-form.md)
- [Data Display](Av.Design.Skill/references/06-data-display.md)
- [Navigation Controls](Av.Design.Skill/references/07-navigation.md)
- [Feedback Components](Av.Design.Skill/references/08-feedback.md)
- [Status & Layout](Av.Design.Skill/references/09-status-and-layout.md)
- [Theme Customization](Av.Design.Skill/references/10-theme.md)
- [Animation System](Av.Design.Skill/references/11-animation.md)

## Development Templates

Use Av.Design templates to quickly create projects:

```bash
dotnet new install Av.Design.Templates
dotnet new av-app -o MyApp
```

## Development Verification

Run the one-command verification before committing (restore/build → full tests → doc-comment gate → pack and inspect nupkg):

```bash
bash scripts/verify.sh
```

Windows (PowerShell 7+):

```powershell
pwsh scripts/verify.ps1
```

CI configurations live in `.github/workflows/ci.yml` (GitHub Actions) and `.workflows/verify.yml` (Gitee Go); both invoke the same `scripts/verify.sh`.

## System Requirements

- .NET 10.0+
- Avalonia UI 12.x

## License

MIT License

## Related Links

- [Live Demo (Web)](https://freetimeworker.github.io/av.design/)
- [Official Website](https://av.design)
- [Avalonia UI](https://avaloniaui.net/)
- [Gitee Repository](https://gitee.com/zzf_1/av.-design)
