using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace Av.DatePicker.Controls;

/// <summary>
/// 时间项按钮控件：用于 AvTimePanel 内部的时/分/秒/AM-PM 列表项。
/// <para>提供 IsSelected 属性和对应的伪类支持，以及禁用状态。</para>
/// </summary>
public class TimeItemButton : TemplatedControl
{
    #region AvaloniaProperty

    /// <summary>是否被选中。</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<TimeItemButton, bool>(nameof(IsSelected), defaultValue: false);

    /// <summary>是否禁用。</summary>
    public static readonly StyledProperty<bool> IsItemDisabledProperty =
        AvaloniaProperty.Register<TimeItemButton, bool>(nameof(IsItemDisabled), defaultValue: false);

    /// <summary>显示文本。</summary>
    public static readonly StyledProperty<string> DisplayTextProperty =
        AvaloniaProperty.Register<TimeItemButton, string>(nameof(DisplayText), defaultValue: string.Empty);

    /// <summary>项值（小时/分钟/秒）。</summary>
    public static readonly StyledProperty<int> ItemValueProperty =
        AvaloniaProperty.Register<TimeItemButton, int>(nameof(ItemValue), defaultValue: 0);

    /// <summary>项类型。</summary>
    public static readonly StyledProperty<TimeItemKind> ItemKindProperty =
        AvaloniaProperty.Register<TimeItemButton, TimeItemKind>(nameof(ItemKind), defaultValue: TimeItemKind.Hour);

    #endregion

    #region Properties

    /// <summary>是否被选中。</summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>是否禁用。</summary>
    public bool IsItemDisabled
    {
        get => GetValue(IsItemDisabledProperty);
        set => SetValue(IsItemDisabledProperty, value);
    }

    /// <summary>显示文本。</summary>
    public string DisplayText
    {
        get => GetValue(DisplayTextProperty);
        set => SetValue(DisplayTextProperty, value);
    }

    /// <summary>项值（小时/分钟/秒）。</summary>
    public int ItemValue
    {
        get => GetValue(ItemValueProperty);
        set => SetValue(ItemValueProperty, value);
    }

    /// <summary>项类型。</summary>
    public TimeItemKind ItemKind
    {
        get => GetValue(ItemKindProperty);
        set => SetValue(ItemKindProperty, value);
    }

    #endregion

    #region Static Ctor

    static TimeItemButton()
    {
        IsSelectedProperty.Changed.AddClassHandler<TimeItemButton>((o, _) => o.UpdatePseudoClasses());
        IsItemDisabledProperty.Changed.AddClassHandler<TimeItemButton>((o, _) => o.UpdatePseudoClasses());
        IsEnabledProperty.Changed.AddClassHandler<TimeItemButton>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Ctor

    /// <summary>创建 TimeItemButton 实例。</summary>
    public TimeItemButton()
    {
        Cursor = new Cursor(StandardCursorType.Hand);
    }

    #endregion

    #region PseudoClasses

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":item-disabled", IsItemDisabled);
    }

    #endregion
}