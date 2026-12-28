using System;
using System.Windows.Input;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.Switch.Enums;
using Av.Switch.Events;

namespace Av.Switch.Controls;

/// <summary>
/// AvSwitch：Av UI 设计系统的开关控件。
/// <para>骨架实现（Task B4.2）：继承 <see cref="ToggleButton"/> 复用其 <c>IsChecked</c>（<c>bool?</c> 三态）/
/// <c>Checked</c> / <c>Unchecked</c> / <c>Indeterminate</c> / <c>IsThreeState</c> / <c>Click</c>；
/// 追加 <c>Size</c> / <c>CheckedContent</c> / <c>UncheckedContent</c> / <c>OnLabel</c> / <c>OffLabel</c> /
/// <c>IsLoading</c> / <c>LoadingState</c> / <c>HasError</c> / <c>ErrorMessage</c> / <c>Label</c> /
/// <c>LabelPlacement</c> / <c>LabelSpacing</c> / <c>ToggleCommand</c> / <c>ToggleCommandParameter</c> 等设计系统属性；
/// 提供 <see cref="IsOn"/> / <see cref="HasFocus"/> / <see cref="EffectiveIsEnabled"/> 派生只读属性；
/// 通过伪类 <c>:size-*</c> / <c>:label-*</c> / <c>:error</c> / <c>:state-loading</c> / <c>:state-success</c> / <c>:state-error</c> 驱动主题样式；
/// 模板与状态视觉稍后补齐；加载中态的 <c>Success</c> / <c>Error</c> 1.2s 自动回退由 <see cref="DispatcherTimer"/> 驱动。</para>
/// <para><b>本组件明确不重写 <c>OnChecked</c> / <c>OnUnchecked</c> 虚方法</b>，统一走 <see cref="IsCheckedChanged"/> 事件 —— 详见 <c>Av.Switch.md</c> §6.3 / §17.1。</para>
/// </summary>
public partial class AvSwitch : ToggleButton
{
    #region Styled Properties

    /// <summary>尺寸变体。默认 <see cref="SwitchSize.MD"/>。</summary>
    public static readonly StyledProperty<SwitchSize> SizeProperty =
        AvaloniaProperty.Register<AvSwitch, SwitchSize>(nameof(Size), SwitchSize.MD);

    /// <summary>开态内容槽（<c>object?</c>，可放图标 / 文字 / 任意控件），优先级高于 <see cref="OnLabel"/>。</summary>
    public static readonly StyledProperty<object?> CheckedContentProperty =
        AvaloniaProperty.Register<AvSwitch, object?>(nameof(CheckedContent));

    /// <summary>关态内容槽，优先级高于 <see cref="OffLabel"/>。</summary>
    public static readonly StyledProperty<object?> UncheckedContentProperty =
        AvaloniaProperty.Register<AvSwitch, object?>(nameof(UncheckedContent));

    /// <summary>开态短文本（Track 末端显示）。</summary>
    public static readonly StyledProperty<string?> OnLabelProperty =
        AvaloniaProperty.Register<AvSwitch, string?>(nameof(OnLabel));

    /// <summary>关态短文本（Track 末端显示）。</summary>
    public static readonly StyledProperty<string?> OffLabelProperty =
        AvaloniaProperty.Register<AvSwitch, string?>(nameof(OffLabel));

    /// <summary>是否处于加载中态。<c>true</c> 时锁定交互并显示 Spinner。</summary>
    public static readonly StyledProperty<bool> IsLoadingProperty =
        AvaloniaProperty.Register<AvSwitch, bool>(nameof(IsLoading));

    /// <summary>加载细分状态。<c>IsLoading=true</c> 时强制覆盖为 <see cref="SwitchLoadingState.Loading"/>。</summary>
    public static readonly StyledProperty<SwitchLoadingState> LoadingStateProperty =
        AvaloniaProperty.Register<AvSwitch, SwitchLoadingState>(
            nameof(LoadingState),
            SwitchLoadingState.None);

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类，供 FormItem 联动。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvSwitch, bool>(nameof(HasError));

