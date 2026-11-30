using Av.Form.Enums;
using Av.Form.Models;
using Av.Form.Services;
using Xunit;

namespace Av.Form.Tests;

/// <summary>
/// ResponsiveConfig 静态解析与断点降级测试（纯逻辑，无需 Avalonia 环境）。
/// <para>规格：<c>Av.Form.md</c> §5；行为细节以 ResponsiveLayoutService.cs / ValidationModels.cs 为准。</para>
/// </summary>
public class ResponsiveConfigTests
{
    [Fact]
    public void Parse_Basic_Config_String()
    {
        var config = ResponsiveConfig.Parse("XS=1,SM=2");

        Assert.Equal(2, config.BreakpointColumns.Count);
        Assert.Equal(1, config.BreakpointColumns["XS"]);
        Assert.Equal(2, config.BreakpointColumns["SM"]);
        Assert.Equal(1, config.DefaultColumns);
    }

    [Fact]
    public void Parse_Trims_And_UpperCases_Keys()
    {
        var config = ResponsiveConfig.Parse(" xs = 3 , sm=4 ");

        Assert.Equal(3, config.BreakpointColumns["XS"]);
        Assert.Equal(4, config.BreakpointColumns["SM"]);
    }

    [Fact]
    public void Parse_Clamps_Columns_To_Minimum_One()
    {
        var config = ResponsiveConfig.Parse("A=0,B=-2");

        Assert.Equal(1, config.BreakpointColumns["A"]);
        Assert.Equal(1, config.BreakpointColumns["B"]);
    }

    [Fact]
    public void Parse_Skips_Invalid_Entries()
    {
        var config = ResponsiveConfig.Parse("A=5,B=abc,C=-2");

        Assert.Equal(2, config.BreakpointColumns.Count);
        Assert.Equal(5, config.BreakpointColumns["A"]);
        Assert.Equal(1, config.BreakpointColumns["C"]);
        Assert.False(config.BreakpointColumns.ContainsKey("B"));
    }

    [Fact]
    public void Parse_Skips_Entries_Without_Equals()
    {
        var config = ResponsiveConfig.Parse("JustAKey");

        Assert.Empty(config.BreakpointColumns);
    }

    [Fact]
    public void Parse_Skips_Entries_With_Empty_Key()
    {
        var config = ResponsiveConfig.Parse("=5");

        Assert.Empty(config.BreakpointColumns);
    }

    [Fact]
    public void Parse_Skips_Entries_With_Multiple_Equals()
    {
        var config = ResponsiveConfig.Parse("A=5=6");

        Assert.Empty(config.BreakpointColumns);
    }

    [Fact]
    public void Parse_Empty_And_Whitespace_Returns_Empty_Config()
    {
        Assert.Empty(ResponsiveConfig.Parse("").BreakpointColumns);
        Assert.Empty(ResponsiveConfig.Parse("   ").BreakpointColumns);
        Assert.Empty(ResponsiveConfig.Parse(" , , ").BreakpointColumns);
    }

    [Fact]
    public void Parse_Null_Returns_Empty_Config()
    {
        var config = ResponsiveConfig.Parse(null!);
        Assert.Empty(config.BreakpointColumns);
        Assert.Equal(1, config.DefaultColumns);
    }

    [Fact]
    public void GetColumnsForBreakpoint_Direct_Match_Wins()
    {
        var config = ResponsiveConfig.Parse("XS=1,SM=2,MD=3,LG=4");

        Assert.Equal(1, config.GetColumnsForBreakpoint("XS"));
        Assert.Equal(2, config.GetColumnsForBreakpoint("SM"));
        Assert.Equal(3, config.GetColumnsForBreakpoint("MD"));
        Assert.Equal(4, config.GetColumnsForBreakpoint("LG"));
    }

    [Fact]
    public void GetColumnsForBreakpoint_Falls_Back_To_Closest_Lower_Breakpoint()
    {
        var config = ResponsiveConfig.Parse("XS=1,SM=2");

        Assert.Equal(2, config.GetColumnsForBreakpoint("MD")); // MD 未配置 → 回落 SM
        Assert.Equal(2, config.GetColumnsForBreakpoint("LG"));
        Assert.Equal(2, config.GetColumnsForBreakpoint("XL"));
        Assert.Equal(1, config.GetColumnsForBreakpoint("XS"));
    }

