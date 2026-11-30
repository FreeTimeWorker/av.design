using Avalonia.Controls;
using Av.Dropdown.Controls;
using Av.Dropdown.Events;

namespace AvGallery.Views.DropdownDemo;

public partial class DropdownDemoView : UserControl
{
    private DropdownDemoViewModel? _viewModel;

    public DropdownDemoView()
    {
        InitializeComponent();
        DataContextChanged += (_, _) => _viewModel = DataContext as DropdownDemoViewModel;
    }

    /// <summary>区 7：自定义 ItemTemplate 菜单的 ItemClicked 事件订阅（§18 区 7）。</summary>
    private void OnColorMenuClicked(object? sender, ItemClickedEventArgs e)
    {
        if (e.Item is DemoColorItem item)
        {
            _viewModel?.OnColorItemClicked(item);
        }
    }
}
