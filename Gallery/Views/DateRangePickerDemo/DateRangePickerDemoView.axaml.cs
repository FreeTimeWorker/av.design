using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvGallery.Views.DateRangePickerDemo;

/// <summary>
/// DateRangePicker Demo 视图。
/// </summary>
public partial class DateRangePickerDemoView : UserControl
{
    public DateRangePickerDemoView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}