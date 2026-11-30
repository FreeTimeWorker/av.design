namespace Av.RadioButton.Models;

/// <summary>
/// AvRadioGroup 内置数据模型。
/// <para>用户也可用自定义类型 + <c>LabelPath</c>/<c>ValuePath</c>/<c>DisabledPath</c> 替代。</para>
/// </summary>
public sealed class RadioOption
{
    /// <summary>选项值键；匹配 <c>SelectedValue</c>。</summary>
    public object? Value { get; set; }

    /// <summary>选项显示文本。</summary>
    public string? Label { get; set; }

    /// <summary>是否禁用该选项。</summary>
    public bool IsDisabled { get; set; }
}
