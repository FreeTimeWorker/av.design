using Avalonia.Controls;
using Av.RadioButton.Events;
using AvGallery.Views.RadioButtonDemo;

namespace AvGallery.Views.RadioButtonDemo;

public partial class RadioButtonDemoView : UserControl
{
    public RadioButtonDemoView()
    {
        InitializeComponent();
    }

    /// <summary>区 2：AvRadioGroup 的 SelectionChanging 事件（Tunnel，可取消）。</summary>
    private void OnSelectionChanging(object? sender, RadioGroupSelectionChangingEventArgs e)
    {
        if (DataContext is RadioButtonDemoViewModel vm)
        {
            vm.OnSelectionChanging(sender, e);
        }
    }

    /// <summary>区 2：AvRadioGroup 的 SelectionChanged 事件 Old/New Value+Item 展示。</summary>
    private void OnSelectionChanged(object? sender, RadioGroupSelectionChangedEventArgs e)
    {
        if (DataContext is RadioButtonDemoViewModel vm)
        {
            vm.OnSelectionChanged(sender, e);
        }
    }
}
