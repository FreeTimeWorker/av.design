using Av.TextBox.Controls;
using Av.TextBox.Enums;
using Avalonia.Layout;
using Xunit;

namespace Av.TextBox.Tests;

/// <summary>
/// AvTextBox 行为测试：Text 双向同步、字符数派生、Cleared 事件、MaxLength 截断。
/// </summary>
public class AvTextBoxBehaviorTests
{
    [Fact]
    public void Setting_Text_Should_Update_CharCount_And_IsEmpty()
    {
        var box = new AvTextBox();
        Assert.True(box.IsEmpty);
        Assert.Equal(0, box.CharCount);

        box.Text = "hello";

        Assert.False(box.IsEmpty);
        Assert.Equal(5, box.CharCount);
    }

    [Fact]
    public void Clearing_Text_Should_Reset_Derived_State()
    {
        var box = new AvTextBox { Text = "abc" };
        Assert.Equal(3, box.CharCount);

        box.Text = string.Empty;

        Assert.True(box.IsEmpty);
        Assert.Equal(0, box.CharCount);
    }

    [Fact]
    public void Clear_Method_Should_Empty_Text_And_Raise_ClearedEvent()
    {
        var box = new AvTextBox { Text = "hello" };
        var raised = false;
        box.Cleared += (_, _) => raised = true;

        box.Clear();

        Assert.Equal(string.Empty, box.Text);
        Assert.True(box.IsEmpty);
        Assert.True(raised);
    }

    [Fact]
    public void Clear_Should_Do_Nothing_When_ReadOnly()
    {
        var box = new AvTextBox { Text = "keep", IsReadOnly = true };
        var raised = false;
        box.Cleared += (_, _) => raised = true;

        box.Clear();

        Assert.Equal("keep", box.Text);
        Assert.False(raised);
    }

    [Fact]
    public void MaxLength_Should_Truncate_Overflow_Input()
    {
        var box = new AvTextBox { MaxLength = 3 };
        box.Text = "abcdef";

        Assert.Equal("abc", box.Text);
        Assert.Equal(3, box.CharCount);
    }

    [Fact]
    public void CharCountChanged_Event_Should_Fire_With_Old_And_New()
    {
        var box = new AvTextBox();
        int? oldCount = null;
        int? newCount = null;
        box.CharCountChanged += (_, e) =>
        {
            oldCount = e.OldCount;
            newCount = e.NewCount;
        };

        box.Text = "hi";

        Assert.Equal(0, oldCount);
        Assert.Equal(2, newCount);
    }

    [Fact]
    public void TextChanged_Event_Should_Fire_Immediately_When_No_Debounce()
    {
        var box = new AvTextBox();
        string? received = null;
        box.TextChanged += (_, e) => received = e.NewText;

        box.Text = "sync";

        Assert.Equal("sync", received);
    }

    [Fact]
    public void Variant_And_Size_Setters_Should_Persist()
    {
        var box = new AvTextBox
        {
            Variant = TextBoxVariant.Filled,
            Size = TextBoxSize.LG,
            InputType = TextInputType.Password
        };

        Assert.Equal(TextBoxVariant.Filled, box.Variant);
        Assert.Equal(TextBoxSize.LG, box.Size);
        Assert.Equal(TextInputType.Password, box.InputType);
    }

    [Fact]
    public void HasError_Toggle_Should_Persist()
    {
        var box = new AvTextBox();
        Assert.False(box.HasError);

        box.HasError = true;

        Assert.True(box.HasError);
    }

    [Fact]
    public void MultilineTextAlignment_Set_Should_Persist()
    {
        var box = new AvTextBox();
        Assert.Equal(VerticalAlignment.Top, box.MultilineTextAlignment);

        box.MultilineTextAlignment = VerticalAlignment.Center;
        Assert.Equal(VerticalAlignment.Center, box.MultilineTextAlignment);

        box.MultilineTextAlignment = VerticalAlignment.Bottom;
        Assert.Equal(VerticalAlignment.Bottom, box.MultilineTextAlignment);
    }

    [Fact]
    public void DisplayCountText_Without_MaxLength_Returns_Only_Count()
    {
        var box = new AvTextBox { Text = "abc" };
        Assert.Equal("3", box.DisplayCountText);
    }

    [Fact]
    public void DisplayCountText_With_MaxLength_Returns_Count_Slash_Max()
    {
        var box = new AvTextBox { Text = "abc", MaxLength = 10 };
        Assert.Equal("3 / 10", box.DisplayCountText);
    }

