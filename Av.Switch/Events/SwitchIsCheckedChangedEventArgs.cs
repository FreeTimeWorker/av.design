using Avalonia.Interactivity;

namespace Av.Switch.Events;

/// <summary>
/// AvSwitch <c>IsCheckedChanged</c> 事件参数：附带旧/新三态值、触发源与"是否用户主动"标志。
/// <para>推荐替代基类 <c>ToggleButton.OnChecked</c> / <c>OnUnchecked</c> 虚方法重写 —— 详见 <c>Av.Switch.md</c> §6.3。</para>
/// </summary>
public sealed class SwitchIsCheckedChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧的三态值（<c>false</c> 关 / <c>true</c> 开 / <c>null</c> 半选）。</summary>
    public bool? OldValue { get; }

    /// <summary>新的三态值。</summary>
    public bool? NewValue { get; }

    /// <summary>触发源控件，便于事件转发 / 冒泡场景定位源头。<see cref="RoutedEventArgs.Source"/> 的语义化类型化访问器（可能为 <c>null</c>，例如在路由构造期外主动构造的事件参数）。</summary>
    public new Controls.AvSwitch? Source => base.Source as Controls.AvSwitch;

    /// <summary>是否为用户主动操作（点击 / 键盘）。<c>false</c> 表示数据绑定或代码触发。</summary>
    public bool IsUserInitiated { get; }

    /// <summary>创建实例。</summary>
    public SwitchIsCheckedChangedEventArgs(
        RoutedEvent routedEvent,
        Controls.AvSwitch source,
        bool? oldValue,
        bool? newValue,
        bool isUserInitiated)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
        // base.Source 已由 RoutedEventArgs 构造时设置；Source 属性从 base.Source 取值
        IsUserInitiated = isUserInitiated;
    }
}
