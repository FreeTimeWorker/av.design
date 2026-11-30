using Avalonia;
using Avalonia.Controls;

namespace Av.Select;

/// <summary>
/// Select 让位模式下面板↔外壳的回调注入（G1.2② 落地，§18#1 接口载体之上的宿主引用通道）：
/// 外壳把 DropDownContent 挂入 Popup 时，在内容根控件上设置 Select.Host（指向外壳自身）；
/// 面板（AvSelectTable 等）经 Select.GetHost(this) 取外壳引用，调用外壳公共 API
/// （SelectSingleItem / ToggleItemSelection）上报选中动作，读取 IsMultiSelect/SelectedItem/
/// MaxDropDownHeight 等外壳状态。随内容卸载/切走时自动清除，避免悬空引用。
/// </summary>
public partial class Select
{
    /// <summary>宿主注入附加属性：挂在 DropDownContent 内容控件上，值为持有它的 Select 外壳。</summary>
    public static readonly AttachedProperty<Select?> HostProperty =
        AvaloniaProperty.RegisterAttached<Select, Control, Select?>("Host");

    /// <summary>读取注入在内容控件上的 Select 外壳引用。让位面板（<c>AvSelectTable</c> 等）用它回调外壳的
    /// <see cref="SelectSingleItem"/> / <see cref="ToggleItemSelection"/> 来上报选中动作。</summary>
    public static Select? GetHost(AvaloniaObject element) => element.GetValue(HostProperty);

    /// <summary>由 Select 外壳在把 <c>DropDownContent</c> 挂入 Popup 时调用，注入自身引用；
    /// 内容卸载或切走时应置 <c>null</c>，避免面板持有悬空引用。</summary>
    public static void SetHost(AvaloniaObject element, Select? value) => element.SetValue(HostProperty, value);
}
