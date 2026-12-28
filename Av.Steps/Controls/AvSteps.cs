using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Av.Steps.Enums;
using Av.Steps.Models;

namespace Av.Steps.Controls;

/// <summary>
/// AvSteps：步骤条主控件，继承自 <see cref="TemplatedControl"/>，命名空间 Av.Steps.Controls。
/// <para>管理 <see cref="Current"/> / <see cref="Status"/> / <see cref="Direction"/> / <see cref="Variant"/> /
/// <see cref="Size"/> / <see cref="LabelPlacement"/>，负责<strong>状态推导</strong>（文档 §6）与步骤条目生成（§8.3）。
/// 参考 Ant Design Steps（默认/Navigation 变体、status 仅作用于当前步）与 Element Plus Steps（Dot 变体、纵向标签）。</para>
/// </summary>
public partial class AvSteps : TemplatedControl
{
    #region Styled Properties（§2.1，12 个）

    /// <summary>
    /// Steps 属性的共享默认值占位。
    /// Avalonia 引用类型默认值在实例间共享；XAML 集合语法会向 getter 返回的列表追加条目，
    /// 若直接共享会导致多个 AvSteps 实例的条目互相串扰，故在实例构造时替换为独立列表（见 Ctor）。
    /// </summary>
    private static readonly IList<StepItem> s_defaultSteps = new List<StepItem>();

    /// <summary>业务对象集合数据源。非空时优先于 <see cref="Steps"/>，配合 <see cref="TitlePath"/> / <see cref="DescriptionPath"/> 映射 Title/Description。</summary>
    public static readonly StyledProperty<IEnumerable<object>?> ItemsSourceProperty =
        AvaloniaProperty.Register<AvSteps, IEnumerable<object>?>(nameof(ItemsSource));

    /// <summary>直接承载 <see cref="StepItem"/> 的集合，支持 XAML 集合语法；赋 null 视为清空。</summary>
    public static readonly StyledProperty<IList<StepItem>?> StepsProperty =
        AvaloniaProperty.Register<AvSteps, IList<StepItem>?>(nameof(Steps), s_defaultSteps);

    /// <summary>当前步索引（0 基）。推导时钳制到 [0, Count-1]；无步骤时为 -1。默认 0。</summary>
    public static readonly StyledProperty<int> CurrentProperty =
        AvaloniaProperty.Register<AvSteps, int>(nameof(Current), 0);

    /// <summary>布局方向：Horizontal / Vertical。默认 <see cref="StepsDirection.Horizontal"/>。</summary>
    public static readonly StyledProperty<StepsDirection> DirectionProperty =
        AvaloniaProperty.Register<AvSteps, StepsDirection>(nameof(Direction), StepsDirection.Horizontal);

    /// <summary>全局状态，只作用于当前步（Ant Design 语义）。默认 <see cref="StepsStatus.Process"/>。</summary>
    public static readonly StyledProperty<StepsStatus> StatusProperty =
        AvaloniaProperty.Register<AvSteps, StepsStatus>(nameof(Status), StepsStatus.Process);

    /// <summary>视觉变体：Default / Navigation / Dot。默认 <see cref="StepsVariant.Default"/>。</summary>
    public static readonly StyledProperty<StepsVariant> VariantProperty =
        AvaloniaProperty.Register<AvSteps, StepsVariant>(nameof(Variant), StepsVariant.Default);

    /// <summary>尺寸档位：SM / MD / LG，联动圈直径与字号。默认 <see cref="StepsSize.MD"/>。</summary>
    public static readonly StyledProperty<StepsSize> SizeProperty =
        AvaloniaProperty.Register<AvSteps, StepsSize>(nameof(Size), StepsSize.MD);

    /// <summary>标签位置：Horizontal（圈右侧）/ Vertical（圈下方）。默认 <see cref="StepsLabelPlacement.Horizontal"/>。</summary>
    public static readonly StyledProperty<StepsLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvSteps, StepsLabelPlacement>(nameof(LabelPlacement), StepsLabelPlacement.Horizontal);

    /// <summary>步骤是否可点击跳转。true 时生成可聚焦条目，点击触发 StepClicked + StepCommand + 更新 Current。默认 false。</summary>
    public static readonly StyledProperty<bool> IsClickableProperty =
        AvaloniaProperty.Register<AvSteps, bool>(nameof(IsClickable), false);

    /// <summary>点击命令，参数为被点击步的 <see cref="StepItem"/>（null 时不调用）。</summary>
    public static readonly StyledProperty<ICommand?> StepCommandProperty =
        AvaloniaProperty.Register<AvSteps, ICommand?>(nameof(StepCommand));

