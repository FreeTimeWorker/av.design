namespace Av.CheckBox.Enums;

/// <summary>
/// AvCheckBox 三态枚举形式，与 <c>IsChecked</c>（<c>bool?</c>）一一映射。
/// </summary>
public enum CheckState
{
    /// <summary>未选中，等价于 <c>IsChecked=false</c>。</summary>
    Unchecked,
    /// <summary>已选中，等价于 <c>IsChecked=true</c>。</summary>
    Checked,
    /// <summary>半选，等价于 <c>IsChecked=null</c>（仅 <c>IsThreeState=true</c> 有效）。</summary>
    Indeterminate
}
