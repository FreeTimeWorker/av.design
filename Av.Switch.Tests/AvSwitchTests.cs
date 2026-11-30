using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Av.Switch.Controls;
using Av.Switch.Enums;
using Av.Switch.Events;
using Xunit;

namespace Av.Switch.Tests;

/// <summary>
/// AvSwitch 派生属性（DirectProperty）行为契约测试。
/// 详细规格参见 <c>Av.Switch.md</c> §4。
/// </summary>
[Collection("Avalonia")]
public class AvSwitchDirectPropertyTests
{
    [AvaloniaFact]
    public void IsOn_True_When_IsChecked_True()
    {
        var sw = new AvSwitch { IsChecked = true };
        Assert.True(sw.IsOn);
    }

    [AvaloniaFact]
    public void IsOn_False_When_IsChecked_False()
    {
        var sw = new AvSwitch { IsChecked = false };
        Assert.False(sw.IsOn);
    }

    [AvaloniaFact]
    public void IsOn_False_When_IsChecked_Null_Indeterminate()
    {
        var sw = new AvSwitch { IsThreeState = true, IsChecked = null };
        Assert.False(sw.IsOn); // 半选态返回 false
    }

    [AvaloniaFact]
    public void IsChecked_Defaults_To_False()
    {
        var sw = new AvSwitch();
        Assert.Equal(false, sw.IsChecked);
    }

    [AvaloniaFact]
    public void Size_Defaults_To_MD()
    {
        var sw = new AvSwitch();
        Assert.Equal(SwitchSize.MD, sw.Size);
    }

    [AvaloniaFact]
    public void LabelPlacement_Defaults_To_Right()
    {
        var sw = new AvSwitch();
        Assert.Equal(SwitchLabelPlacement.Right, sw.LabelPlacement);
    }

    [AvaloniaFact]
    public void LoadingState_Defaults_To_None()
    {
        var sw = new AvSwitch();
        Assert.Equal(SwitchLoadingState.None, sw.LoadingState);
    }

    [AvaloniaFact]
    public void IsLoading_Defaults_To_False()
    {
        var sw = new AvSwitch();
        Assert.False(sw.IsLoading);
    }

    [AvaloniaFact]
    public void HasError_Defaults_To_False()
    {
        var sw = new AvSwitch();
        Assert.False(sw.HasError);
    }
}

