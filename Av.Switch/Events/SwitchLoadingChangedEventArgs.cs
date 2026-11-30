using Avalonia.Interactivity;
using Av.Switch.Enums;

namespace Av.Switch.Events;

/// <summary>
/// AvSwitch <c>IsLoadingChanged</c> 事件参数：附带 <c>IsLoading</c> 旧/新值与 <c>LoadingState</c> 旧/新值。
/// <para>详见 <c>Av.Switch.md</c> §5 / §14。</para>
/// </summary>
public sealed class SwitchLoadingChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧 <c>IsLoading</c>。</summary>
    public bool OldValue { get; }

    /// <summary>新 <c>IsLoading</c>。</summary>
    public bool NewValue { get; }

    /// <summary>旧 <c>LoadingState</c>。</summary>
    public SwitchLoadingState OldState { get; }

    /// <summary>新 <c>LoadingState</c>。</summary>
    public SwitchLoadingState NewState { get; }

    /// <summary>创建实例。</summary>
    public SwitchLoadingChangedEventArgs(
        RoutedEvent routedEvent,
        object source,
        bool oldValue,
        bool newValue,
        SwitchLoadingState oldState,
        SwitchLoadingState newState)
        : base(routedEvent, source)
    {
        OldValue = oldValue;
        NewValue = newValue;
        OldState = oldState;
        NewState = newState;
    }
}
