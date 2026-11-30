using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.DatePicker.Events;

namespace AvGallery.Views.DateTimePickerDemo;

/// <summary>
/// AvDateTimePicker Demo 视图 code-behind。
/// </summary>
public partial class DateTimePickerDemoView : UserControl
{
    public DateTimePickerDemoView()
    {
        InitializeComponent();
    }

    /// <summary>
    /// 处理 DateTimeSelected 事件，委托给 ViewModel 记录日志。
    /// </summary>
    private void OnDateTimeSelected(object? sender, DateTimeChangedEventArgs e)
    {
        if (DataContext is DateTimePickerDemoViewModel vm)
        {
            vm.OnDateTimeSelected(sender, e);
        }
    }
}