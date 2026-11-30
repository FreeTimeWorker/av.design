using Avalonia.Controls;
using Av.Switch.Events;

namespace Design.Views.SwitchDemo;

public partial class SwitchDemoView : UserControl
{
    public SwitchDemoView()
    {
        InitializeComponent();
    }

    private void OnIsCheckedChanged(object? sender, SwitchIsCheckedChangedEventArgs e)
    {
        if (DataContext is SwitchDemoViewModel vm)
        {
            var oldValue = e.OldValue?.ToString() ?? "null";
            var newValue = e.NewValue?.ToString() ?? "null";
            vm.UpdateEventLog(oldValue, newValue);
        }
    }
}