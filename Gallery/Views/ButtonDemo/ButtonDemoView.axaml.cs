using Avalonia.Controls;
using Avalonia.Markup.Xaml;

namespace AvGallery.Views.ButtonDemo;

public partial class ButtonDemoView : UserControl
{
    public ButtonDemoView()
    {
        InitializeComponent();
        DataContext = new ButtonDemoViewModel();
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}
