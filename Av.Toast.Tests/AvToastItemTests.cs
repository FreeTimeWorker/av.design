using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Av.Toast.Controls;
using Av.Toast.Enums;
using Av.Toast.Events;
using Xunit;

namespace Av.Toast.Tests;

/// <summary>
/// AvToastItem 属性默认值测试（Av.Toast.md §2.1）。
/// </summary>
[Collection("Avalonia")]
public class AvToastItemPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Message_Defaults_To_Null()
    {
        var item = new AvToastItem();
        Assert.Null(item.Message);
    }

    [AvaloniaFact]
    public void Type_Defaults_To_Info()
    {
        var item = new AvToastItem();
        Assert.Equal(ToastType.Info, item.Type);
    }

    [AvaloniaFact]
    public void ShowIcon_Defaults_To_True()
    {
        var item = new AvToastItem();
        Assert.True(item.ShowIcon);
    }

    [AvaloniaFact]
    public void Closable_Defaults_To_True()
    {
        var item = new AvToastItem();
        Assert.True(item.Closable);
    }

    [AvaloniaFact]
    public void Duration_Defaults_To_3000()
    {
        var item = new AvToastItem();
        Assert.Equal(3000, item.Duration);
    }

    [AvaloniaFact]
    public void ShowProgress_Defaults_To_False()
    {
        var item = new AvToastItem();
        Assert.False(item.ShowProgress);
    }

    [AvaloniaFact]
    public void Position_Defaults_To_Top()
    {
        var item = new AvToastItem();
        Assert.Equal(ToastPosition.Top, item.Position);
    }

    [AvaloniaFact]
    public void Size_Defaults_To_MD()
    {
        var item = new AvToastItem();
        Assert.Equal(ToastSize.MD, item.Size);
    }

    [AvaloniaFact]
    public void IsPaused_Defaults_To_False()
    {
        var item = new AvToastItem();
        Assert.False(item.IsPaused);
    }

    [AvaloniaFact]
    public void ToastId_Defaults_To_Null()
    {
        var item = new AvToastItem();
        Assert.Null(item.ToastId);
    }

    [AvaloniaFact]
    public void Progress_Defaults_To_Zero()
    {
        var item = new AvToastItem();
        Assert.Equal(0d, item.Progress);
    }

    [AvaloniaFact]
    public void RemainingTime_Defaults_To_Duration()
    {
        var item = new AvToastItem();
        Assert.Equal(3000d, item.RemainingTime);
    }
}

/// <summary>
/// AvToastItem.EffectiveIcon 派生属性测试（§2.1 只读派生属性）。
/// </summary>
[Collection("Avalonia")]
public class AvToastItemEffectiveIconTests
{
    [AvaloniaFact]
    public void EffectiveIcon_Returns_Default_Path_Data_For_Info()
    {
        var item = new AvToastItem();
        Assert.NotNull(item.EffectiveIcon);
        Assert.IsType<string>(item.EffectiveIcon);
        Assert.NotEmpty((string)item.EffectiveIcon!);
    }

