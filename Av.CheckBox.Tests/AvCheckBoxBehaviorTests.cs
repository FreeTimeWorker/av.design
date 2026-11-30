using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.CheckBox.Controls;
using Av.CheckBox.Enums;
using Av.CheckBox.Events;
using Xunit;

namespace Av.CheckBox.Tests;

/// <summary>
/// AvCheckBox 属性默认值与派生属性（CheckState / HasFocus）行为契约测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §2 / §4。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxDefaultsAndDerivedTests
{
    [AvaloniaFact]
    public void Defaults_Are_Consistent()
    {
        var cb = new AvCheckBox();
        Assert.Equal(CheckBoxSize.MD, cb.Size);
        Assert.Equal(CheckBoxLabelPlacement.Right, cb.LabelPlacement);
        Assert.Equal(false, cb.IsChecked);
        Assert.False(cb.IsIndeterminate);
        Assert.False(cb.IsThreeState);
        Assert.Null(cb.Label);
        Assert.Null(cb.Value);
        Assert.Null(cb.ErrorMessage);
        Assert.False(cb.HasError);
        Assert.Equal(-1d, cb.LabelSpacing);
        Assert.Equal(CheckState.Unchecked, cb.CheckState);
        Assert.False(cb.HasFocus);
    }

    [AvaloniaFact]
    public void CheckState_Checked_When_IsChecked_True()
    {
        var cb = new AvCheckBox { IsChecked = true };
        Assert.Equal(CheckState.Checked, cb.CheckState);
    }

    [AvaloniaFact]
    public void CheckState_Unchecked_When_IsChecked_False()
    {
        var cb = new AvCheckBox { IsChecked = false };
        Assert.Equal(CheckState.Unchecked, cb.CheckState);
    }

    [AvaloniaFact]
    public void CheckState_Indeterminate_When_IsChecked_Null()
    {
        var cb = new AvCheckBox { IsThreeState = true, IsChecked = null };
        Assert.Equal(CheckState.Indeterminate, cb.CheckState);
    }

    [AvaloniaFact]
    public void CheckState_Reflects_Subsequent_Changes()
    {
        var cb = new AvCheckBox();
        Assert.Equal(CheckState.Unchecked, cb.CheckState);

        cb.IsChecked = true;
        Assert.Equal(CheckState.Checked, cb.CheckState);

        cb.IsChecked = null;
        Assert.Equal(CheckState.Indeterminate, cb.CheckState);

        cb.IsChecked = false;
        Assert.Equal(CheckState.Unchecked, cb.CheckState);
    }
}

/// <summary>
/// AvCheckBox IsChecked ↔ IsIndeterminate 双向联动测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §2 / §8 —— <c>IsIndeterminate=true</c> 等价于 <c>IsChecked=null</c>，
/// 两者任一变化都会传播，且存在防递归保护。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxIndeterminateSyncTests
{
    [AvaloniaFact]
    public void IsChecked_Null_Sets_IsIndeterminate_True()
    {
        var cb = new AvCheckBox { IsChecked = false };
        Assert.False(cb.IsIndeterminate);

        cb.IsChecked = null;
        Assert.True(cb.IsIndeterminate);
    }

    [AvaloniaFact]
    public void IsChecked_True_Sets_IsIndeterminate_False()
    {
        var cb = new AvCheckBox { IsChecked = null };
        Assert.True(cb.IsIndeterminate);

        cb.IsChecked = true;
        Assert.False(cb.IsIndeterminate);
    }

    [AvaloniaFact]
    public void IsIndeterminate_True_Sets_IsChecked_Null()
    {
        var cb = new AvCheckBox { IsChecked = false };
        cb.IsIndeterminate = true;

        Assert.Null(cb.IsChecked);
        Assert.True(cb.IsIndeterminate);
    }

    [AvaloniaFact]
    public void IsIndeterminate_False_When_IsChecked_Null_Resets_To_Unchecked()
    {
        var cb = new AvCheckBox { IsChecked = null };
        Assert.True(cb.IsIndeterminate);

        cb.IsIndeterminate = false;

        // 由半选跳出，退到未选中（防递归）
        Assert.Equal(false, cb.IsChecked);
        Assert.False(cb.IsIndeterminate);
    }

    [AvaloniaFact]
    public void No_Infinite_Recursion_On_Mutual_Sync()
    {
        // 连续互改不应栈溢出 / 死循环
        var cb = new AvCheckBox { IsChecked = false };
        for (var i = 0; i < 100; i++)
        {
            cb.IsChecked = i % 2 == 0 ? null : true;
        }
        Assert.True(cb.IsChecked);
        Assert.False(cb.IsIndeterminate);
    }
}

