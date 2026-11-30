using Av.NumberInput.Controls;
using Av.NumberInput.Enums;
using Av.NumberInput.Events;
using Av.TextBox.Enums;
using Xunit;

namespace Av.NumberInput.Tests;

/// <summary>
/// AvNumberInput 派生属性 + 事件触发测试。
/// <para>详细规格参见 <c>Av.NumberInput.md</c> §11（属性联动）/ §13（事件）。</para>
/// </summary>
public class AvNumberInputDerivedPropertyAndEventTests
{
    #region IsAtMin / IsAtMax 派生

    [Fact]
    public void IsAtMin_True_When_Value_Equals_Min()
    {
        var input = new AvNumberInput { Value = 5d, Min = 5d };
        Assert.True(input.IsAtMin);
    }

    [Fact]
    public void IsAtMin_False_When_Value_Differs_From_Min()
    {
        var input = new AvNumberInput { Value = 5d, Min = 0d };
        Assert.False(input.IsAtMin);
    }

    [Fact]
    public void IsAtMin_False_When_Min_Is_Null()
    {
        var input = new AvNumberInput { Value = 0d, Min = null };
        Assert.False(input.IsAtMin);
    }

    [Fact]
    public void IsAtMax_True_When_Value_Equals_Max()
    {
        var input = new AvNumberInput { Value = 100d, Max = 100d };
        Assert.True(input.IsAtMax);
    }

    [Fact]
    public void IsAtMax_False_When_Value_Differs_From_Max()
    {
        var input = new AvNumberInput { Value = 50d, Max = 100d };
        Assert.False(input.IsAtMax);
    }

    [Fact]
    public void IsAtMax_Toggles_When_Max_Changes()
    {
        var input = new AvNumberInput { Value = 50d, Max = 100d };
        Assert.False(input.IsAtMax);

        input.Max = 50d;
        Assert.True(input.IsAtMax);
    }

    [Fact]
    public void IsAtMin_Toggles_When_Value_Changes()
    {
        var input = new AvNumberInput { Value = 5d, Min = 5d };
        Assert.True(input.IsAtMin);

        input.Value = 6d;
        Assert.False(input.IsAtMin);
    }

    #endregion

    #region EffectiveIsEnabled 派生

    [Fact]
    public void EffectiveIsEnabled_True_When_Enabled_And_Not_ReadOnly()
    {
        var input = new AvNumberInput { IsEnabled = true, IsReadOnly = false };
        Assert.True(input.EffectiveIsEnabled);
    }

    [Fact]
    public void EffectiveIsEnabled_False_When_ReadOnly()
    {
        var input = new AvNumberInput { IsEnabled = true, IsReadOnly = true };
        Assert.False(input.EffectiveIsEnabled);
    }

    [Fact]
    public void EffectiveIsEnabled_False_When_Disabled()
    {
        var input = new AvNumberInput { IsEnabled = false, IsReadOnly = false };
        Assert.False(input.EffectiveIsEnabled);
    }

    [Fact]
    public void EffectiveIsEnabled_Updates_When_IsReadOnly_Toggles()
    {
        var input = new AvNumberInput { IsReadOnly = false };
        Assert.True(input.EffectiveIsEnabled);

        input.IsReadOnly = true;
        Assert.False(input.EffectiveIsEnabled);

        input.IsReadOnly = false;
        Assert.True(input.EffectiveIsEnabled);
    }

    #endregion

    #region DisplayText 派生

    [Fact]
    public void DisplayText_Updates_When_Value_Changes()
    {
        var input = new AvNumberInput { Value = 0d };
        Assert.Equal("0", input.DisplayText);

        input.Value = 100d;
        Assert.Equal("100", input.DisplayText);
    }

    [Fact]
    public void DisplayText_Respects_Precision()
    {
        var input = new AvNumberInput { Value = 3.14159d, Precision = 2 };
        Assert.Equal("3.14", input.DisplayText);
    }

    [Fact]
    public void DisplayText_Uses_Custom_Formatter()
    {
        var input = new AvNumberInput
        {
            Value = 50d,
            Formatter = v => $"{v}%"
        };
        Assert.Equal("50%", input.DisplayText);
    }

    [Fact]
    public void DisplayText_Negative_Formats_With_Minus()
    {
        var input = new AvNumberInput { Value = -7d, Precision = 0 };
        Assert.Equal("-7", input.DisplayText);
    }

    #endregion

    #region CommittedValue 派生

    [Fact]
    public void CommittedValue_Defaults_To_Zero_When_No_Commit_Happens()
    {
        // CommittedValue 仅在 TryCommitValue（失焦/Enter）路径里更新；
        // 对象初始化器 set Value 不会改变 CommittedValue（设计意图：Esc 还原到"上次成功提交"）
        var input = new AvNumberInput { Value = 42d };
        Assert.Equal(0d, input.CommittedValue);
    }

    [Fact]
    public void CommittedValue_Does_Not_Auto_Update_When_Value_Setter_Changes()
    {
        // 直接设置 Value 不应改变 CommittedValue（只有 commit 才更新）
        var input = new AvNumberInput { Value = 10d };
        Assert.Equal(0d, input.CommittedValue);

        input.Value = 20d;
        // CommittedValue 仍为 0（从 ctor 以来没有 commit 发生）
        Assert.Equal(0d, input.CommittedValue);
    }