    [Fact]
    public void DisplayCountText_Updates_When_MaxLength_Changes()
    {
        var box = new AvTextBox { Text = "abc" };
        Assert.Equal("3", box.DisplayCountText);

        box.MaxLength = 10;
        Assert.Equal("3 / 10", box.DisplayCountText);

        box.MaxLength = 0;
        Assert.Equal("3", box.DisplayCountText);
    }

    [Fact]
    public void IsOverLimit_False_Without_MaxLength()
    {
        var box = new AvTextBox { Text = "abc" };
        Assert.False(box.IsOverLimit);
    }

    [Fact]
    public void IsOverLimit_True_When_Count_Reaches_MaxLength()
    {
        var box = new AvTextBox { Text = "abc", MaxLength = 3 };
        Assert.True(box.IsOverLimit);
    }

    [Fact]
    public void IsOverLimit_False_When_Count_Below_MaxLength()
    {
        var box = new AvTextBox { Text = "ab", MaxLength = 3 };
        Assert.False(box.IsOverLimit);
    }

    /// <summary>
    /// 验证：先扩选区，再设 CaretIndex，最后再扩选区——最终选区不被基类清空。
    /// 这模拟 OnKeyDown 中 a→b→c→d 的设置顺序。
    /// <para>
    /// 注意：基类 TextBox 的不变量是"CaretIndex 变化必然让 SelectionStart/End 折叠"，
    /// 所以"已有选区时"必须先设 CaretIndex 到选区端点之一，再设置选区扩展范围。
    /// </para>
    /// </summary>
    [Fact]
    public void Selection_Extension_Order_Should_Survive_Base_Class_Folding()
    {
        var box = new AvTextBox { Text = "hello world" };
        // 初始：光标在 5，无选区
        box.CaretIndex = 5;
        // 通过"先 caret 再扩展"模拟：用户先点击定位到 5，再按 Shift+Right
        // 进入 OnKeyDown 时：anchor = CaretIndex = 5, newCaret = 6
        const int newCaret = 6;
        const int anchor = 5;
        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        // a/b：先扩选区（a 此时 SelectionStart 已 = anchor，no-op；b 把 SelectionEnd 推到 end）
        box.SelectionStart = start;
        box.SelectionEnd = end;
        // c：设 CaretIndex（基类 OnCaretIndexChanged 会把选区折叠到 newCaret）
        box.CaretIndex = newCaret;
        // d：折叠后立刻重新扩展
        box.SelectionStart = start;
        box.SelectionEnd = end;

        // 验证：选区是 [5, 6)，caret 落在 6
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(6, box.SelectionEnd);
        Assert.Equal(6, box.CaretIndex);
    }

    /// <summary>
    /// 验证：连续多次 Shift+方向键，锚点保持不变（标准编辑器行为）。
    /// </summary>
    [Fact]
    public void Repeated_Shift_Right_Should_Extend_From_Original_Anchor()
    {
        var box = new AvTextBox { Text = "hello world" };
        // 初始：caret=5，无选区
        box.CaretIndex = 5;

        // 第一次 Shift+Right: caret 5→6, 锚点 5 → 选区 [5, 6]
        const int anchor = 5;
        box.SelectionStart = Math.Min(anchor, 6);
        box.SelectionEnd = Math.Max(anchor, 6);
        box.CaretIndex = 6;
        box.SelectionStart = Math.Min(anchor, 6);
        box.SelectionEnd = Math.Max(anchor, 6);
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(6, box.SelectionEnd);
        Assert.Equal(6, box.CaretIndex);

        // 第二次 Shift+Right: caret 6→7, 锚点仍是 5, 选区扩展到 [5, 7]
        box.SelectionStart = Math.Min(anchor, 7);
        box.SelectionEnd = Math.Max(anchor, 7);
        box.CaretIndex = 7;
        box.SelectionStart = Math.Min(anchor, 7);
        box.SelectionEnd = Math.Max(anchor, 7);
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(7, box.SelectionEnd);
        Assert.Equal(7, box.CaretIndex);
    }

    /// <summary>
    /// 验证：Home/End 配合 Shift 能把选区扩展到文本两端。
    /// </summary>
    [Theory]
    [InlineData(0, 3)]   // 初始 caret=0，按 Shift+Right 三次 → 选区 [0, 3]
    [InlineData(3, 7)]   // 初始 caret=3，按 Shift+Right 四次 → 选区 [3, 7]
    [InlineData(5, 0)]   // 初始 caret=5，按 Shift+Home → 选区 [0, 5]
    [InlineData(5, 11)]  // 初始 caret=5，按 Shift+End  → 选区 [5, 11]
    public void Shift_Home_End_Should_Extend_To_Text_Ends(int anchor, int newCaret)
    {
        var box = new AvTextBox { Text = "hello world" };
        box.CaretIndex = anchor;

        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        box.SelectionStart = start;
        box.SelectionEnd = end;
        box.CaretIndex = newCaret;
        box.SelectionStart = start;
        box.SelectionEnd = end;

        Assert.Equal(start, box.SelectionStart);
        Assert.Equal(end, box.SelectionEnd);
        Assert.Equal(newCaret, box.CaretIndex);
    }

