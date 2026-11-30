using Avalonia.Controls;
using Avalonia.Interactivity;

namespace AvGallery.Views.DatePickerDemo;

/// <summary>
/// AvDatePicker 组件演示页 code-behind。
/// <para>演示 DateSelected 事件订阅 + 路由分发到 ViewModel。</para>
/// </summary>
public partial class DatePickerDemoView : UserControl
{
    public DatePickerDemoView()
    {
        InitializeComponent();
    }

    /// <summary>快捷选择事件转发到 ViewModel。</summary>
    private void OnShortcutDateSelected(object? sender, Av.DatePicker.Events.DateChangedEventArgs e)
    {
        if (DataContext is DatePickerDemoViewModel vm)
        {
            vm.OnShortcutDateSelected(sender, e);
        }
    }

    /// <summary>返回按钮（演示 Local 路由跳转）。</summary>
    private void OnBackClick(object? sender, RoutedEventArgs e)
    {
        if (DataContext is DatePickerDemoViewModel vm && vm.GoBackCommand.CanExecute(null))
        {
            vm.GoBackCommand.Execute(null);
        }
    }
}
