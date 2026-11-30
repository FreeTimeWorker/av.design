using Av.Progress.Controls;
using Av.Progress.Enums;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Progress.Tests;

/// <summary>
/// AvProgress 伪类契约测试。
/// <para>详细规格：<c>Av.Progress.md</c> §7.1 —— <c>:type-*</c> / <c>:size-*</c> / <c>:status-*</c>，
/// 由 Type / Size / Status 属性变更驱动（Value / Max 不触发伪类刷新）。</para>
/// </summary>
[Collection("Avalonia")]
public class AvProgressPseudoClassTests
{
    [AvaloniaFact]
    public void Default_PseudoClasses_Are_Line_MD_Active()
    {
        var p = new AvProgress();
        Assert.Contains(":type-line", p.Classes);
        Assert.Contains(":size-md", p.Classes);
        Assert.Contains(":status-active", p.Classes);
        Assert.DoesNotContain(":type-circle", p.Classes);
        Assert.DoesNotContain(":size-sm", p.Classes);
        Assert.DoesNotContain(":size-lg", p.Classes);
        Assert.DoesNotContain(":status-success", p.Classes);
        Assert.DoesNotContain(":status-warning", p.Classes);
        Assert.DoesNotContain(":status-error", p.Classes);
    }

    [AvaloniaFact]
    public void Type_Circle_Switches_PseudoClasses()
    {
        var p = new AvProgress();
        Assert.Contains(":type-line", p.Classes);
        Assert.DoesNotContain(":type-circle", p.Classes);

        p.Type = ProgressType.Circle;
        Assert.Contains(":type-circle", p.Classes);
        Assert.DoesNotContain(":type-line", p.Classes);

        p.Type = ProgressType.Line;
        Assert.Contains(":type-line", p.Classes);
        Assert.DoesNotContain(":type-circle", p.Classes);
    }

    [AvaloniaFact]
    public void Size_SM_Updates_PseudoClasses()
    {
        var p = new AvProgress { Size = ProgressSize.SM };
        Assert.Contains(":size-sm", p.Classes);
        Assert.DoesNotContain(":size-md", p.Classes);
    }

    [AvaloniaFact]
    public void Size_LG_Updates_PseudoClasses()
    {
        var p = new AvProgress { Size = ProgressSize.LG };
        Assert.Contains(":size-lg", p.Classes);
        Assert.DoesNotContain(":size-md", p.Classes);
    }

    [AvaloniaFact]
    public void Size_Back_To_MD_From_LG()
    {
        var p = new AvProgress { Size = ProgressSize.LG };
        p.Size = ProgressSize.MD;
        Assert.Contains(":size-md", p.Classes);
        Assert.DoesNotContain(":size-lg", p.Classes);
    }

    [AvaloniaFact]
    public void Status_Success_Updates_PseudoClasses()
    {
        var p = new AvProgress { Status = ProgressStatus.Success };
        Assert.Contains(":status-success", p.Classes);
        Assert.DoesNotContain(":status-active", p.Classes);
    }

    [AvaloniaFact]
    public void Status_Warning_Updates_PseudoClasses()
    {
        var p = new AvProgress { Status = ProgressStatus.Warning };
        Assert.Contains(":status-warning", p.Classes);
        Assert.DoesNotContain(":status-active", p.Classes);
    }

    [AvaloniaFact]
    public void Status_Error_Updates_PseudoClasses()
    {
        var p = new AvProgress { Status = ProgressStatus.Error };
        Assert.Contains(":status-error", p.Classes);
        Assert.DoesNotContain(":status-active", p.Classes);
    }

    [AvaloniaFact]
    public void Value_Change_Does_Not_Affect_PseudoClasses()
    {
        var p = new AvProgress();
        p.Value = 50;
        Assert.Contains(":type-line", p.Classes);
        Assert.Contains(":size-md", p.Classes);
        Assert.Contains(":status-active", p.Classes);
    }
}
