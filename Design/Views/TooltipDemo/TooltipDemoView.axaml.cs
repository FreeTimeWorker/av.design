using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace Design.Views.TooltipDemo;

public partial class TooltipDemoView : UserControl
{
    public TooltipDemoView()
    {
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
