namespace Av.Switch.Enums;

/// <summary>
/// AvSwitch 加载态细分。详细规格参见 <c>Av.Switch.md</c> §7.3 与 §14。
/// </summary>
public enum SwitchLoadingState
{
    /// <summary>非加载态（默认）。</summary>
    None,
    /// <summary>加载中：Spinner 旋转环 + Thumb 透明度 0.5；<c>IsLoading=true</c> 时强制覆盖为此值。</summary>
    Loading,
    /// <summary>加载成功：✓ 图标 + 主色，停留 ~1.2s 后自动恢复 <c>None</c>。</summary>
    Success,
    /// <summary>加载失败：✕ 图标 + 错误色，停留 ~1.2s 后自动恢复 <c>None</c>；可同时设 <c>HasError=true</c>。</summary>
    Error
}