/// <summary>
/// AvCheckBox CheckStateChanged 路由事件测试。
/// <para>详细规格：<c>Av.CheckBox.md</c> §5 —— Direct 路由，附带 OldValue / NewValue。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxCheckStateChangedEventTests
{
    [AvaloniaFact]
    public void CheckStateChanged_Raised_When_IsChecked_Toggles_With_Old_And_New()
    {
        var cb = new AvCheckBox { IsChecked = false };
        CheckStateChangedEventArgs? captured = null;
        cb.CheckStateChanged += (_, e) => captured = e;

        cb.IsChecked = true;

        Assert.NotNull(captured);
        Assert.Equal(false, captured!.OldValue);
        Assert.Equal(true, captured.NewValue);
        Assert.Same(cb, captured.Source);
    }

    [AvaloniaFact]
    public void CheckStateChanged_Raised_With_Null_For_Indeterminate()
    {
        var cb = new AvCheckBox { IsChecked = true, IsThreeState = true };
        CheckStateChangedEventArgs? captured = null;
        cb.CheckStateChanged += (_, e) => captured = e;

        cb.IsChecked = null;

        Assert.NotNull(captured);
        Assert.Equal(true, captured!.OldValue);
        Assert.Null(captured.NewValue);
    }

    [AvaloniaFact]
    public void CheckStateChanged_Not_Raised_When_Value_Unchanged()
    {
        var cb = new AvCheckBox { IsChecked = true };
        var count = 0;
        cb.CheckStateChanged += (_, _) => count++;

        cb.IsChecked = true; // 同值不触发

        Assert.Equal(0, count);
    }

    [AvaloniaFact]
    public void IsIndeterminate_Change_Raises_CheckStateChanged()
    {
        // IsIndeterminate=true → IsChecked=null → 同样触发 CheckStateChanged
        var cb = new AvCheckBox { IsChecked = false };
        CheckStateChangedEventArgs? captured = null;
        cb.CheckStateChanged += (_, e) => captured = e;

        cb.IsIndeterminate = true;

        Assert.NotNull(captured);
        Assert.Equal(false, captured!.OldValue);
        Assert.Null(captured.NewValue);
    }
}

/// <summary>
/// AvCheckBox 伪类测试（基础骨架层级，不涉及模板视觉）。
/// <para>详细规格：<c>Av.CheckBox.md</c> §13 —— <c>:size-*</c> / <c>:label-*</c> / <c>:error</c> / <c>:three-state</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxPseudoClassTests
{
    [AvaloniaFact]
    public void Size_Changes_Update_PseudoClasses()
    {
        var cb = new AvCheckBox();
        Assert.Contains(":size-md", cb.Classes);

        cb.Size = CheckBoxSize.SM;
        Assert.Contains(":size-sm", cb.Classes);
        Assert.DoesNotContain(":size-md", cb.Classes);

        cb.Size = CheckBoxSize.LG;
        Assert.Contains(":size-lg", cb.Classes);
        Assert.DoesNotContain(":size-sm", cb.Classes);
    }

    [AvaloniaFact]
    public void LabelPlacement_Changes_Update_PseudoClasses()
    {
        var cb = new AvCheckBox();
        Assert.Contains(":label-right", cb.Classes);

        cb.LabelPlacement = CheckBoxLabelPlacement.Left;
        Assert.Contains(":label-left", cb.Classes);
        Assert.DoesNotContain(":label-right", cb.Classes);
    }

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var cb = new AvCheckBox();
        Assert.DoesNotContain(":error", cb.Classes);

        cb.HasError = true;
        Assert.Contains(":error", cb.Classes);

        cb.HasError = false;
        Assert.DoesNotContain(":error", cb.Classes);
    }

    [AvaloniaFact]
    public void IsThreeState_Updates_ThreeState_PseudoClass()
    {
        var cb = new AvCheckBox();
        Assert.DoesNotContain(":three-state", cb.Classes);

        cb.IsThreeState = true;
        Assert.Contains(":three-state", cb.Classes);

        cb.IsThreeState = false;
        Assert.DoesNotContain(":three-state", cb.Classes);
    }
}

/// <summary>
/// AvCheckBox HasFocus 派生属性测试（需挂载到窗口获得焦点）。
/// <para>详细规格：<c>Av.CheckBox.md</c> §2。</para>
/// </summary>
[Collection("Avalonia")]
public class AvCheckBoxHasFocusTests
{
    [AvaloniaFact]
    public void HasFocus_True_After_Focus()
    {
        var cb = new AvCheckBox();
        var window = new Window { Width = 200, Height = 120, Content = cb };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        cb.Focus();
        Dispatcher.UIThread.RunJobs();

        Assert.True(cb.HasFocus);

        window.Close();
    }

    [AvaloniaFact]
    public void HasFocus_False_When_Focus_Lost()
    {
        var cb = new AvCheckBox();
        var other = new AvCheckBox();
        var panel = new Avalonia.Controls.StackPanel { Children = { cb, other } };
        var window = new Window { Width = 200, Height = 120, Content = panel };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        cb.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(cb.HasFocus);

        other.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.False(cb.HasFocus);
        Assert.True(other.HasFocus);

        window.Close();
    }
}
