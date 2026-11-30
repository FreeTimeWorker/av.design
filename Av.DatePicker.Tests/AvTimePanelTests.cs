using Avalonia.Headless.XUnit;
using Av.DatePicker.Controls;
using Av.DatePicker.Events;
using Xunit;

namespace Av.DatePicker.Tests;

/// <summary>
/// AvTimePanel 测试：HourItems / MinuteItems / SecondItems / AmPmItems 数量与内容、
/// ShowSeconds 派生、选中态刷新、SelectedTimeChanged / 触界事件。
/// <para>详细规格：<c>Av.TimePicker.md</c> §13（面板控件）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvTimePanelTests
{
    #region 时间项生成

    [AvaloniaFact]
    public void HourItems_24_Items_By_Default()
    {
        var panel = new AvTimePanel();
        Assert.Equal(24, panel.HourItems.Count);
        Assert.Equal(0, panel.HourItems[0].Value);
        Assert.Equal("00", panel.HourItems[0].DisplayText);
        Assert.Equal(23, panel.HourItems[23].Value);
        Assert.Equal("23", panel.HourItems[23].DisplayText);
        Assert.All(panel.HourItems, i => Assert.Equal(TimeItemKind.Hour, i.Kind));
        Assert.All(panel.HourItems, i => Assert.False(i.IsDisabled));
    }

    [AvaloniaFact]
    public void HourItems_12_Items_When_Use12Hours()
    {
        var panel = new AvTimePanel { Use12Hours = true };
        Assert.Equal(12, panel.HourItems.Count);
        Assert.Equal(1, panel.HourItems[0].Value);
        Assert.Equal("01", panel.HourItems[0].DisplayText);
        Assert.Equal(12, panel.HourItems[11].Value);
        Assert.Equal("12", panel.HourItems[11].DisplayText);
    }

    [AvaloniaFact]
    public void MinuteItems_Count_Follows_MinuteStep()
    {
        var panel = new AvTimePanel();
        Assert.Equal(60, panel.MinuteItems.Count);
        Assert.All(panel.MinuteItems, i => Assert.Equal(TimeItemKind.Minute, i.Kind));

        panel.MinuteStep = 15;
        Assert.Equal(4, panel.MinuteItems.Count);
        Assert.Equal(new[] { 0, 15, 30, 45 }, panel.MinuteItems.Select(i => i.Value));
        Assert.Equal(new[] { "00", "15", "30", "45" }, panel.MinuteItems.Select(i => i.DisplayText));

        panel.MinuteStep = 10;
        Assert.Equal(6, panel.MinuteItems.Count);
    }

    [AvaloniaFact]
    public void MinuteStep_Zero_Is_Treated_As_One()
    {
        var panel = new AvTimePanel { MinuteStep = 0 };
        Assert.Equal(60, panel.MinuteItems.Count);
    }

    [AvaloniaFact]
    public void SecondItems_Count_Follows_SecondStep()
    {
        var panel = new AvTimePanel();
        Assert.Equal(60, panel.SecondItems.Count);
        Assert.All(panel.SecondItems, i => Assert.Equal(TimeItemKind.Second, i.Kind));

        panel.SecondStep = 30;
        Assert.Equal(2, panel.SecondItems.Count);
        Assert.Equal(new[] { 0, 30 }, panel.SecondItems.Select(i => i.Value));
    }

    [AvaloniaFact]
    public void AmPmItems_Empty_By_Default()
    {
        var panel = new AvTimePanel();
        Assert.Empty(panel.AmPmItems);
    }

    [AvaloniaFact]
    public void AmPmItems_Two_Items_When_Use12Hours()
    {
        var panel = new AvTimePanel { Use12Hours = true };
        Assert.Equal(2, panel.AmPmItems.Count);
        Assert.Equal("AM", panel.AmPmItems[0].DisplayText);
        Assert.Equal(0, panel.AmPmItems[0].Value);
        Assert.Equal("PM", panel.AmPmItems[1].DisplayText);
        Assert.Equal(1, panel.AmPmItems[1].Value);
        Assert.All(panel.AmPmItems, i => Assert.Equal(TimeItemKind.AmPm, i.Kind));
    }

    #endregion

    #region ShowSeconds

    [AvaloniaFact]
    public void ShowSeconds_False_By_Default()
    {
        var panel = new AvTimePanel();
        Assert.False(panel.ShowSeconds);
    }

    [AvaloniaFact]
    public void ShowSeconds_True_When_Format_Contains_Seconds()
    {
        var panel = new AvTimePanel { Format = "HH:mm:ss" };
        Assert.True(panel.ShowSeconds);
    }

    #endregion

    #region 选中态

    [AvaloniaFact]
    public void SelectedTime_Marks_Hour_Minute_Second_Items()
    {
        var panel = new AvTimePanel { SelectedTime = new TimeSpan(14, 30, 0) };

        Assert.True(panel.HourItems.Single(i => i.Value == 14).IsSelected);
        Assert.True(panel.MinuteItems.Single(i => i.Value == 30).IsSelected);
        Assert.True(panel.SecondItems.Single(i => i.Value == 0).IsSelected);
        Assert.False(panel.HourItems.Single(i => i.Value == 15).IsSelected);
    }

    [AvaloniaFact]
    public void Use12Hours_Selects_12Hour_Equivalent_And_AmPm()
    {
        var panel = new AvTimePanel { Use12Hours = true, SelectedTime = new TimeSpan(14, 30, 0) };

        // 14 时 → 12 小时制显示 2（14 % 12 == 2）
        Assert.True(panel.HourItems.Single(i => i.Value == 2).IsSelected);
        Assert.True(panel.AmPmItems.Single(i => i.Value == 1).IsSelected); // PM
        Assert.False(panel.AmPmItems.Single(i => i.Value == 0).IsSelected);
    }

    [AvaloniaFact]
    public void Midnight_Selects_12_And_AM_When_Use12Hours()
    {
        var panel = new AvTimePanel { Use12Hours = true, SelectedTime = TimeSpan.Zero };

        Assert.True(panel.HourItems.Single(i => i.Value == 12).IsSelected); // 0 % 12 == 12 % 12
        Assert.True(panel.AmPmItems.Single(i => i.Value == 0).IsSelected);  // AM
    }

    #endregion

    #region 事件

    [AvaloniaFact]
    public void SelectedTimeChanged_Raised_On_Change()
    {
        var panel = new AvTimePanel();
        TimeChangedEventArgs? captured = null;
        panel.SelectedTimeChanged += (_, e) => captured = e;

        panel.SelectedTime = new TimeSpan(14, 30, 0);

        Assert.NotNull(captured);
        Assert.Null(captured!.OldTime);
        Assert.Equal(new TimeSpan(14, 30, 0), captured.NewTime);
        Assert.Equal(Enums.TimeChangeSource.Unknown, captured.ChangeSource);
    }

    [AvaloniaFact]
    public void MinTimeReached_Raised_When_SelectedTime_Equals_MinTime()
    {
        var panel = new AvTimePanel { MinTime = new TimeSpan(9, 0, 0) };
        var raised = 0;
        panel.MinTimeReached += (_, _) => raised++;

        panel.SelectedTime = new TimeSpan(9, 0, 0);

        Assert.Equal(1, raised);
    }

    [AvaloniaFact]
    public void MaxTimeReached_Raised_When_SelectedTime_Equals_MaxTime()
    {
        var panel = new AvTimePanel { MaxTime = new TimeSpan(18, 0, 0) };
        var raised = 0;
        panel.MaxTimeReached += (_, _) => raised++;

        panel.SelectedTime = new TimeSpan(18, 0, 0);

        Assert.Equal(1, raised);
    }

    #endregion

    #region 伪类

    [AvaloniaFact]
    public void Use12Hours_Updates_PseudoClass()
    {
        var panel = new AvTimePanel();
        Assert.DoesNotContain(":use-12-hours", panel.Classes);

        panel.Use12Hours = true;
        Assert.Contains(":use-12-hours", panel.Classes);
    }

    [AvaloniaFact]
    public void ShowSeconds_PseudoClass_Updates_When_Format_Changes()
    {
        // 缺陷记录：AvTimePanel FormatProperty.Changed 处理器只 RaisePropertyChanged(ShowSecondsProperty)
        // + RebuildAllItems，未调用 UpdatePseudoClasses（AvTimePanel.cs）→ ":show-seconds" 伪类不随 Format 更新。
        // ShowSeconds 派生属性本身正确更新，但伪类陈旧 → 保留失败测试。
        var panel = new AvTimePanel();
        Assert.False(panel.ShowSeconds);
        Assert.DoesNotContain(":show-seconds", panel.Classes);

        panel.Format = "HH:mm:ss";

        Assert.True(panel.ShowSeconds);                     // 派生属性正确
        Assert.Contains(":show-seconds", panel.Classes);    // 伪类未更新 → 失败
    }

    [AvaloniaFact]
    public void HasValue_PseudoClass_Follows_SelectedTime()
    {
        var panel = new AvTimePanel();
        Assert.DoesNotContain(":has-value", panel.Classes);

        panel.SelectedTime = new TimeSpan(14, 30, 0);
        Assert.Contains(":has-value", panel.Classes);
    }

    #endregion
}