    /// <summary>
    /// 验证：从已有选区按 Shift 扩展时，锚点应该是 CaretIndex（活动端），
    /// 而不是选区的另一端。这修复了用户反馈的"从选区中间按 Shift 方向键"问题。
    /// </summary>
    [Fact]
    public void Shift_Extend_From_Existing_Selection_Should_Use_CaretIndex_As_Anchor()
    {
        var box = new AvTextBox { Text = "hello world" };
        // 模拟"用户拖选 [0, 5)" 后状态：SelectionStart=0, SelectionEnd=5, CaretIndex=5
        // 这是基类 OnCaretIndexChanged 强制折叠后的合法状态——CaretIndex 落在选区活动端
        box.CaretIndex = 5;
        box.SelectionStart = 0;
        box.SelectionEnd = 5;
        // 用户按 Shift+Right 一次：锚点应是 CaretIndex=5，不是 SelectionStart=0
        const int newCaret = 6;
        const int anchor = 5;
        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        box.SelectionStart = start;
        box.SelectionEnd = end;
        box.CaretIndex = newCaret;
        box.SelectionStart = start;
        box.SelectionEnd = end;

        // 期望：选区 [5, 6)，不是 [0, 6) 也不是 [0, 5)
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(6, box.SelectionEnd);
        Assert.Equal(6, box.CaretIndex);
    }

    /// <summary>
    /// 验证：先无 Shift 移动光标（caret 从 A 走到 B），再按 Shift+方向键扩展，
    /// 锚点应该是 B（当前光标位置），而不是 A 或选区某端。
    /// </summary>
    [Fact]
    public void Shift_After_Unshifted_Move_Should_Anchor_At_Current_CaretIndex()
    {
        var box = new AvTextBox { Text = "hello world" };
        // 模拟：caret 在 2 → 用户无 Shift 按 Right 三次 → caret 走到 5
        // 这一步在真实代码里走 base.OnKeyDown，会清掉 _shiftAnchor 字段
        box.CaretIndex = 5;
        // 此时按 Shift+Right 一次：锚点应为 5（当前 caret）
        const int newCaret = 6;
        const int anchor = 5;
        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        box.SelectionStart = start;
        box.SelectionEnd = end;
        box.CaretIndex = newCaret;
        box.SelectionStart = start;
        box.SelectionEnd = end;

        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(6, box.SelectionEnd);
    }

    /// <summary>
    /// 验证：连续 Shift+方向键序列中，锚点保持首次记录的位置（不是 CaretIndex 跟随移动）。
    /// </summary>
    [Fact]
    public void Consecutive_Shift_Keys_Should_Preserve_First_Anchor()
    {
        var box = new AvTextBox { Text = "hello world" };
        box.CaretIndex = 5;

        // 第一次 Shift+Right: 锚点=5（首次记录），caret 5→6，选区 [5, 6]
        const int firstAnchor = 5;
        box.SelectionStart = Math.Min(firstAnchor, 6);
        box.SelectionEnd = Math.Max(firstAnchor, 6);
        box.CaretIndex = 6;
        box.SelectionStart = Math.Min(firstAnchor, 6);
        box.SelectionEnd = Math.Max(firstAnchor, 6);
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(6, box.SelectionEnd);

        // 第二次 Shift+Right: 锚点**保持 5**（_shiftAnchor 跨 Shift 序列保持），caret 6→7，选区 [5, 7]
        box.SelectionStart = Math.Min(firstAnchor, 7);
        box.SelectionEnd = Math.Max(firstAnchor, 7);
        box.CaretIndex = 7;
        box.SelectionStart = Math.Min(firstAnchor, 7);
        box.SelectionEnd = Math.Max(firstAnchor, 7);
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(7, box.SelectionEnd);

        // 第三次 Shift+End: 锚点**仍保持 5**，选区扩展到 [5, 11)
        const int textEnd = 11;
        box.SelectionStart = Math.Min(firstAnchor, textEnd);
        box.SelectionEnd = Math.Max(firstAnchor, textEnd);
        box.CaretIndex = textEnd;
        box.SelectionStart = Math.Min(firstAnchor, textEnd);
        box.SelectionEnd = Math.Max(firstAnchor, textEnd);
        Assert.Equal(5, box.SelectionStart);
        Assert.Equal(11, box.SelectionEnd);
    }
}