    /// <summary>错误提示信息（不在自身内展示，由外层 FormItem/Tooltip 消费）。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvSwitch, string?>(nameof(ErrorMessage));

    /// <summary>开关右侧文字标签（等价于 <c>Content</c>，为语义清晰单独暴露）。</summary>
    public static readonly StyledProperty<string?> LabelProperty =
        AvaloniaProperty.Register<AvSwitch, string?>(nameof(Label));

    /// <summary>标签位置：<c>Left</c> / <c>Right</c>。默认 <c>Right</c>。</summary>
    public static readonly StyledProperty<SwitchLabelPlacement> LabelPlacementProperty =
        AvaloniaProperty.Register<AvSwitch, SwitchLabelPlacement>(
            nameof(LabelPlacement),
            SwitchLabelPlacement.Right);

    /// <summary>开关与标签之间的间距；<c>-1</c> 表示使用尺寸令牌默认值。</summary>
    public static readonly StyledProperty<double> LabelSpacingProperty =
        AvaloniaProperty.Register<AvSwitch, double>(nameof(LabelSpacing), -1d);

    /// <summary>
    /// 切换时执行的命令（仅在用户主动点击 / 键盘时执行；与 <c>IsChecked</c> 双绑时由控件裁决避免循环）。
    /// 推荐替代基类 <c>ToggleButton.Command</c>。
    /// </summary>
    public static readonly StyledProperty<ICommand?> ToggleCommandProperty =
        AvaloniaProperty.Register<AvSwitch, ICommand?>(nameof(ToggleCommand));

    /// <summary><see cref="ToggleCommand"/> 的命令参数。</summary>
    public static readonly StyledProperty<object?> ToggleCommandParameterProperty =
        AvaloniaProperty.Register<AvSwitch, object?>(nameof(ToggleCommandParameter));

    #endregion

    #region Direct (Read-only) Properties

    /// <summary><c>IsChecked == true</c> 的便捷布尔；半选态返回 <c>false</c>。</summary>
    public static readonly DirectProperty<AvSwitch, bool> IsOnProperty =
        AvaloniaProperty.RegisterDirect<AvSwitch, bool>(
            nameof(IsOn),
            o => o.IsChecked == true);

    private bool _hasFocus;
    /// <summary>是否拥有键盘焦点。</summary>
    public static readonly DirectProperty<AvSwitch, bool> HasFocusProperty =
        AvaloniaProperty.RegisterDirect<AvSwitch, bool>(
            nameof(HasFocus),
            o => o._hasFocus);

    /// <summary><c>IsEnabled &amp;&amp; !IsLoading</c>，外部用于判断"此刻是否真可点击"。</summary>
    public static readonly DirectProperty<AvSwitch, bool> EffectiveIsEnabledProperty =
        AvaloniaProperty.RegisterDirect<AvSwitch, bool>(
            nameof(EffectiveIsEnabled),
            o => o.IsEnabled && !o.IsLoading);

    #endregion

    #region Routed Events

    /// <summary>任意态变更后触发，Direct 路由；推荐替代 <c>OnChecked</c> / <c>OnUnchecked</c> 重写。<para>注：基类 <see cref="ToggleButton"/> 已声明同名 <c>IsCheckedChanged</c> 事件，本声明通过 <c>new</c> 关键字隐藏并改用 Direct 路由 + 自定义 <see cref="SwitchIsCheckedChangedEventArgs"/>。</para></summary>
    public static new readonly RoutedEvent<SwitchIsCheckedChangedEventArgs> IsCheckedChangedEvent =
        RoutedEvent.Register<AvSwitch, SwitchIsCheckedChangedEventArgs>(
            nameof(IsCheckedChanged), RoutingStrategies.Direct);