    [Fact]
    public void GetColumnsForBreakpoint_Returns_Default_When_Nothing_Matches()
    {
        var config = new ResponsiveConfig { DefaultColumns = 3 };

        Assert.Equal(3, config.GetColumnsForBreakpoint("MD"));
        Assert.Equal(3, config.GetColumnsForBreakpoint("Unknown"));
    }

    [Fact]
    public void GetColumnsForBreakpoint_Is_Case_Sensitive()
    {
        // 代码细节：直接 TryGetValue 大小写敏感；小写查询落空后也无降级匹配（Array.IndexOf 区分大小写）。
        var config = ResponsiveConfig.Parse("MD=3");
        Assert.Equal(1, config.GetColumnsForBreakpoint("md"));
    }
}

/// <summary>
/// ResponsiveLayoutService 断点判定 / 列数计算测试（纯逻辑）。
/// <para>断点阈值：XS=0, SM=576, MD=768, LG=992, XL=1200（ResponsiveLayoutService.DefaultBreakpoints）。</para>
/// </summary>
public class ResponsiveLayoutServiceTests
{
    [Theory]
    [InlineData(0, ResponsiveBreakpoint.XS)]
    [InlineData(100, ResponsiveBreakpoint.XS)]
    [InlineData(575, ResponsiveBreakpoint.XS)]
    [InlineData(576, ResponsiveBreakpoint.SM)]
    [InlineData(767, ResponsiveBreakpoint.SM)]
    [InlineData(768, ResponsiveBreakpoint.MD)]
    [InlineData(991, ResponsiveBreakpoint.MD)]
    [InlineData(992, ResponsiveBreakpoint.LG)]
    [InlineData(1199, ResponsiveBreakpoint.LG)]
    [InlineData(1200, ResponsiveBreakpoint.XL)]
    [InlineData(5000, ResponsiveBreakpoint.XL)]
    [InlineData(-1, ResponsiveBreakpoint.XS)]
    public void DetermineBreakpoint_By_Width(double width, ResponsiveBreakpoint expected)
    {
        var service = new ResponsiveLayoutService();
        Assert.Equal(expected, service.DetermineBreakpoint(width));
    }

    [Fact]
    public void DetermineBreakpoint_Updates_CurrentBreakpoint_And_LastWidth()
    {
        var service = new ResponsiveLayoutService();
        Assert.Equal(ResponsiveBreakpoint.MD, service.CurrentBreakpoint); // 默认

        service.DetermineBreakpoint(1200);

        Assert.Equal(ResponsiveBreakpoint.XL, service.CurrentBreakpoint);
        Assert.Equal(1200, service.LastWidth);
    }

    [Fact]
    public void CalculateColumns_By_Breakpoint()
    {
        var service = new ResponsiveLayoutService();
        var config = ResponsiveConfig.Parse("XS=1,SM=2,MD=3,LG=4");

        Assert.Equal(1, service.CalculateColumns(ResponsiveBreakpoint.XS, config));
        Assert.Equal(3, service.CalculateColumns(ResponsiveBreakpoint.MD, config));
    }

    [Fact]
    public void CalculateColumns_By_Width()
    {
        var service = new ResponsiveLayoutService();
        var config = ResponsiveConfig.Parse("XS=1,SM=2,MD=3,LG=4");

        Assert.Equal(2, service.CalculateColumns(700, config));   // SM
        Assert.Equal(3, service.CalculateColumns(900, config));   // MD
        Assert.Equal(4, service.CalculateColumns(1200, config));  // XL → 回落 LG
    }

    [Fact]
    public void ParseResponsiveColumns_Null_Returns_Empty_Config()
    {
        var service = new ResponsiveLayoutService();
        var config = service.ParseResponsiveColumns(null);

        Assert.Empty(config.BreakpointColumns);
        Assert.Equal(1, config.GetColumnsForBreakpoint("MD"));
    }

    [Fact]
    public void GetBreakpointDisplayName_Returns_Chinese_Names()
    {
        var service = new ResponsiveLayoutService();
        Assert.Equal("超小屏", service.GetBreakpointDisplayName(ResponsiveBreakpoint.XS));
        Assert.Equal("小屏", service.GetBreakpointDisplayName(ResponsiveBreakpoint.SM));
        Assert.Equal("中屏", service.GetBreakpointDisplayName(ResponsiveBreakpoint.MD));
        Assert.Equal("大屏", service.GetBreakpointDisplayName(ResponsiveBreakpoint.LG));
        Assert.Equal("超大屏", service.GetBreakpointDisplayName(ResponsiveBreakpoint.XL));
    }

