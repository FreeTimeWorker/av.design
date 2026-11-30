using Avalonia.Headless.XUnit;
using Av.Steps.Controls;
using Av.Steps.Enums;
using Xunit;

namespace Av.Steps.Tests;

/// <summary>
/// AvStepItem 属性/伪类/可点击性测试（Av.Steps.md §2.3 / §9.2 / §11）。
/// </summary>
[Collection("Avalonia")]
public class AvStepItemTests
{
    [AvaloniaFact]
    public void Defaults_Are_As_Documented()
    {
        var item = new AvStepItem();
        Assert.Equal(0, item.Index);
        Assert.Null(item.Title);
        Assert.Null(item.Description);
        Assert.Null(item.Icon);
        Assert.Equal(StepsStatus.Wait, item.Status);
        Assert.False(item.IsDisabled);
        Assert.False(item.IsLast);
        Assert.False(item.IsClickable);
        Assert.Equal(StepsDirection.Horizontal, item.Direction);
        Assert.Equal(StepsLabelPlacement.Horizontal, item.LabelPlacement);
        Assert.Equal(StepsVariant.Default, item.Variant);
        Assert.Equal(StepsSize.MD, item.Size);
        Assert.False(item.Focusable); // IsClickable=false → 不可聚焦
    }

    [AvaloniaFact]
    public void Status_Updates_Status_PseudoClasses()
    {
        var item = new AvStepItem();
        Assert.Contains(":status-wait", item.Classes);

        item.Status = StepsStatus.Process;
        Assert.Contains(":status-process", item.Classes);
        Assert.DoesNotContain(":status-wait", item.Classes);

        item.Status = StepsStatus.Finish;
        Assert.Contains(":status-finish", item.Classes);

        item.Status = StepsStatus.Error;
        Assert.Contains(":status-error", item.Classes);
        Assert.DoesNotContain(":status-finish", item.Classes);
    }

    [AvaloniaFact]
    public void IsClickable_And_IsDisabled_Drive_Focusable_And_PseudoClasses()
    {
        var item = new AvStepItem();
        Assert.DoesNotContain(":clickable", item.Classes);

        item.IsClickable = true;
        Assert.True(item.Focusable);
        Assert.True(item.IsTabStop);
        Assert.Contains(":clickable", item.Classes);

        item.IsDisabled = true;
        Assert.False(item.Focusable); // Focusable = IsClickable && !IsDisabled
        Assert.Contains(":disabled", item.Classes);
    }

    [AvaloniaFact]
    public void IsLast_And_CustomIcon_Update_PseudoClasses()
    {
        var item = new AvStepItem();
        Assert.DoesNotContain(":last", item.Classes);
        Assert.DoesNotContain(":has-custom-icon", item.Classes);

        item.IsLast = true;
        Assert.Contains(":last", item.Classes);

        item.Icon = "custom";
        Assert.Contains(":has-custom-icon", item.Classes);
    }

    [AvaloniaFact]
    public void Injected_Properties_Update_PseudoClasses()
    {
        // ⚠️ 已知组件缺陷（Av.Steps/Controls/AvStepItem.cs UpdatePseudoClasses）：
        //   文档 §9.2 契约 AvStepItem 维护 :size-*（圈直径/字号联动），实现未设置 Size 伪类
        //   → 断言 :size-sm 预期失败，勿修组件。
        var item = new AvStepItem
        {
            Direction = StepsDirection.Vertical,
            LabelPlacement = StepsLabelPlacement.Vertical,
            Variant = StepsVariant.Dot,
            Size = StepsSize.SM,
        };
        Assert.Contains(":direction-vertical", item.Classes);
        Assert.Contains(":label-vertical", item.Classes);
        Assert.Contains(":variant-dot", item.Classes);
        Assert.Contains(":size-sm", item.Classes);
    }
}
