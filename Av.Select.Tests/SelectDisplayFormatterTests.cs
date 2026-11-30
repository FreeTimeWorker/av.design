using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Xunit;

namespace Av.Select.Tests;

/// <summary>
/// Select 显示文本 formatter 测试（DisplayFormatter，2026-09-19）：
/// 优先级 = DisplayFormatter → DisplayMember → ToString()；formatter 返回 null/空串视为"未处理"回退。
/// 场景：下拉表格里选中一行，但显示文本不由单个属性决定（如"名称（编码）"、隐藏列参与拼接）。
/// </summary>
[Collection("Avalonia")]
public class SelectDisplayFormatterTests
{
    private sealed class Item
    {
        public string Name { get; set; } = "";
        public string Code { get; set; } = "";
        public override string ToString() => "ToString文本";
    }

    [AvaloniaFact]
    public void Defaults_To_Null_And_DisplayMember_Takes_Effect()
    {
        var select = new Select();
        Assert.Null(select.DisplayFormatter);

        var item = new Item { Name = "尿素", Code = "M-001" };
        Assert.Equal("ToString文本", select.GetItemDisplayText(item));

        select.DisplayMember = "Name";
        Assert.Equal("尿素", select.GetItemDisplayText(item));
    }

    [AvaloniaFact]
    public void Formatter_Wins_Over_DisplayMember()
    {
        var select = new Select
        {
            DisplayMember = "Name",
            DisplayFormatter = item => item is Item i ? $"{i.Name}（{i.Code}）" : null,
        };

        Assert.Equal("尿素（M-001）", select.GetItemDisplayText(new Item { Name = "尿素", Code = "M-001" }));
    }

    [AvaloniaFact]
    public void Formatter_Returning_Null_Or_Empty_Falls_Back_To_DisplayMember()
    {
        var select = new Select { DisplayMember = "Name", DisplayFormatter = _ => null };
        Assert.Equal("尿素", select.GetItemDisplayText(new Item { Name = "尿素" }));

        select.DisplayFormatter = _ => "";
        Assert.Equal("尿素", select.GetItemDisplayText(new Item { Name = "尿素" }));
    }

    [AvaloniaFact]
    public void Formatter_Exception_Does_Not_Break_Display()
    {
        var select = new Select
        {
            DisplayMember = "Name",
            DisplayFormatter = _ => throw new InvalidOperationException("boom"),
        };

        Assert.Equal("尿素", select.GetItemDisplayText(new Item { Name = "尿素" }));
    }

    [AvaloniaFact]
    public void Null_Item_Returns_Empty_Text()
    {
        var select = new Select { DisplayFormatter = _ => "x" };
        Assert.Equal("", select.GetItemDisplayText(null));
    }

    /// <summary>模板里的下拉项文本转换器同样认 formatter（values[2]），保证回显与列表项口径一致。</summary>
    [AvaloniaFact]
    public void Converter_Honors_Formatter_As_Third_Value()
    {
        var item = new Item { Name = "尿素", Code = "M-001" };
        var converter = SelectDisplayTextConverter.Instance;

        Assert.Equal("尿素（M-001）", converter.Convert(
            new object?[] { item, "Name", new System.Func<object?, string?>(o => $"{((Item)o!).Name}（{((Item)o!).Code}）") },
            typeof(string), null, System.Globalization.CultureInfo.InvariantCulture));

        // 未传 formatter（旧的双值绑定）仍按 DisplayMember 工作
        Assert.Equal("尿素", converter.Convert(
            new object?[] { item, "Name" },
            typeof(string), null, System.Globalization.CultureInfo.InvariantCulture));
    }
}