    [Fact]
    public void GetBreakpointRange_Returns_Width_Ranges()
    {
        var service = new ResponsiveLayoutService();
        Assert.Equal("0px - 575px", service.GetBreakpointRange(ResponsiveBreakpoint.XS));
        Assert.Equal("576px - 767px", service.GetBreakpointRange(ResponsiveBreakpoint.SM));
        Assert.Equal("768px - 991px", service.GetBreakpointRange(ResponsiveBreakpoint.MD));
        Assert.Equal("992px - 1199px", service.GetBreakpointRange(ResponsiveBreakpoint.LG));
        Assert.Equal("1200px+", service.GetBreakpointRange(ResponsiveBreakpoint.XL));
    }

    [Fact]
    public void CreateDefaultResponsiveConfig_Has_All_Five_Breakpoints()
    {
        var config = ResponsiveLayoutService.CreateDefaultResponsiveConfig();

        Assert.Equal(1, config.GetColumnsForBreakpoint("XS"));
        Assert.Equal(2, config.GetColumnsForBreakpoint("SM"));
        Assert.Equal(3, config.GetColumnsForBreakpoint("MD"));
        Assert.Equal(4, config.GetColumnsForBreakpoint("LG"));
        Assert.Equal(6, config.GetColumnsForBreakpoint("XL"));
    }

    [Theory]
    [InlineData("sm", ResponsiveBreakpoint.SM)]
    [InlineData("MD", ResponsiveBreakpoint.MD)]
    [InlineData("xl", ResponsiveBreakpoint.XL)]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("XX", null)]
    public void ParseBreakpointName_Resolves_Names_Case_Insensitive(string? name, ResponsiveBreakpoint? expected)
    {
        Assert.Equal(expected, ResponsiveLayoutService.ParseBreakpointName(name));
    }

    [Fact]
    public void ParseBreakpointName_Null_Returns_Null()
    {
        Assert.Null(ResponsiveLayoutService.ParseBreakpointName(null));
    }

    [Fact]
    public void IsMobileBreakpoint_Only_For_XS_And_SM()
    {
        Assert.True(ResponsiveLayoutService.IsMobileBreakpoint(ResponsiveBreakpoint.XS));
        Assert.True(ResponsiveLayoutService.IsMobileBreakpoint(ResponsiveBreakpoint.SM));
        Assert.False(ResponsiveLayoutService.IsMobileBreakpoint(ResponsiveBreakpoint.MD));
        Assert.False(ResponsiveLayoutService.IsMobileBreakpoint(ResponsiveBreakpoint.LG));
    }

    [Fact]
    public void IsDesktopBreakpoint_Only_For_LG_And_XL()
    {
        Assert.True(ResponsiveLayoutService.IsDesktopBreakpoint(ResponsiveBreakpoint.LG));
        Assert.True(ResponsiveLayoutService.IsDesktopBreakpoint(ResponsiveBreakpoint.XL));
        Assert.False(ResponsiveLayoutService.IsDesktopBreakpoint(ResponsiveBreakpoint.MD));
        Assert.False(ResponsiveLayoutService.IsDesktopBreakpoint(ResponsiveBreakpoint.SM));
    }

    [Fact]
    public void HasBreakpointChanged_Compares_With_CurrentBreakpoint()
    {
        var service = new ResponsiveLayoutService(); // 默认 CurrentBreakpoint = MD

        Assert.False(service.HasBreakpointChanged(768));  // 同断点
        Assert.True(service.HasBreakpointChanged(992));   // 断点变化
        Assert.False(service.HasBreakpointChanged(992));  // 再次同断点
    }

    [Fact]
    public void Custom_Breakpoints_Are_Supported_Through_Constructor()
    {
        var custom = new Dictionary<ResponsiveBreakpoint, double>
        {
            { ResponsiveBreakpoint.XS, 0 },
            { ResponsiveBreakpoint.MD, 500 }
        };
        var service = new ResponsiveLayoutService(custom);

        Assert.Equal(ResponsiveBreakpoint.XS, service.DetermineBreakpoint(499));
        Assert.Equal(ResponsiveBreakpoint.MD, service.DetermineBreakpoint(500));
        Assert.Equal("500px+", service.GetBreakpointRange(ResponsiveBreakpoint.MD));
    }
}