    /// <summary>ItemsSource 模式下取标题的属性名（反射取值，缺属性/取空 → 空字符串，不抛异常）。</summary>
    public static readonly StyledProperty<string?> TitlePathProperty =
        AvaloniaProperty.Register<AvSteps, string?>(nameof(TitlePath));

    /// <summary>ItemsSource 模式下取描述的属性名（同上）。</summary>
    public static readonly StyledProperty<string?> DescriptionPathProperty =
        AvaloniaProperty.Register<AvSteps, string?>(nameof(DescriptionPath));

    #endregion

    #region Static Ctor

    static AvSteps()
    {
        // 结构变化 → 整体重建条目（§6.4）
        ItemsSourceProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnStructuralChanged());
        StepsProperty.Changed.AddClassHandler<AvSteps>((o, _) =>
        {
            // 重新订阅集合变更：属性赋值更换集合时，旧集合订阅需移除（XAML 集合语法/Add 不触发属性赋值）
            o.SubscribeStepsCollection();
            o.OnStructuralChanged();
        });
        TitlePathProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnStructuralChanged());
        DescriptionPathProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnStructuralChanged());

        // 状态变化 → 仅重算状态并刷新既有条目（§6.4）
        CurrentProperty.Changed.AddClassHandler<AvSteps>(OnCurrentChanged);
        StatusProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnStatusChanged());

        // 注入属性变化 → 传播到条目控件 + 自身伪类
        DirectionProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnDirectionChanged());
        VariantProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnInjectedPropertyChanged());
        SizeProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnInjectedPropertyChanged());
        LabelPlacementProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnInjectedPropertyChanged());
        IsClickableProperty.Changed.AddClassHandler<AvSteps>((o, _) => o.OnInjectedPropertyChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvSteps"/> 实例：创建独立的步骤集合、订阅条目点击与集合变更，并完成首次状态推导。
    /// </summary>
    public AvSteps()
    {
        // §12 无障碍：容器语义
        AutomationProperties.SetAutomationId(this, "Steps");
        AutomationProperties.SetName(this, "步骤条");

        // 避免共享默认列表：XAML 集合语法通过 getter 取 Steps 并追加条目，
        // 实例化时若仍指向共享占位则替换为独立列表（§2.1 默认 = 空列表）。
        // 用 ObservableCollection：List<T> 不实现 INotifyCollectionChanged，
        // Steps.Add()/Remove() 时集合变更订阅（SubscribeStepsCollection）无法生效（§6.4 契约）。
        if (ReferenceEquals(GetValue(StepsProperty), s_defaultSteps))
        {
            SetValue(StepsProperty, new ObservableCollection<StepItem>());
        }

        // 监听条目冒泡点击（AvStepItem.ItemClickedEvent）
        AddHandler(AvStepItem.ItemClickedEvent, OnStepItemClicked);

        // 监听 Steps 集合变更（XAML 集合语法 / Add 时不触发 StepsProperty.Changed）
        SubscribeStepsCollection();

        UpdatePseudoClasses();
        RecomputeEffectiveSteps();
    }

    private INotifyCollectionChanged? _stepsCollectionSub;

    private void SubscribeStepsCollection()
    {
        if (_stepsCollectionSub is not null)
        {
            _stepsCollectionSub.CollectionChanged -= OnStepsCollectionChanged;
            _stepsCollectionSub = null;
        }
        if (Steps is INotifyCollectionChanged ncc)
        {
            _stepsCollectionSub = ncc;
            ncc.CollectionChanged += OnStepsCollectionChanged;
        }
    }

    private void OnStepsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RecomputeEffectiveSteps();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 业务对象集合数据源；非空时优先于 <see cref="Steps"/>，配合 <see cref="TitlePath"/> 与
    /// <see cref="DescriptionPath"/> 映射标题和描述。
    /// </summary>
    public IEnumerable<object>? ItemsSource
    {
        get => GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    /// <summary>
    /// 直接承载步骤定义的集合，支持 XAML 集合语法；赋 <c>null</c> 视为清空。
    /// </summary>
    public IList<StepItem>? Steps
    {
        get => GetValue(StepsProperty);
        // 赋 null 视为清空（文档 §2.1），置为空列表避免 getter 返回 null
        set => SetValue(StepsProperty, value ?? new List<StepItem>());
    }

    /// <summary>
    /// 当前步索引（0 基）；推导时钳制到有效范围，无步骤时为 <c>-1</c>。
    /// </summary>
    public int Current
    {
        get => GetValue(CurrentProperty);
        set => SetValue(CurrentProperty, value);
    }

    /// <summary>
    /// 布局方向：水平或垂直。
    /// </summary>
    public StepsDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>
    /// 全局状态，仅作用于当前步。
    /// </summary>
    public StepsStatus Status
    {
        get => GetValue(StatusProperty);
        set => SetValue(StatusProperty, value);
    }

    /// <summary>
    /// 视觉变体：默认、导航或圆点。
    /// </summary>
    public StepsVariant Variant
    {
        get => GetValue(VariantProperty);
        set => SetValue(VariantProperty, value);
    }

    /// <summary>
    /// 尺寸档位，联动圆圈直径与字号。
    /// </summary>
    public StepsSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// 标签位置：水平（圆圈右侧）或垂直（圆圈下方）。
    /// </summary>
    public StepsLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <summary>
    /// 步骤是否可点击跳转；为 <c>true</c> 时条目可聚焦，点击会更新 <see cref="Current"/> 并触发事件与命令。
    /// </summary>
    public bool IsClickable
    {
        get => GetValue(IsClickableProperty);
        set => SetValue(IsClickableProperty, value);
    }

    /// <summary>
    /// 点击命令，参数为被点击步骤的 <see cref="StepItem"/>。
    /// </summary>
    public ICommand? StepCommand
    {
        get => GetValue(StepCommandProperty);
        set => SetValue(StepCommandProperty, value);
    }

    /// <summary>
    /// <see cref="ItemsSource"/> 模式下取标题的属性名；属性缺失或取空时显示空字符串。
    /// </summary>
    public string? TitlePath
    {
        get => GetValue(TitlePathProperty);
        set => SetValue(TitlePathProperty, value);
    }

    /// <summary>
    /// <see cref="ItemsSource"/> 模式下取描述的属性名；属性缺失或取空时显示空字符串。
    /// </summary>
    public string? DescriptionPath
    {
        get => GetValue(DescriptionPathProperty);
        set => SetValue(DescriptionPathProperty, value);
    }

    #endregion

    #region OnApplyTemplate

    private ItemsControl? _partItemsHost;

    /// <summary>
    /// 应用控件模板：定位条目承载部件，同步面板方向并重建步骤条目。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partItemsHost = e.NameScope.Find<ItemsControl>(StepsParts.ItemsHost);

        // §8.1：条目面板方向由代码按 Direction 维护
        UpdateItemsPanel();

        RebuildItems();
    }

    #endregion

    #region 属性联动

    /// <summary>结构变化（Steps / ItemsSource / TitlePath / DescriptionPath）→ 重算 + 整体重建条目。</summary>
    private void OnStructuralChanged()
    {
        RecomputeEffectiveSteps();
        RebuildItems();
    }

    /// <summary>Current 变化 → 重算状态、刷新既有条目、触发 CurrentChanged 事件（§5）。</summary>
    private static void OnCurrentChanged(AvSteps steps, AvaloniaPropertyChangedEventArgs e)
    {
        var oldValue = e.OldValue is int o ? o : 0;

        steps.RecomputeEffectiveSteps();
        steps.RefreshItemControls();

        // CurrentChanged：NewValue 为钳制后的当前索引（§5）
        steps.RaiseEvent(new Events.CurrentChangedEventArgs(
            CurrentChangedEvent, steps, oldValue, steps.EffectiveCurrent));
    }

    /// <summary>Status 变化 → 仅重算状态并刷新条目（全局 Status 只作用于当前步）。</summary>
    private void OnStatusChanged()
    {
        RecomputeEffectiveSteps();
        RefreshItemControls();
    }

    /// <summary>Direction 变化 → 同步条目面板方向（§8.1）+ 传播到条目 + 自身伪类。</summary>
    private void OnDirectionChanged()
    {
        UpdateItemsPanel();
        PropagateToItems();
        UpdatePseudoClasses();
    }

    /// <summary>其余注入属性（Variant / Size / LabelPlacement / IsClickable）变化 → 传播到条目 + 自身伪类。</summary>
    private void OnInjectedPropertyChanged()
    {
        PropagateToItems();
        UpdatePseudoClasses();
    }

    #endregion

    #region Pseudo Classes（§9.1，10 个）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":direction-horizontal", Direction == StepsDirection.Horizontal);
        PseudoClasses.Set(":direction-vertical", Direction == StepsDirection.Vertical);
        PseudoClasses.Set(":variant-default", Variant == StepsVariant.Default);
        PseudoClasses.Set(":variant-navigation", Variant == StepsVariant.Navigation);
        PseudoClasses.Set(":variant-dot", Variant == StepsVariant.Dot);
        PseudoClasses.Set(":size-sm", Size == StepsSize.SM);
        PseudoClasses.Set(":size-md", Size == StepsSize.MD);
        PseudoClasses.Set(":size-lg", Size == StepsSize.LG);
        PseudoClasses.Set(":label-horizontal", LabelPlacement == StepsLabelPlacement.Horizontal);
        PseudoClasses.Set(":label-vertical", LabelPlacement == StepsLabelPlacement.Vertical);
    }

    #endregion
}
