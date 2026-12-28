using System.Reflection;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Xunit;
using FormItemControl = Av.FormItem.Controls.FormItem;

namespace Av.FormItem.Tests;

/// <summary>
/// FormItem 自动绑定（BindingPath）新增控件类型测试：
/// AvDateRangePicker / AvDateTimePicker / AvTimePicker / AvSwitch，
/// 以及通过 Av.Select 外壳承载 AvSelectTree 的组合选择器。
/// </summary>
[Collection("Avalonia")]
public class FormItemBindingTests
{
    private sealed class BindingModel
    {
        public DateTime? RangeStart { get; set; }
        public DateTime? DateTimeValue { get; set; }
        public TimeSpan? TimeValue { get; set; }
        public bool SwitchValue { get; set; }
        public object? SelectValue { get; set; }
    }

    private static T BindContent<T>(T control, object model, string path) where T : Control
    {
        var item = new FormItemControl { Content = control, DataContext = model };
        control.DataContext = model;
        item.BindingPath = path;
        Dispatcher.UIThread.RunJobs();
        return control;
    }

    private static object? InvokeGetControlValue(Control control)
    {
        var method = typeof(FormItemControl).GetMethod("GetControlValue", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.NotNull(method);
        var item = new FormItemControl { Content = control };
        return method!.Invoke(item, new object[] { control });
    }

    [AvaloniaFact]
    public void DateRangePicker_Binds_StartDate_TwoWay()
    {
        var model = new BindingModel { RangeStart = new DateTime(2026, 12, 28) };
        var picker = BindContent(new Av.DatePicker.Controls.AvDateRangePicker(), model, nameof(BindingModel.RangeStart));

        Assert.Equal(new DateTime(2026, 12, 28), picker.StartDate);

        picker.StartDate = new DateTime(2026, 12, 29);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new DateTime(2026, 12, 29), model.RangeStart);
        Assert.Equal(new DateTime(2026, 12, 29), InvokeGetControlValue(picker));
    }

    [AvaloniaFact]
    public void DateTimePicker_Binds_SelectedDateTime_TwoWay()
    {
        var model = new BindingModel { DateTimeValue = new DateTime(2026, 12, 28, 9, 30, 0) };
        var picker = BindContent(new Av.DatePicker.Controls.AvDateTimePicker(), model, nameof(BindingModel.DateTimeValue));

        Assert.Equal(new DateTime(2026, 12, 28, 9, 30, 0), picker.SelectedDateTime);

        picker.SelectedDateTime = new DateTime(2026, 12, 29, 10, 15, 0);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new DateTime(2026, 12, 29, 10, 15, 0), model.DateTimeValue);
        Assert.Equal(new DateTime(2026, 12, 29, 10, 15, 0), InvokeGetControlValue(picker));
    }

    [AvaloniaFact]
    public void TimePicker_Binds_SelectedTime_TwoWay()
    {
        var model = new BindingModel { TimeValue = new TimeSpan(8, 30, 0) };
        var picker = BindContent(new Av.DatePicker.Controls.AvTimePicker(), model, nameof(BindingModel.TimeValue));

        Assert.Equal(new TimeSpan(8, 30, 0), picker.SelectedTime);

        picker.SelectedTime = new TimeSpan(14, 45, 0);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new TimeSpan(14, 45, 0), model.TimeValue);
        Assert.Equal(new TimeSpan(14, 45, 0), InvokeGetControlValue(picker));
    }

    [AvaloniaFact]
    public void AvSwitch_Binds_IsChecked_TwoWay()
    {
        var model = new BindingModel { SwitchValue = true };
        var sw = BindContent(new Av.Switch.Controls.AvSwitch(), model, nameof(BindingModel.SwitchValue));

        Assert.True(sw.IsChecked);

        sw.IsChecked = false;
        Dispatcher.UIThread.RunJobs();
        Assert.False(model.SwitchValue);
        Assert.Equal(false, InvokeGetControlValue(sw));
    }

    [AvaloniaFact]
    public void Select_Hosting_AvSelectTree_Binds_SelectedValue_TwoWay()
    {
        var model = new BindingModel { SelectValue = "A" };
        var panel = new Av.SelectTree.AvSelectTree();
        var select = new Av.Select.Select { DropDownContent = panel };
        BindContent(select, model, nameof(BindingModel.SelectValue));

        Assert.Equal("A", select.SelectedValue);

        select.SelectedValue = "B";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("B", model.SelectValue);
        Assert.Equal("B", InvokeGetControlValue(select));
    }
}