/// <summary>
/// Form 模型类测试：BreakpointConfig / FormItemPosition / LayoutChangedEventArgs / ValidationCompletedEventArgs / ValidationResult / ValidationError。
/// </summary>
public class FormModelTests
{
    [Fact]
    public void BreakpointConfig_Matches_Uses_Half_Open_Interval()
    {
        var config = new BreakpointConfig { Name = "SM", MinWidth = 576, MaxWidth = 768, DefaultColumns = 2 };

        Assert.True(config.Matches(576));
        Assert.True(config.Matches(767));
        Assert.False(config.Matches(768));
        Assert.False(config.Matches(575));
    }

    [Fact]
    public void BreakpointConfig_Without_MaxWidth_Is_Open_Ended()
    {
        var config = new BreakpointConfig { Name = "XL", MinWidth = 1200 };

        Assert.True(config.Matches(1200));
        Assert.True(config.Matches(99999));
        Assert.False(config.Matches(1199));
    }

    [Fact]
    public void FormItemPosition_Defaults_And_ToString()
    {
        var position = new FormItemPosition();

        Assert.Equal(0, position.Row);
        Assert.Equal(0, position.Column);
        Assert.Equal(1, position.ColumnSpan);
        Assert.Equal(1, position.RowSpan);
        Assert.Null(position.FormItemRef);

        position.Row = 2;
        position.Column = 3;
        position.ColumnSpan = 4;
        position.RowSpan = 5;

        Assert.Equal("Row:2, Col:3, ColSpan:4, RowSpan:5", position.ToString());
    }

    [Fact]
    public void LayoutChangedEventArgs_Full_Constructor_Values()
    {
        var args = new LayoutChangedEventArgs(2, 4, ResponsiveBreakpoint.SM, ResponsiveBreakpoint.LG, 900);

        Assert.Equal(2, args.OldColumns);
        Assert.Equal(4, args.NewColumns);
        Assert.Equal(ResponsiveBreakpoint.SM, args.OldBreakpoint);
        Assert.Equal(ResponsiveBreakpoint.LG, args.NewBreakpoint);
        Assert.Equal(900, args.WindowWidth);
        Assert.True(args.ChangeTime <= DateTime.Now);
    }

    [Fact]
    public void LayoutChangedEventArgs_Simplified_Constructor_Uses_MD_And_Zero_Width()
    {
        var args = new LayoutChangedEventArgs(1, 3);

        Assert.Equal(ResponsiveBreakpoint.MD, args.OldBreakpoint);
        Assert.Equal(ResponsiveBreakpoint.MD, args.NewBreakpoint);
        Assert.Equal(0, args.WindowWidth);
    }

    [Fact]
    public void ValidationCompletedEventArgs_Stores_Result_And_Async_Flag()
    {
        var result = new ValidationResult();

        var asyncArgs = new ValidationCompletedEventArgs(result, true);
        Assert.Same(result, asyncArgs.Result);
        Assert.True(asyncArgs.IsAsyncValidation);
        Assert.True(asyncArgs.CompletedTime <= DateTime.Now);

        var syncArgs = new ValidationCompletedEventArgs(result);
        Assert.False(syncArgs.IsAsyncValidation);
    }

    [Fact]
    public void ValidationResult_Defaults_And_Helper_Methods()
    {
        var result = new ValidationResult();

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Null(result.FirstErrorMessage);
        Assert.False(result.HasError("x"));
        Assert.Null(result.GetErrorMessage("x"));

        result.Errors.Add(new ValidationError { FieldName = "a", ErrorMessage = "msgA" });
        result.Errors.Add(new ValidationError { FieldName = "b", ErrorMessage = "msgB" });

        Assert.Equal("msgA", result.FirstErrorMessage);
        Assert.Equal("msgB", result.GetErrorMessage("b"));
        Assert.True(result.HasError("a"));
        Assert.Null(result.GetErrorMessage("c"));
    }

    [Fact]
    public void ValidationError_Defaults_And_ToString()
    {
        var error = new ValidationError { FieldName = "a", ErrorMessage = "msgA" };

        Assert.Null(error.ErrorCode); // 代码未初始化 → null
        Assert.Null(error.FieldValue);
        Assert.Equal("a: msgA", error.ToString());
        Assert.True(error.ErrorTime <= DateTime.Now);
    }
}
