using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace AvGallery.Views.TimePickerDemo;

/// <summary>
/// AvTimePicker Demo 视图 code-behind。
/// </summary>
public partial class TimePickerDemoView : UserControl
{
    public TimePickerDemoView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 处理 TimeSelected 事件，委托给 ViewModel 记录日志。
    /// </summary>
    private void OnShortcutTimeSelected(object? sender, TimeChangedEventArgs e)
    {
        if (DataContext is TimePickerDemoViewModel vm)
        {
            vm.OnShortcutTimeSelected(sender, e);
        }
    }
}