    /// <summary><c>IsChecked</c> 任意态变更事件（Direct 路由，含 OldValue / NewValue / Source / IsUserInitiated）。</summary>
    public new event EventHandler<SwitchIsCheckedChangedEventArgs>? IsCheckedChanged
    {
        add => AddHandler(IsCheckedChangedEvent, value);
        remove => RemoveHandler(IsCheckedChangedEvent, value);
    }

    /// <summary><c>IsLoading</c> 变化时触发，Direct 路由。</summary>
    public static readonly RoutedEvent<SwitchLoadingChangedEventArgs> IsLoadingChangedEvent =
        RoutedEvent.Register<AvSwitch, SwitchLoadingChangedEventArgs>(
            nameof(IsLoadingChanged), RoutingStrategies.Direct);

    /// <summary><c>IsLoading</c> 变化事件。</summary>
    public event EventHandler<SwitchLoadingChangedEventArgs>? IsLoadingChanged
    {
        add => AddHandler(IsLoadingChangedEvent, value);
        remove => RemoveHandler(IsLoadingChangedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动注册

    static AvSwitch()
    {
        // 无障碍默认名称随标签/内容同步
        LabelProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.SyncAutomationName());
        ContentControl.ContentProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.SyncAutomationName());

        // 基类 IsChecked 变化 → 推送 IsOnDirect（仅当值真变化时刷新 RaisePropertyChanged） + 触发 IsCheckedChanged
        IsCheckedProperty.Changed.AddClassHandler<AvSwitch>((o, e) => o.OnIsCheckedChangedInternal(e));

        // IsLoading / LoadingState / HasError 联动 → 伪类 + 派生属性刷新 + 计时器
        IsLoadingProperty.Changed.AddClassHandler<AvSwitch>((o, e) => o.OnIsLoadingChangedInternal(e));
        LoadingStateProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.UpdatePseudoClasses());
        HasErrorProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.UpdatePseudoClasses());

        // 伪类联动
        SizeProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.UpdatePseudoClasses());
        LabelPlacementProperty.Changed.AddClassHandler<AvSwitch>((o, _) => o.UpdatePseudoClasses());
    }

    #endregion

    #region Fields

    private DispatcherTimer? _statusFlashTimer;

    #endregion

    #region Ctor

    /// <summary>创建 AvSwitch 实例。</summary>
    public AvSwitch()
    {
        // 默认值：MD 尺寸 + ThreeState 关闭 + 标签右对齐 + IsEnabled=true + 焦点环不可见
        IsThreeState = false;
        UpdatePseudoClasses();
        SyncAutomationName();
        SyncAutomationStatus();
    }

    private string? _autoAutomationName;
    private string? _autoItemStatus;

    private void SyncAutomationName()
    {
        var current = AutomationProperties.GetName(this);
        if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

        var next = BuildAutomationName();
        _autoAutomationName = next;
        if (current != next) AutomationProperties.SetName(this, next);
    }

    private string BuildAutomationName()
    {
        if (!string.IsNullOrWhiteSpace(Label)) return Label!.Trim();
        var contentText = Content switch
        {
            string s when !string.IsNullOrWhiteSpace(s) => s.Trim(),
            TextBlock tb when !string.IsNullOrWhiteSpace(tb.Text) => tb.Text!.Trim(),
            _ => null
        };
        if (!string.IsNullOrEmpty(contentText)) return contentText;
        if (!string.IsNullOrWhiteSpace(Name)) return Name!;
        return "开关";
    }

    private void SyncAutomationStatus()
    {
        var current = AutomationProperties.GetItemStatus(this);
        if (!string.IsNullOrEmpty(current) && current != _autoItemStatus) return;

        var next = IsChecked == true ? "开" : (IsChecked is null ? "部分选中" : "关");
        _autoItemStatus = next;
        if (current != next) AutomationProperties.SetItemStatus(this, next);
    }

    #endregion

    #region 属性访问器

    /// <inheritdoc cref="SizeProperty"/>
    public SwitchSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <inheritdoc cref="CheckedContentProperty"/>
    public object? CheckedContent
    {
        get => GetValue(CheckedContentProperty);
        set => SetValue(CheckedContentProperty, value);
    }

    /// <inheritdoc cref="UncheckedContentProperty"/>
    public object? UncheckedContent
    {
        get => GetValue(UncheckedContentProperty);
        set => SetValue(UncheckedContentProperty, value);
    }

    /// <inheritdoc cref="OnLabelProperty"/>
    public string? OnLabel
    {
        get => GetValue(OnLabelProperty);
        set => SetValue(OnLabelProperty, value);
    }

    /// <inheritdoc cref="OffLabelProperty"/>
    public string? OffLabel
    {
        get => GetValue(OffLabelProperty);
        set => SetValue(OffLabelProperty, value);
    }

    /// <inheritdoc cref="IsLoadingProperty"/>
    public bool IsLoading
    {
        get => GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    /// <inheritdoc cref="LoadingStateProperty"/>
    public SwitchLoadingState LoadingState
    {
        get => GetValue(LoadingStateProperty);
        set => SetValue(LoadingStateProperty, value);
    }

    /// <inheritdoc cref="HasErrorProperty"/>
    public bool HasError
    {
        get => GetValue(HasErrorProperty);
        set => SetValue(HasErrorProperty, value);
    }

    /// <inheritdoc cref="ErrorMessageProperty"/>
    public string? ErrorMessage
    {
        get => GetValue(ErrorMessageProperty);
        set => SetValue(ErrorMessageProperty, value);
    }

    /// <inheritdoc cref="LabelProperty"/>
    public string? Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    /// <inheritdoc cref="LabelPlacementProperty"/>
    public SwitchLabelPlacement LabelPlacement
    {
        get => GetValue(LabelPlacementProperty);
        set => SetValue(LabelPlacementProperty, value);
    }

    /// <inheritdoc cref="LabelSpacingProperty"/>
    public double LabelSpacing
    {
        get => GetValue(LabelSpacingProperty);
        set => SetValue(LabelSpacingProperty, value);
    }

    /// <inheritdoc cref="ToggleCommandProperty"/>
    public ICommand? ToggleCommand
    {
        get => GetValue(ToggleCommandProperty);
        set => SetValue(ToggleCommandProperty, value);
    }

    /// <inheritdoc cref="ToggleCommandParameterProperty"/>
    public object? ToggleCommandParameter
    {
        get => GetValue(ToggleCommandParameterProperty);
        set => SetValue(ToggleCommandParameterProperty, value);
    }

    /// <inheritdoc cref="IsOnProperty"/>
    public bool IsOn => IsChecked == true;

    /// <inheritdoc cref="HasFocusProperty"/>
    public bool HasFocus => _hasFocus;

    /// <inheritdoc cref="EffectiveIsEnabledProperty"/>
    public bool EffectiveIsEnabled => IsEnabled && !IsLoading;

    #endregion

    #region 属性联动

    private void OnIsCheckedChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        var oldValue = e.OldValue as bool?;
        var newValue = e.NewValue as bool?;

        // 刷新 IsOn（DirectProperty 通知）
        RaisePropertyChanged(IsOnProperty, oldValue == true, newValue == true);

        // 派发 IsCheckedChanged（Direct 路由）
        RaiseEvent(new SwitchIsCheckedChangedEventArgs(
            IsCheckedChangedEvent,
            this,
            oldValue,
            newValue,
            isUserInitiated: false)); // 由基类 Click 触发的真用户态会在 OnPropertyChanged 之前先派发，本骨架暂不区分

        UpdatePseudoClasses();
        SyncAutomationStatus();

        // 触发 ToggleCommand（仅在非由命令自身循环回来的情况下；当前骨架未实现 IsChecked 绑定裁决，按 IsCheckedChanged 模式：点击 → 切换 → IsCheckedChanged → 业务更新数据源 → ToggleCommand 不重复执行
        // 此处保留：若 ToggleCommand 存在但 IsChecked 无外部数据源（DataContext 不可达），则执行命令交给业务异步完成 IsChecked
    }

    private void OnIsLoadingChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        var oldLoading = e.OldValue is bool ob && ob;
        var newLoading = e.NewValue is bool nb && nb;

        // IsLoading=true 强制覆盖 LoadingState=Loading
        if (newLoading && LoadingState != SwitchLoadingState.Loading)
        {
            SetCurrentValue(LoadingStateProperty, SwitchLoadingState.Loading);
        }
        // IsLoading=true → false：若 LoadingState 仍为 Loading（由 IsLoading 强制设的），恢复为 None
        else if (!newLoading && LoadingState == SwitchLoadingState.Loading)
        {
            SetCurrentValue(LoadingStateProperty, SwitchLoadingState.None);
        }

        // 刷新 EffectiveIsEnabled
        var oldEff = IsEnabled && !oldLoading;
        var newEff = IsEnabled && !newLoading;
        if (oldEff != newEff)
        {
            RaisePropertyChanged(EffectiveIsEnabledProperty, oldEff, newEff);
        }

        // 派发 IsLoadingChanged
        RaiseEvent(new SwitchLoadingChangedEventArgs(
            IsLoadingChangedEvent,
            this,
            oldLoading,
            newLoading,
            oldState: SwitchLoadingState.None, // 简化：旧 state 由 LoadingState 自己的 AddClassHandler 负责联动伪类
            newState: LoadingState));

        UpdatePseudoClasses();

        // IsLoading=false 离开时启动 Success/Error 自动回退计时器
        if (!newLoading && (LoadingState == SwitchLoadingState.Success || LoadingState == SwitchLoadingState.Error))
        {
            StartStatusFlashTimer();
        }
        else
        {
            StopStatusFlashTimer();
        }
    }

    #endregion

    #region 焦点跟踪

    /// <inheritdoc/>
    protected override void OnGotFocus(FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        SetFocusFlag(true);
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        SetFocusFlag(false);
    }

    private void SetFocusFlag(bool value)
    {
        if (_hasFocus == value) return;
        var old = _hasFocus;
        _hasFocus = value;
        RaisePropertyChanged(HasFocusProperty, old, _hasFocus);
    }

    #endregion

    #region Status Flash Timer（Success/Error 1.2s 自动回退）

    private void StartStatusFlashTimer()
    {
        StopStatusFlashTimer();

        // 默认 1.2s（Av.Duration.Switch.StatusFlash 令牌）；找不到则回退 1200ms
        var interval = TimeSpan.FromMilliseconds(1200d);
        var key = "Av.Duration.Switch.StatusFlash";
        if (Resources is not null
            && Resources.TryGetResource(key, null, out var res)
            && res is TimeSpan ts)
        {
            interval = ts;
        }

        _statusFlashTimer = new DispatcherTimer { Interval = interval };
        _statusFlashTimer.Tick += OnStatusFlashTimerTick;
        _statusFlashTimer.Start();
    }

    private void StopStatusFlashTimer()
    {
        if (_statusFlashTimer is null) return;
        _statusFlashTimer.Stop();
        _statusFlashTimer.Tick -= OnStatusFlashTimerTick;
        _statusFlashTimer = null;
    }

    private void OnStatusFlashTimerTick(object? sender, EventArgs e)
    {
        StopStatusFlashTimer();
        // 1.2s 到期：LoadingState → None（不修改 IsChecked，不清除 HasError —— 由业务自行处理）
        if (LoadingState == SwitchLoadingState.Success || LoadingState == SwitchLoadingState.Error)
        {
            SetCurrentValue(LoadingStateProperty, SwitchLoadingState.None);
        }
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses = { ":size-sm", ":size-md", ":size-lg" };
    private static readonly string[] LabelPlacementClasses = { ":label-left", ":label-right" };
    private static readonly string[] LoadingStateClasses = { ":state-loading", ":state-success", ":state-error" };

    private void UpdatePseudoClasses()
    {
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in LabelPlacementClasses) PseudoClasses.Remove(c);
        foreach (var c in LoadingStateClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":size-sm", Size == SwitchSize.SM);
        PseudoClasses.Set(":size-md", Size == SwitchSize.MD);
        PseudoClasses.Set(":size-lg", Size == SwitchSize.LG);

        PseudoClasses.Set(":label-left", LabelPlacement == SwitchLabelPlacement.Left);
        PseudoClasses.Set(":label-right", LabelPlacement == SwitchLabelPlacement.Right);

        PseudoClasses.Set(":error", HasError);

        // LoadingState 伪类（LoadingState=Loading 等价于 IsLoading=true，但模板层更细粒度）
        PseudoClasses.Set(":state-loading", IsLoading || LoadingState == SwitchLoadingState.Loading);
        PseudoClasses.Set(":state-success", LoadingState == SwitchLoadingState.Success);
        PseudoClasses.Set(":state-error", LoadingState == SwitchLoadingState.Error);
    }

    #endregion

    #region OnApplyTemplate（PART_* 缓存 — 后续模板补全时使用）

    private Border? _partTrack;
    private Ellipse? _partThumb;
    private Panel? _partLoadingRingHost;
    private TextBlock? _partOnLabel;
    private TextBlock? _partOffLabel;
    private ContentPresenter? _partCheckedContent;
    private ContentPresenter? _partUncheckedContent;
    private Border? _partFocusRing;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 解绑旧 PART 事件（如有）
        UnbindTemplateParts();

        base.OnApplyTemplate(e);

        // 缓存 PART 引用
        _partTrack = e.NameScope.Find<Border>("PART_Track");
        _partThumb = e.NameScope.Find<Ellipse>("PART_Thumb");
        _partLoadingRingHost = e.NameScope.Find<Panel>("PART_LoadingRingHost");
        _partOnLabel = e.NameScope.Find<TextBlock>("PART_OnLabel");
        _partOffLabel = e.NameScope.Find<TextBlock>("PART_OffLabel");
        _partCheckedContent = e.NameScope.Find<ContentPresenter>("PART_CheckedContent");
        _partUncheckedContent = e.NameScope.Find<ContentPresenter>("PART_UncheckedContent");
        _partFocusRing = e.NameScope.Find<Border>("PART_FocusRing");

        // 同步初始状态到模板（避免首次出现闪烁）
        SyncTemplateState();
    }

    private void UnbindTemplateParts()
    {
        // 骨架实现：当前无事件订阅，保留以备后续 OnApplyTemplate 增加交互时复用
        _partTrack = null;
        _partThumb = null;
        _partLoadingRingHost = null;
        _partOnLabel = null;
        _partOffLabel = null;
        _partCheckedContent = null;
        _partUncheckedContent = null;
        _partFocusRing = null;
    }

    private void SyncTemplateState()
    {
        // 标签可见性
        if (_partOnLabel is not null) _partOnLabel.IsVisible = IsChecked == true && !string.IsNullOrEmpty(OnLabel);
        if (_partOffLabel is not null) _partOffLabel.IsVisible = IsChecked == false && !string.IsNullOrEmpty(OffLabel);

        // 富内容槽可见性
        if (_partCheckedContent is not null) _partCheckedContent.IsVisible = IsChecked == true && CheckedContent is not null;
        if (_partUncheckedContent is not null) _partUncheckedContent.IsVisible = IsChecked == false && UncheckedContent is not null;
    }

    #endregion
}