    #endregion

    #region ValueChanged 事件

    [Fact]
    public void ValueChanged_Should_Fire_When_Value_Setter_Changes()
    {
        var input = new AvNumberInput { Value = 0d };
        var fired = false;
        ValueChangedEventArgs? args = null;
        input.ValueChanged += (_, e) => { fired = true; args = e; };

        input.Value = 5d;

        Assert.True(fired);
        Assert.NotNull(args);
        Assert.Equal(0d, args!.OldValue);
        Assert.Equal(5d, args.NewValue);
    }

    [Fact]
    public void ValueChanged_Should_Carry_Source_Unknown_For_Direct_Setter()
    {
        var input = new AvNumberInput { Value = 0d };
        ValueChangeSource? captured = null;
        input.ValueChanged += (_, e) => captured = e.ChangeSource;

        input.Value = 5d;

        Assert.Equal(ValueChangeSource.Unknown, captured);
    }

    [Fact]
    public void ValueChanged_Should_Not_Fire_When_Setting_Same_Value()
    {
        var input = new AvNumberInput { Value = 5d };
        var fireCount = 0;
        input.ValueChanged += (_, _) => fireCount++;

        input.Value = 5d;

        Assert.Equal(0, fireCount);
    }

    #endregion

    #region MinReached / MaxReached 事件

    [Fact]
    public void MaxReached_Should_Fire_When_Value_Crosses_Max()
    {
        var input = new AvNumberInput { Value = 50d, Max = 100d };
        var fired = false;
        input.MaxReached += (_, _) => fired = true;

        input.Value = 100d;

        Assert.True(fired);
    }

    [Fact]
    public void MinReached_Should_Fire_When_Value_Crosses_Min()
    {
        var input = new AvNumberInput { Value = 50d, Min = 0d };
        var fired = false;
        input.MinReached += (_, _) => fired = true;

        input.Value = 0d;

        Assert.True(fired);
    }

    [Fact]
    public void MaxReached_Should_Not_Fire_When_Value_Moves_Away_From_Max()
    {
        var input = new AvNumberInput { Value = 100d, Max = 100d };
        var fireCount = 0;
        input.MaxReached += (_, _) => fireCount++;

        input.Value = 50d;

        Assert.Equal(0, fireCount);
    }

    [Fact]
    public void MinReached_Should_Not_Fire_When_Min_Not_Defined()
    {
        var input = new AvNumberInput { Value = 50d, Min = null };
        var fireCount = 0;
        input.MinReached += (_, _) => fireCount++;

        input.Value = 0d;

        Assert.Equal(0, fireCount);
    }

    #endregion

    #region ValueChangedEventArgs

    [Fact]
    public void ValueChangedEventArgs_Should_Carry_IsUserInitiated_False_For_Unknown_Source()
    {
        var input = new AvNumberInput { Value = 0d };
        bool? isUserInitiated = null;
        input.ValueChanged += (_, e) => isUserInitiated = e.IsUserInitiated;

        input.Value = 5d;

        Assert.False(isUserInitiated);
    }

    [Fact]
    public void ValueChangedEventArgs_Source_Should_Be_AvNumberInput()
    {
        var input = new AvNumberInput { Value = 0d };
        AvNumberInput? captured = null;
        input.ValueChanged += (_, e) => captured = e.Source;

        input.Value = 5d;

        Assert.Same(input, captured);
    }

    [Fact]
    public void ValueChangedEventArgs_ChangeSource_Should_Be_Exposed()
    {
        var input = new AvNumberInput { Value = 0d };
        ValueChangeSource? captured = null;
        input.ValueChanged += (_, e) => captured = e.ChangeSource;

        input.Value = 5d;

        Assert.Equal(ValueChangeSource.Unknown, captured);
    }

    #endregion

    #region StepperClickEventArgs

    [Fact]
    public void StepperClickEventArgs_Direction_And_IsLongPress_Should_Be_Settable()
    {
        var input = new AvNumberInput();
        var args = new StepperClickEventArgs(
            AvNumberInput.StepperClickEvent,
            input,
            StepperDirection.Up,
            isLongPress: true,
            repeatCount: 5);

        Assert.Equal(StepperDirection.Up, args.Direction);
        Assert.True(args.IsLongPress);
        Assert.Equal(5, args.RepeatCount);
        Assert.Same(input, args.Source);
    }

    [Fact]
    public void ValueChangedEventArgs_Constructor_Should_Store_All_Fields()
    {
        var input = new AvNumberInput();
        var args = new ValueChangedEventArgs(
            AvNumberInput.ValueChangedEvent,
            input,
            oldValue: 1d,
            newValue: 2d,
            ValueChangeSource.StepperButton,
            isUserInitiated: true);

        Assert.Equal(1d, args.OldValue);
        Assert.Equal(2d, args.NewValue);
        Assert.Equal(ValueChangeSource.StepperButton, args.ChangeSource);
        Assert.True(args.IsUserInitiated);
        Assert.Same(input, args.Source);
    }

    #endregion
}
