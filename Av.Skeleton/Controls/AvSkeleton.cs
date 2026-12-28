using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;

namespace Av.Skeleton.Controls;

/// <summary>
/// AvSkeleton：骨架屏控件，在内容加载完成前展示占位图形，减少加载期的布局跳动与空白感。
/// </summary>
/// <example>
/// <code>
/// &lt;!-- 多行文本骨架 --&gt;
/// &lt;av:AvSkeleton Rows="4" /&gt;
/// &lt;!-- 头像位骨架（圆形） --&gt;
/// &lt;av:AvSkeleton IsCircle="True" Width="48" Height="48" /&gt;
/// &lt;!-- 与真实内容互换 --&gt;
/// &lt;av:AvSkeleton IsLoading="{Binding IsBusy}" Rows="3" /&gt;
/// &lt;/av:AvSkeleton&gt;
/// </code>
/// </example>
/// <remarks>供自定义样式使用的伪类：<c>:loading</c>、<c>:circle</c>、<c>:animated</c>。</remarks>
public class AvSkeleton : TemplatedControl
{
    #region Styled Properties

    /// <summary>
    /// 是否处于加载中（骨架可见）的样式属性，默认 <c>true</c>。
    /// </summary>
    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<AvSkeleton, bool>(nameof(IsLoading), true);

    /// <summary>
    /// 是否使用圆形占位的样式属性，默认 <c>false</c>。
    /// </summary>
    public static readonly StyledProperty<bool> IsCircleProperty =
        AvaloniaProperty.Register<AvSkeleton, bool>(nameof(IsCircle));

    /// <summary>
    /// 是否启用流光/闪烁动画的样式属性，默认 <c>true</c>。
    /// </summary>
    public static readonly StyledProperty<bool> IsAnimatedProperty =
        AvaloniaProperty.Register<AvSkeleton, bool>(nameof(IsAnimated), true);

    /// <summary>
    /// 占位行数的样式属性，默认 <c>1</c>。
    /// </summary>
    public static readonly StyledProperty<int> RowsProperty =
        AvaloniaProperty.Register<AvSkeleton, int>(nameof(Rows), 1);

    #endregion

    static AvSkeleton()
    {
        IsLoadingProperty.Changed.AddClassHandler<AvSkeleton>((o, _) => o.UpdatePseudoClasses());
        IsCircleProperty.Changed.AddClassHandler<AvSkeleton>((o, _) => o.UpdatePseudoClasses());
        IsAnimatedProperty.Changed.AddClassHandler<AvSkeleton>((o, _) => o.UpdatePseudoClasses());
    }

    /// <summary>
    /// 初始化 <see cref="AvSkeleton"/> 实例并刷新伪类。
    /// </summary>
    public AvSkeleton()
    {
        UpdatePseudoClasses();
    }

    /// <summary>是否处于加载中（骨架可见）。默认 <c>true</c>；绑定业务加载标志即可在数据就绪后自动让位给真实内容。</summary>
    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <summary>是否使用圆形占位（头像、图标位场景）。默认 <c>false</c>（圆角矩形，走文本行外观）。</summary>
    public bool IsCircle
    {
        get => GetValue(IsCircleProperty);
        set => SetValue(IsCircleProperty, value);
    }

    /// <summary>是否启用流光/闪烁动画。默认 <c>true</c>。</summary>
    public bool IsAnimated
    {
        get => GetValue(IsAnimatedProperty);
        set => SetValue(IsAnimatedProperty, value);
    }

    /// <summary>占位行数（模拟多行文本）。默认 1。</summary>
    public int Rows
    {
        get => GetValue(RowsProperty);
        set => SetValue(RowsProperty, value);
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":loading", IsLoading);
        PseudoClasses.Set(":circle", IsCircle);
        PseudoClasses.Set(":animated", IsAnimated);

        if (AutomationProperties.GetControlTypeOverride(this) is null)
        {
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Pane);
        }
        var currentName = AutomationProperties.GetName(this);
        var nextName = !string.IsNullOrWhiteSpace(Name)
            ? Name!.Trim()
            : (IsLoading ? "内容加载中" : "内容加载完成");
        if (string.IsNullOrEmpty(currentName) || currentName == _autoAutomationName)
        {
            _autoAutomationName = nextName;
            if (currentName != nextName) AutomationProperties.SetName(this, nextName);
        }

        var nextStatus = IsLoading ? "加载中" : "已加载完成";
        var currentStatus = AutomationProperties.GetItemStatus(this);
        if (string.IsNullOrEmpty(currentStatus) || currentStatus == _autoItemStatus)
        {
            _autoItemStatus = nextStatus;
            if (currentStatus != nextStatus) AutomationProperties.SetItemStatus(this, nextStatus);
        }
    }
}