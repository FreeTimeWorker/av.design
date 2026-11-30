using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Design.Views.FilePage;

public partial class FilePageView : UserControl
{
    public FilePageView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }
    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        if (DataContext is FilePageViewModel vm)
        {
            // 获取当前窗口并赋值
            vm.Window = TopLevel.GetTopLevel(this) as Window;
        }
    }
}