    [AvaloniaFact]
    public void EffectiveIcon_NonEmpty_For_All_Types()
    {
        Assert.NotEmpty((string)new AvToastItem { Type = ToastType.Success }.EffectiveIcon!);
        Assert.NotEmpty((string)new AvToastItem { Type = ToastType.Warning }.EffectiveIcon!);
        Assert.NotEmpty((string)new AvToastItem { Type = ToastType.Error }.EffectiveIcon!);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Uses_Custom_Icon_When_Set()
    {
        var custom = "M0,0 L10,10";
        var item = new AvToastItem { Icon = custom };

        Assert.Same(custom, item.EffectiveIcon);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Passes_Through_Control_Icon()
    {
        var control = new TextBlock { Text = "icon" };
        var item = new AvToastItem { Icon = control };

        Assert.Same(control, item.EffectiveIcon);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Restores_Type_Default_When_Icon_Cleared()
    {
        var item = new AvToastItem { Type = ToastType.Success, Icon = "M0,0 L10,10" };

        item.Icon = null;

        Assert.NotNull(item.EffectiveIcon);
        Assert.NotEqual("M0,0 L10,10", (string)item.EffectiveIcon!);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Follows_Type_Change()
    {
        var item = new AvToastItem { Type = ToastType.Info };
        var infoIcon = (string)item.EffectiveIcon!;

        item.Type = ToastType.Error;

        Assert.NotEqual(infoIcon, (string)item.EffectiveIcon!);
    }
}

/// <summary>
/// AvToastItem.IsCountingDown / Progress / RemainingTime 派生属性测试（§2.1）。
/// <para>注意：构造时未调用 UpdateCountingDown（详见失败用例根因），初始 IsCountingDown 需经属性变化后才同步。</para>
/// </summary>
[Collection("Avalonia")]
public class AvToastItemCountDownTests
{
    [AvaloniaFact]
    public void IsCountingDown_Initial_State_True_For_Default_Item()
    {
        // 文档 §18.3 #19 + 属性注释：IsCountingDown = (Duration > 0 && !IsPaused)。
        // 默认 Duration=3000 > 0 且 IsPaused=false → 构造后即应为 true。
        // 实测：ctor 未调用 UpdateCountingDown()，初始为 false → 组件缺陷（保留失败，见报告根因）。
        var item = new AvToastItem();
        Assert.True(item.IsCountingDown);
    }

    [AvaloniaFact]
    public void IsCountingDown_True_When_Duration_GreaterThanZero_And_NotPaused()
    {
        // 文档 §18.3 #19：Duration>0 && !IsPaused → IsCountingDown == true
        var item = new AvToastItem { Duration = 3000, IsPaused = false };

        // 触发一次属性变化让 UpdateCountingDown 生效（Duration 先改 0 再改回）
        item.Duration = 0;
        item.Duration = 3000;

        Assert.True(item.IsCountingDown);
    }

    [AvaloniaFact]
    public void IsCountingDown_False_When_Duration_Zero()
    {
        var item = new AvToastItem { Duration = 0 };

        Assert.False(item.IsCountingDown);
    }

    [AvaloniaFact]
    public void IsCountingDown_False_When_Paused()
    {
        var item = new AvToastItem { Duration = 3000 };
        item.IsPaused = true;

        Assert.False(item.IsCountingDown);
    }

    [AvaloniaFact]
    public void IsCountingDown_Toggles_With_IsPaused()
    {
        var item = new AvToastItem();
        item.Duration = 0;      // 先复位计数态
        item.Duration = 3000;   // 重新启动 → 计数中
        Assert.True(item.IsCountingDown);

        item.IsPaused = true;
        Assert.False(item.IsCountingDown);

        item.IsPaused = false;
        Assert.True(item.IsCountingDown);
    }

    [AvaloniaFact]
    public void RemainingTime_And_Progress_Initial_State_After_StartTimer()
    {
        // StartTimer 由 ToastHost.AddToast 触发（internal，经反射）
        var host = new AvToastHost();
        var item = new AvToastItem { Duration = 5000 };
        ToastTestHelper.AddToast(host, item);

        // 计时未推进（headless 不推进真实时间）：剩余时间 == Duration，进度 == 0
        Assert.Equal(5000d, item.RemainingTime);
        Assert.Equal(0d, item.Progress);
        Assert.True(item.IsCountingDown);
    }
}

/// <summary>
/// AvToastItem 事件契约测试（§4）：Closed（ToastClosedEventArgs）、Paused、Resumed、幂等。
/// </summary>
[Collection("Avalonia")]
public class AvToastItemEventTests
{
    [AvaloniaFact]
    public void Closed_Raised_With_ToastId_Type_ClosedBy()
    {
        var item = new AvToastItem { ToastId = "toast_1", Type = ToastType.Warning };
        ToastClosedEventArgs? args = null;
        item.Closed += (_, e) => args = e;

        ToastTestHelper.CloseItem(item, ToastCloseReason.Manual);

        Assert.NotNull(args);
        Assert.Equal("toast_1", args!.ToastId);
        Assert.Equal(ToastType.Warning, args.Type);
        Assert.Equal(ToastCloseReason.Manual, args.ClosedBy);
        Assert.Same(item, args.Source);
    }

    [AvaloniaFact]
    public void Closed_Is_Idempotent_Second_Close_Not_Raised()
    {
        var item = new AvToastItem { ToastId = "toast_1" };
        var count = 0;
        item.Closed += (_, _) => count++;

        ToastTestHelper.CloseItem(item, ToastCloseReason.Manual);
        ToastTestHelper.CloseItem(item, ToastCloseReason.Timeout);
        ToastTestHelper.CloseItem(item, ToastCloseReason.Click);

        Assert.Equal(1, count);
    }

    [AvaloniaFact]
    public void Paused_And_Resumed_Raised_On_IsPaused_Toggle()
    {
        var item = new AvToastItem();
        var paused = 0;
        var resumed = 0;
        item.Paused += (_, _) => paused++;
        item.Resumed += (_, _) => resumed++;

        item.IsPaused = true;
        Assert.Equal(1, paused);
        Assert.Equal(0, resumed);

        item.IsPaused = false;
        Assert.Equal(1, paused);
        Assert.Equal(1, resumed);
    }

    [AvaloniaFact]
    public void Paused_Not_ReRaised_When_IsPaused_Already_True()
    {
        var item = new AvToastItem();
        var paused = 0;
        item.Paused += (_, _) => paused++;

        item.IsPaused = true;
        item.IsPaused = true; // 同值：不触发变化，不重复触发

        Assert.Equal(1, paused);
    }

    [AvaloniaFact]
    public void Closed_Event_Is_Bubble_Routed()
    {
        var item = new AvToastItem { ToastId = "t" };
        var raised = false;
        item.AddHandler(AvToastItem.ClosedEvent, (_, _) => raised = true, Avalonia.Interactivity.RoutingStrategies.Bubble);

        ToastTestHelper.CloseItem(item, ToastCloseReason.Click);

        Assert.True(raised);
    }
}

/// <summary>
/// AvToastItem 伪类测试（§7.1）。
/// </summary>
[Collection("Avalonia")]
public class AvToastItemPseudoClassTests
{
    [AvaloniaFact]
    public void Type_Updates_Type_PseudoClasses()
    {
        var item = new AvToastItem();
        Assert.Contains(":info", item.Classes);

        item.Type = ToastType.Success;
        Assert.Contains(":success", item.Classes);
        Assert.DoesNotContain(":info", item.Classes);

        item.Type = ToastType.Error;
        Assert.Contains(":error", item.Classes);
        Assert.DoesNotContain(":success", item.Classes);
    }

    [AvaloniaFact]
    public void Size_Updates_Size_PseudoClasses()
    {
        var item = new AvToastItem();
        Assert.Contains(":size-md", item.Classes);

        item.Size = ToastSize.SM;
        Assert.Contains(":size-sm", item.Classes);
        Assert.DoesNotContain(":size-md", item.Classes);

        item.Size = ToastSize.LG;
        Assert.Contains(":size-lg", item.Classes);
        Assert.DoesNotContain(":size-sm", item.Classes);
    }

    [AvaloniaFact]
    public void Position_Updates_Position_PseudoClasses()
    {
        var item = new AvToastItem();
        Assert.Contains(":position-top", item.Classes);

        item.Position = ToastPosition.TopRight;
        Assert.Contains(":position-topright", item.Classes);
        Assert.DoesNotContain(":position-top", item.Classes);

        item.Position = ToastPosition.BottomLeft;
        Assert.Contains(":position-bottomleft", item.Classes);
        Assert.DoesNotContain(":position-topright", item.Classes);

        item.Position = ToastPosition.Bottom;
        Assert.Contains(":position-bottom", item.Classes);
    }

    [AvaloniaFact]
    public void Closable_Updates_Closable_PseudoClass()
    {
        var item = new AvToastItem { Closable = false };
        Assert.DoesNotContain(":closable", item.Classes);

        item.Closable = true;
        Assert.Contains(":closable", item.Classes);
    }

    [AvaloniaFact]
    public void HasIcon_PseudoClass_Depends_On_ShowIcon_And_EffectiveIcon()
    {
        var item = new AvToastItem();
        Assert.Contains(":has-icon", item.Classes); // ShowIcon=true 且默认图标非空

        item.ShowIcon = false;
        Assert.DoesNotContain(":has-icon", item.Classes);

        item.ShowIcon = true;
        Assert.Contains(":has-icon", item.Classes);
    }

    [AvaloniaFact]
    public void ShowProgress_Updates_HasProgress_PseudoClass()
    {
        var item = new AvToastItem();
        Assert.DoesNotContain(":has-progress", item.Classes);

        item.ShowProgress = true;
        Assert.Contains(":has-progress", item.Classes);

        item.ShowProgress = false;
        Assert.DoesNotContain(":has-progress", item.Classes);
    }

    [AvaloniaFact]
    public void IsPaused_Updates_Paused_PseudoClass()
    {
        var item = new AvToastItem();
        Assert.DoesNotContain(":paused", item.Classes);

        item.IsPaused = true;
        Assert.Contains(":paused", item.Classes);

        item.IsPaused = false;
        Assert.DoesNotContain(":paused", item.Classes);
    }
}
