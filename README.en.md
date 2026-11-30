# Av.Design

Avalonia UI Government & Enterprise Business Component Library

[![License](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET](https://img.shields.io/badge/.NET-10.0-brightgreen.svg)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Avalonia](https://img.shields.io/badge/Avalonia-12.x-brightgreen.svg)](https://avaloniaui.net/)

Av.Design is a Government & Enterprise Business Component Library based on the Avalonia UI framework, providing 40+ high-quality business components suitable for building enterprise-level desktop applications.

## Features

- **40+ Business Components**: Covers common business scenarios such as forms, tables, navigation, feedback, date/time, etc.
- **Declarative Animations**: Declarative transition animations based on a token system
- **Theme Customization**: Supports light/dark theme switching and primary color customization
- **Comprehensive Accessibility Support**: Built-in screen reader support
- **TypeScript-style Skill Documentation**: Quick reference guide for component usage

## Component List

### Form Controls

| Component | Namespace | Description |
|------|----------|------|
| AvButton | Av.Button | Button, supports variants, sizes, icons, loading states |
| AvTextBox | Av.TextBox | Text Input Box |
| AvNumberInput | Av.NumberInput | Number Input |
| AvCheckBox / AvCheckBoxGroup | Av.CheckBox | Checkbox/Radio and Groups |
| AvRadioButton / AvRadioGroup | Av.RadioButton | Radio Buttons and Groups |
| AvSwitch | Av.Switch | Switch |
| AvSlider / AvRangeSlider | Av.Slider | Slider |

### Date & Time

| Component | Namespace | Description |
|------|----------|------|
| AvDatePicker | Av.DatePicker | Date Picker |
| AvDateRangePicker | Av.DatePicker | Date Range Picker |
| AvDateTimePicker | Av.DatePicker | DateTime Picker |
| AvTimePicker | Av.TimePicker | Time Picker |
| AvCalendarPanel | Av.DatePicker | Calendar Panel |
| AvTimePanel | Av.DatePicker | Time Panel |

### Data Display

| Component | Namespace | Description |
|------|----------|------|
| AvDataGrid | Av.DataGrid | Data Grid, supports virtualization, sorting, selection |
| AvTree | Av.Tree | Tree Control |
| Column / SelectionColumn | Av.Columns | Table Column Definitions |
| AvCard | Av.Card | Card, supports collapse animation |
| AvBreadcrumb | Av.Breadcrumb | Breadcrumb Navigation |

### Selection Controls

| Component | Namespace | Description |
|------|----------|------|
| Select | Av.Select | Dropdown Selection |
| AvSelectTable | Av.SelectTable | Dropdown Table Selection |
| AvSelectTree | Av.SelectTree | Dropdown Tree Selection |
| AvDropdown | Av.Dropdown | Dropdown Menu |

### Form Layout

| Component | Namespace | Description |
|------|----------|------|
| Form | Av.Form | Form Container |
| FormItem | Av.FormItem | Form Item |

### Navigation

| Component | Namespace | Description |
|------|----------|------|
| AvNavMenu | Av.NavMenu | Sidebar Navigation |
| AvTopMenu | Av.TopMenu | Top Navigation |
| AvTabs | Av.Tabs | Tabs |
| AvSteps | Av.Steps | Steps |
| AvPagination | Av.Pagination | Pagination |

### Feedback

| Component | Namespace | Description |
|------|----------|------|
| AvDialog | Av.Dialog | Dialog Box |
| AvDrawer | Av.Drawer | Drawer |
| AvAlert | Av.Alert | Alert Message |
| AvNotification | Av.Notification | Notification |
| AvToast | Av.Toast | Toast Notification |
| AvLoading | Av.Loading | Loading Mask |

### Status & Placeholders

| Component | Namespace | Description |
|------|----------|------|
| AvProgress | Av.Progress | Progress Bar |
| AvSkeleton | Av.Skeleton | Skeleton Screen |
| AvEmpty | Av.Empty | Empty State |
| AvTag | Av.Marker | Tag |
| AvBadge | Av.Marker | Badge |
| AvAvatar | Av.Marker | Avatar |
| AvDivider | Av.Divider | Divider |

## Quick Start

### 1. Install NuGet Package

```bash
dotnet add package Av.Design
```

### 2. Configure App.axaml

```xml
<Application xmlns="https://github.com/avaloniaui"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             x:Class="YourApp.App"
             RequestedThemeVariant="Default">
  <Application.Styles>
    <StyleInclude Source="avares://Av.Design/Themes/Generic.axaml"/>
  </Application.Styles>
</Application>
```

### 3. Initialize App.axaml.cs

```csharp
public override void OnFrameworkInitializationCompleted()
{
    if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
    {
        desktop.MainWindow = new MainWindow();
    }
    base.OnFrameworkInitializationCompleted();
}
```

### 4. Use Components

```xml
<Window xmlns="https://github.com/avaloniaui"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:av="https://av.design/ui"
        Title="Av.Design Example">
  <StackPanel Margin="20">
    <av:AvButton Content="Click Me" Variant="Primary" />
    <av:AvTextBox Placeholder="Please enter content" />
    <av:AvDatePicker />
  </StackPanel>
</Window>
```

## Project Structure

```
av-design/
├── Av.Alert/              # Alert/Warning Component
├── Av.Animation/          # Animation System
├── Av.Breadcrumb/         # Breadcrumb Navigation
├── Av.Button/             # Button Component
├── Av.Card/               # Card Component
├── Av.CheckBox/           # Checkbox Component
├── Av.Columns/            # Table Column System
├── Av.DataGrid/           # Data Grid
├── Av.DatePicker/         # Date & Time Pickers
├── Av.Design/             # Main Library Entry
├── Av.Design.Skill/       # Usage Skill Guides
├── Av.Design.Templates/   # Project Templates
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
Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Dark;

// Switch to Light Theme
Avalonia.Application.Current!.RequestedThemeVariant = ThemeVariant.Light;
```

### Custom Theme

Import a custom theme file in `App.axaml`:

```xml
<Application.Styles>
  <StyleInclude Source="avares://YourApp/Themes/Custom.axaml"/>
</Application.Styles>
```

## Documentation

For detailed usage documentation, please refer to the [Av.Design.Skill](Av.Design.Skill/) directory:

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

## System Requirements

- .NET 10.0+
- Avalonia UI 12.x

## License

MIT License

## Related Links

- [Official Website](https://av.design)
- [Avalonia UI](https://avaloniaui.net/)
- [Gitee Repository](https://gitee.com/zzf_1/av.-design)