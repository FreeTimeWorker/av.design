using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using AvGallery.Views.SelectTreeDemo;

namespace AvGallery.Views.SelectTreeDemo;

public partial class SelectTreeDemoView : UserControl
{
    public SelectTreeDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 3：级联多选外壳的选中变化 → 汇总 Tag 内容（含选中数；半选父不上报的边界见描述文案）。</summary>
    private void OnCascadeSelectionChanged(object? sender, SelectionChangedEventArgs e)
    {
        if (DataContext is not SelectTreeDemoViewModel vm || sender is not Av.Select.Select shell)
        {
            return;
        }
        vm.RefreshCascadeSummary(shell.SelectedItems?.Cast<object>() ?? Enumerable.Empty<object>());
    }
}