/// <summary>
/// AvSwitch.EffectiveIsEnabled 派生属性测试。
/// <para>详细规格：<c>Av.Switch.md</c> §4.2 —— <c>IsEnabled &amp;&amp; !IsLoading</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSwitchEffectiveIsEnabledTests
{
    [AvaloniaFact]
    public void EffectiveIsEnabled_True_When_Enabled_And_NotLoading()
    {
        var sw = new AvSwitch { IsEnabled = true, IsLoading = false };
        Assert.True(sw.EffectiveIsEnabled);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_False_When_Disabled()
    {
        var sw = new AvSwitch { IsEnabled = false, IsLoading = false };
        Assert.False(sw.EffectiveIsEnabled);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_False_When_Loading()
    {
        var sw = new AvSwitch { IsEnabled = true, IsLoading = true };
        Assert.False(sw.EffectiveIsEnabled);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_False_When_Disabled_And_Loading()
    {
        var sw = new AvSwitch { IsEnabled = false, IsLoading = true };
        Assert.False(sw.EffectiveIsEnabled);
    }

    [AvaloniaFact]
    public void EffectiveIsEnabled_Reflects_IsLoading_Change()
    {
        var sw = new AvSwitch();
        Assert.True(sw.EffectiveIsEnabled);

        sw.IsLoading = true;
        Assert.False(sw.EffectiveIsEnabled);

        sw.IsLoading = false;
        Assert.True(sw.EffectiveIsEnabled);
    }
}

/// <summary>
/// AvSwitch.IsCheckedChanged 路由事件测试。
/// <para>详细规格：<c>Av.Switch.md</c> §5 / §6.1。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSwitchIsCheckedChangedEventTests
{
    [AvaloniaFact]
    public void IsCheckedChanged_Raised_When_IsChecked_Toggles()
    {
        var sw = new AvSwitch { IsChecked = false };
        SwitchIsCheckedChangedEventArgs? captured = null;
        sw.IsCheckedChanged += (_, e) => captured = e;

        sw.IsChecked = true;

        Assert.NotNull(captured);
        Assert.Equal(false, captured!.OldValue);
        Assert.Equal(true, captured.NewValue);
        Assert.Same(sw, captured.Source);
    }

    [AvaloniaFact]
    public void IsCheckedChanged_IsUserInitiated_False_For_Programmatic_Change()
    {
        var sw = new AvSwitch { IsChecked = false };
        SwitchIsCheckedChangedEventArgs? captured = null;
        sw.IsCheckedChanged += (_, e) => captured = e;

        sw.IsChecked = true; // 编程式设置 → 非用户主动

        Assert.NotNull(captured);
        Assert.False(captured!.IsUserInitiated);
    }

    [AvaloniaFact]
    public void IsCheckedChanged_Raised_With_Correct_Indeterminate_Value()
    {
        var sw = new AvSwitch { IsChecked = false, IsThreeState = true };
        SwitchIsCheckedChangedEventArgs? captured = null;
        sw.IsCheckedChanged += (_, e) => captured = e;

        sw.IsChecked = null; // 半选态

        Assert.NotNull(captured);
        Assert.False(captured!.OldValue);
        Assert.Null(captured.NewValue);
    }

    [AvaloniaFact]
    public void IsCheckedChanged_Not_Raised_When_Value_Unchanged()
    {
        var sw = new AvSwitch { IsChecked = true };
        var count = 0;
        sw.IsCheckedChanged += (_, _) => count++;

        sw.IsChecked = true; // 同值不应触发

        Assert.Equal(0, count);
    }
}

/// <summary>
/// AvSwitch 加载态测试。
/// <para>详细规格：<c>Av.Switch.md</c> §5 / §7.3 / §14 —— <c>IsLoading=true</c> 强制 <c>LoadingState=Loading</c>，
/// <c>IsLoading=true</c> 期间不改变 <c>IsChecked</c>。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSwitchLoadingStateTests
{
    [AvaloniaFact]
    public void IsLoading_True_Forces_LoadingState_To_Loading()
    {
        var sw = new AvSwitch { IsLoading = false, LoadingState = SwitchLoadingState.None };
        sw.IsLoading = true;

        Assert.Equal(SwitchLoadingState.Loading, sw.LoadingState);
    }

    [AvaloniaFact]
    public void LoadingState_Success_And_Error_Coexist_With_IsLoading_False()
    {
        var sw = new AvSwitch { IsLoading = false, LoadingState = SwitchLoadingState.Success };
        Assert.Equal(SwitchLoadingState.Success, sw.LoadingState);

        sw.LoadingState = SwitchLoadingState.Error;
        Assert.Equal(SwitchLoadingState.Error, sw.LoadingState);
    }

    [AvaloniaFact]
    public void IsLoadingChanged_Raised_When_IsLoading_Toggles()
    {
        var sw = new AvSwitch();
        SwitchLoadingChangedEventArgs? captured = null;
        sw.IsLoadingChanged += (_, e) => captured = e;

        sw.IsLoading = true;

        Assert.NotNull(captured);
        Assert.False(captured!.OldValue);
        Assert.True(captured.NewValue);
    }

    [AvaloniaFact]
    public void IsLoading_Does_Not_Change_IsChecked_On_Assignment()
    {
        var sw = new AvSwitch { IsChecked = false };
        sw.IsLoading = true;
        // IsLoading 不会改变 IsChecked（ToggleButton 基类在 IsEnabled=false 时也不会响应点击）
        Assert.False(sw.IsChecked);
    }
}

/// <summary>
/// AvSwitch 伪类测试（基础骨架层级：仅验证基础派生属性驱动伪类，不涉及模板视觉）。
/// <para>详细规格：<c>Av.Switch.md</c> §10。</para>
/// </summary>
[Collection("Avalonia")]
public class AvSwitchPseudoClassTests
{
    [AvaloniaFact]
    public void Size_Changes_Update_PseudoClasses()
    {
        var sw = new AvSwitch();
        Assert.Contains(":size-md", sw.Classes);

        sw.Size = SwitchSize.SM;
        Assert.Contains(":size-sm", sw.Classes);
        Assert.DoesNotContain(":size-md", sw.Classes);

        sw.Size = SwitchSize.LG;
        Assert.Contains(":size-lg", sw.Classes);
        Assert.DoesNotContain(":size-sm", sw.Classes);
    }

    [AvaloniaFact]
    public void LabelPlacement_Changes_Update_PseudoClasses()
    {
        var sw = new AvSwitch();
        Assert.Contains(":label-right", sw.Classes);

        sw.LabelPlacement = SwitchLabelPlacement.Left;
        Assert.Contains(":label-left", sw.Classes);
        Assert.DoesNotContain(":label-right", sw.Classes);
    }

    [AvaloniaFact]
    public void HasError_Updates_Error_PseudoClass()
    {
        var sw = new AvSwitch();
        Assert.DoesNotContain(":error", sw.Classes);

        sw.HasError = true;
        Assert.Contains(":error", sw.Classes);

        sw.HasError = false;
        Assert.DoesNotContain(":error", sw.Classes);
    }

    [AvaloniaFact]
    public void IsLoading_Updates_StateLoading_PseudoClass()
    {
        var sw = new AvSwitch();
        Assert.DoesNotContain(":state-loading", sw.Classes);

        sw.IsLoading = true;
        Assert.Contains(":state-loading", sw.Classes);

        sw.IsLoading = false;
        Assert.DoesNotContain(":state-loading", sw.Classes);
    }

    [AvaloniaFact]
    public void LoadingState_Success_Updates_StateSuccess_PseudoClass()
    {
        var sw = new AvSwitch { IsLoading = false };
        Assert.DoesNotContain("state-success", sw.Classes);

        sw.LoadingState = SwitchLoadingState.Success;
        Assert.Contains(":state-success", sw.Classes);
    }

    [AvaloniaFact]
    public void LoadingState_Error_Updates_StateError_PseudoClass()
    {
        var sw = new AvSwitch { IsLoading = false };
        Assert.DoesNotContain("state-error", sw.Classes);

        sw.LoadingState = SwitchLoadingState.Error;
        Assert.Contains(":state-error", sw.Classes);
    }
}

/// <summary>
/// AvSwitch 模板应用测试 —— 验证实例化不抛异常（骨架层不依赖 Template 视觉）。
/// 模板视觉测试由 Demo 窗口 + 集成测试覆盖，此处仅保证类型可实例化。
/// </summary>
[Collection("Avalonia")]
public class AvSwitchTemplateTests
{
    [AvaloniaFact]
    public void AvSwitch_Can_Be_Instantiated_Without_Template()
    {
        var sw = new AvSwitch();
        Assert.NotNull(sw);
        Assert.Equal(SwitchSize.MD, sw.Size);
    }

    [AvaloniaFact]
    public void AvSwitch_Defaults_Are_Consistent()
    {
        var sw = new AvSwitch();
        Assert.False(sw.IsChecked ?? false);
        Assert.False(sw.IsLoading);
        Assert.False(sw.HasError);
        Assert.False(sw.HasFocus);
        Assert.True(sw.EffectiveIsEnabled);
        Assert.False(sw.IsOn);
        Assert.Equal(SwitchLabelPlacement.Right, sw.LabelPlacement);
        Assert.Equal(SwitchLoadingState.None, sw.LoadingState);
    }
}
