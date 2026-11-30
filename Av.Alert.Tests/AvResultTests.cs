using System.Linq;
using Avalonia.Controls.Shapes;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Av.Alert.Controls;
using Av.Alert.Enums;
using Xunit;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Alert.Tests;

/// <summary>
/// AvResult 属性默认值契约测试。
/// <para>规格：Av.Alert.md §2.2 —— Status=Success / Title=null / Description=null / Icon=null / Extra=null。</para>
/// </summary>
[Collection("Avalonia")]
public class AvResultPropertyDefaultsTests
{
    [AvaloniaFact]
    public void Status_Defaults_To_Success()
    {
        var result = new AvResult();
        Assert.Equal(ResultStatus.Success, result.Status);
    }

    [AvaloniaFact]
    public void Title_Defaults_To_Null()
    {
        var result = new AvResult();
        Assert.Null(result.Title);
    }

    [AvaloniaFact]
    public void Description_Defaults_To_Null()
    {
        var result = new AvResult();
        Assert.Null(result.Description);
    }

    [AvaloniaFact]
    public void Icon_Defaults_To_Null()
    {
        var result = new AvResult();
        Assert.Null(result.Icon);
    }

    [AvaloniaFact]
    public void Extra_Defaults_To_Null()
    {
        var result = new AvResult();
        Assert.Null(result.Extra);
    }
}

/// <summary>
/// AvResult.EffectiveIcon 派生属性测试（§2.2 / §6.3）：
/// EffectiveIcon = Icon ?? StatusDefaultGeometry(Status)，前 4 套与 AvAlertIcons 复用同一实例。
/// </summary>
[Collection("Avalonia")]
public class AvResultEffectiveIconTests
{
    [AvaloniaFact]
    public void EffectiveIcon_Default_Status_Success_Returns_Success_Geometry()
    {
        var result = new AvResult();
        Assert.Same(AvResultIcons.Success, result.EffectiveIcon);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Follows_Each_Status()
    {
        Assert.Same(AvResultIcons.Info, new AvResult { Status = ResultStatus.Info }.EffectiveIcon);
        Assert.Same(AvResultIcons.Warning, new AvResult { Status = ResultStatus.Warning }.EffectiveIcon);
        Assert.Same(AvResultIcons.Error, new AvResult { Status = ResultStatus.Error }.EffectiveIcon);
        Assert.Same(AvResultIcons.NotFound404, new AvResult { Status = ResultStatus.NotFound404 }.EffectiveIcon);
        Assert.Same(AvResultIcons.ServerError500, new AvResult { Status = ResultStatus.ServerError500 }.EffectiveIcon);
    }

    [AvaloniaFact]
    public void ResultIcons_Reuse_AlertIcons_Instances_For_First_Four()
    {
        // §6.3：前 4 套复用 AvAlertIcons（同一实例，保证引用相等可断言）
        Assert.Same(AvAlertIcons.Success, AvResultIcons.Success);
        Assert.Same(AvAlertIcons.Info, AvResultIcons.Info);
        Assert.Same(AvAlertIcons.Warning, AvResultIcons.Warning);
        Assert.Same(AvAlertIcons.Error, AvResultIcons.Error);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Uses_Custom_Icon_When_Set()
    {
        var custom = StreamGeometry.Parse("M0,0 L10,10");
        var result = new AvResult { Icon = custom };

        Assert.Same(custom, result.EffectiveIcon);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Restores_Default_When_Icon_Cleared()
    {
        var custom = StreamGeometry.Parse("M0,0 L10,10");
        var result = new AvResult { Status = ResultStatus.Error, Icon = custom };

        result.Icon = null;

        Assert.Same(AvResultIcons.Error, result.EffectiveIcon);
    }

    [AvaloniaFact]
    public void EffectiveIcon_Follows_Status_Even_When_Custom_Icon_Unchanged()
    {
        // 自定义 Icon 时颜色仍跟随 Status，几何不受 Status 影响
        var custom = StreamGeometry.Parse("M0,0 L10,10");
        var result = new AvResult { Icon = custom };

        result.Status = ResultStatus.NotFound404;

        Assert.Same(custom, result.EffectiveIcon);
    }
}

/// <summary>
/// AvResult 伪类测试（§7.2，10 个；状态伪类互斥）。
/// </summary>
[Collection("Avalonia")]
public class AvResultPseudoClassTests
{
    [AvaloniaFact]
    public void Default_Status_Success_Sets_Only_StatusSuccess()
    {
        var result = new AvResult();
        Assert.Contains(":status-success", result.Classes);
        Assert.DoesNotContain(":status-info", result.Classes);
        Assert.DoesNotContain(":status-500", result.Classes);
    }

    [AvaloniaFact]
    public void Status_Changes_Are_MutuallyExclusive()
    {
        var result = new AvResult();

        result.Status = ResultStatus.Warning;
        Assert.Contains(":status-warning", result.Classes);
        Assert.DoesNotContain(":status-success", result.Classes);

        result.Status = ResultStatus.NotFound404;
        Assert.Contains(":status-404", result.Classes);
        Assert.DoesNotContain(":status-warning", result.Classes);

        result.Status = ResultStatus.ServerError500;
        Assert.Contains(":status-500", result.Classes);
        Assert.DoesNotContain(":status-404", result.Classes);
    }

    [AvaloniaFact]
    public void Icon_Sets_HasCustomIcon_PseudoClass()
    {
        var result = new AvResult();
        Assert.DoesNotContain(":has-custom-icon", result.Classes);

        result.Icon = StreamGeometry.Parse("M0,0 L10,10");
        Assert.Contains(":has-custom-icon", result.Classes);

        result.Icon = null;
        Assert.DoesNotContain(":has-custom-icon", result.Classes);
    }

    [AvaloniaFact]
    public void Title_Description_Extra_Update_Has_PseudoClasses()
    {
        var result = new AvResult();

        result.Title = "支付成功";
        Assert.Contains(":has-title", result.Classes);

        result.Description = "订单已确认";
        Assert.Contains(":has-description", result.Classes);

        result.Extra = "返回首页";
        Assert.Contains(":has-extra", result.Classes);

        result.Title = null;
        result.Description = null;
        result.Extra = null;
        Assert.DoesNotContain(":has-title", result.Classes);
        Assert.DoesNotContain(":has-description", result.Classes);
        Assert.DoesNotContain(":has-extra", result.Classes);
    }
}

/// <summary>
/// AvResult 模板装配测试：PART_Icon.Data == EffectiveIcon，随 Status / Icon 变化（§6.2 / §6.4）。
/// </summary>
[Collection("Avalonia")]
public class AvResultTemplateTests
{
    [AvaloniaFact]
    public void PartIcon_Data_Equals_EffectiveIcon()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var result = new AvResult();

        AlertTestHelper.Mount(result);
        var icon = AlertTestHelper.Descendants<Path>(result).First(p => p.Name == ResultParts.Icon);

        Assert.Same(AvResultIcons.Success, icon.Data);

        result.Status = ResultStatus.NotFound404;
        Assert.Same(AvResultIcons.NotFound404, icon.Data);

        var custom = StreamGeometry.Parse("M0,0 L10,10");
        result.Icon = custom;
        Assert.Same(custom, icon.Data);
    }

    [AvaloniaFact]
    public void Empty_Result_Renders_Without_Exception()
    {
        AlertTestHelper.EnsureThemeLoaded();
        var result = new AvResult(); // 全部属性为默认值

        AlertTestHelper.Mount(result);

        Assert.NotNull(result.Template);
        Assert.Equal(ResultStatus.Success, result.Status);
    }
}
