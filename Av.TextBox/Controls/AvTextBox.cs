using System;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Threading;
using Av.TextBox.Enums;

namespace Av.TextBox.Controls;

/// <summary>
/// AvTextBox：Av UI 设计系统的文本输入控件。
/// <para>基于 Avalonia.Controls.TextBox 实现，复用其完整的输入处理能力（键盘输入、IME、剪贴板、选区等）。</para>
/// </summary>
public partial class AvTextBox : Avalonia.Controls.TextBox
{
    #region Styled Properties (AvTextBox 特有)

    /// <summary>占位提示文字，仅在基类 <see cref="Avalonia.Controls.TextBox.PlaceholderText"/> 为空时显示。</summary>
    public static readonly StyledProperty<string?> PlaceholderProperty =
        AvaloniaProperty.Register<AvTextBox, string?>(nameof(Placeholder));

    /// <summary>是否显示一键清空按钮（获焦且非��时可见）。</summary>
    public static readonly StyledProperty<bool> IsClearableProperty =
        AvaloniaProperty.Register<AvTextBox, bool>(nameof(IsClearable));

    /// <summary>输入类型（Text/Number/Password/Email）。</summary>
    public static readonly StyledProperty<TextInputType> InputTypeProperty =
        AvaloniaProperty.Register<AvTextBox, TextInputType>(nameof(InputType), TextInputType.Text);

    /// <summary>是否显示字数统计（显示当前长度；设置了最大长度时显示“当前长度 / 最大长度”）。</summary>
    public static readonly StyledProperty<bool> ShowCountProperty =
        AvaloniaProperty.Register<AvTextBox, bool>(nameof(ShowCount));

    /// <summary>前缀插槽内容（可为字符串/图标/任意控件）。</summary>
    public static readonly StyledProperty<object?> PrefixProperty =
        AvaloniaProperty.Register<AvTextBox, object?>(nameof(Prefix));

    /// <summary>后缀插槽内容（可为字符串/图标/任意控件）。</summary>
    public static readonly StyledProperty<object?> SuffixProperty =
        AvaloniaProperty.Register<AvTextBox, object?>(nameof(Suffix));

    /// <summary>前缀矢量图标快捷通道（与 <see cref="Prefix"/> 二选一）。</summary>
    public static readonly StyledProperty<Geometry?> PrefixIconProperty =
        AvaloniaProperty.Register<AvTextBox, Geometry?>(nameof(PrefixIcon));

    /// <summary>后缀矢量图标快捷通道（与 <see cref="Suffix"/> 二选一）。</summary>
    public static readonly StyledProperty<Geometry?> SuffixIconProperty =
        AvaloniaProperty.Register<AvTextBox, Geometry?>(nameof(SuffixIcon));

    /// <summary>是否处于错误态，触发 <c>:error</c> 伪类。</summary>
    public static readonly StyledProperty<bool> HasErrorProperty =
        AvaloniaProperty.Register<AvTextBox, bool>(nameof(HasError));

    /// <summary>错误提示信息，供 FormItem 或 Tooltip 消费。</summary>
    public static readonly StyledProperty<string?> ErrorMessageProperty =
        AvaloniaProperty.Register<AvTextBox, string?>(nameof(ErrorMessage));

    /// <summary>尺寸变体。默认 MD。</summary>
    public static readonly StyledProperty<TextBoxSize> SizeProperty =
        AvaloniaProperty.Register<AvTextBox, TextBoxSize>(nameof(Size), TextBoxSize.MD);

    /// <summary>视觉样式变体。默认 Outline。</summary>
    public static readonly StyledProperty<TextBoxVariant> VariantProperty =
        AvaloniaProperty.Register<AvTextBox, TextBoxVariant>(nameof(Variant), TextBoxVariant.Outline);

    /// <summary>输入防抖延迟（毫秒）；0 表示��防抖。</summary>
    public static readonly StyledProperty<int> DebounceDelayProperty =
        AvaloniaProperty.Register<AvTextBox, int>(nameof(DebounceDelay), 0);

    /// <summary>当前字符数（用于模板绑定）。</summary>
    public static readonly StyledProperty<int> CharCountProperty =
        AvaloniaProperty.Register<AvTextBox, int>(nameof(CharCount), 0);

    /// <summary>
    /// 多行场景下文本与占位提示的垂直对齐方式。仅在 <see cref="Avalonia.Controls.TextBox.AcceptsReturn"/> = true 时生效，
    /// 单行场景下该属性被忽略，文本始终保持垂直居中。
    /// </summary>
    public static readonly StyledProperty<VerticalAlignment> MultilineTextAlignmentProperty =
        AvaloniaProperty.Register<AvTextBox, VerticalAlignment>(
            nameof(MultilineTextAlignment),
            VerticalAlignment.Top);

    #endregion

    #region Direct (Read-only) Properties

    private int _charCount;
    private bool _isEmpty = true;
    /// <summary><see cref="Avalonia.Controls.TextBox.Text"/> 是否为空或仅空白。</summary>
    public static readonly DirectProperty<AvTextBox, bool> IsEmptyProperty =
        AvaloniaProperty.RegisterDirect<AvTextBox, bool>(
            nameof(IsEmpty),
            o => o._isEmpty);

    private bool _hasFocus;
    /// <summary>是否拥有键盘焦点。</summary>
    public static readonly DirectProperty<AvTextBox, bool> HasFocusProperty =
        AvaloniaProperty.RegisterDirect<AvTextBox, bool>(
            nameof(HasFocus),
            o => o._hasFocus);

    private bool _isOverLimit;
    /// <summary>当前字数达到或超过 <see cref="Avalonia.Controls.TextBox.MaxLength"/>（仅在 <c>MaxLength &gt; 0</c> 时有意义）。</summary>
    public static readonly DirectProperty<AvTextBox, bool> IsOverLimitProperty =
        AvaloniaProperty.RegisterDirect<AvTextBox, bool>(
            nameof(IsOverLimit),
            o => o._isOverLimit);

    private int _displayCountSnapshot;
    private int _displayMaxSnapshot;
    private string _displayCountText = "0";
    /// <summary>
    /// 模板可见的字符数显示文本。<c>MaxLength &gt; 0</c> 时为 <c>"{当前字数} / {最大字数}"</c>，否则只显示当前字数。
    /// </summary>
    public static readonly DirectProperty<AvTextBox, string> DisplayCountTextProperty =
        AvaloniaProperty.RegisterDirect<AvTextBox, string>(
            nameof(DisplayCountText),
            o => o._displayCountText);

    #endregion

    #region Routed Events

    /// <summary>文本内容变更后触发（受 <see cref="DebounceDelay"/> 影响）。</summary>
    public new static readonly RoutedEvent<TextChangedEventArgs> TextChangedEvent =
        RoutedEvent.Register<AvTextBox, TextChangedEventArgs>(
            nameof(TextChanged), RoutingStrategies.Bubble);

    /// <summary>用户点击清空按钮后触发。</summary>
    public static readonly RoutedEvent<RoutedEventArgs> ClearedEvent =
        RoutedEvent.Register<AvTextBox, RoutedEventArgs>(
            nameof(Cleared), RoutingStrategies.Bubble);

    /// <summary>字符数变化事件（含 old/new 值）。</summary>
    public static readonly RoutedEvent<CharCountChangedEventArgs> CharCountChangedEvent =
        RoutedEvent.Register<AvTextBox, CharCountChangedEventArgs>(
            nameof(CharCountChanged), RoutingStrategies.Bubble);

    /// <summary>文本变更事件（受防抖影响，包含旧/新文本）。</summary>
    public new event EventHandler<TextChangedEventArgs>? TextChanged
    {
        add => AddHandler(TextChangedEvent, value);
        remove => RemoveHandler(TextChangedEvent, value);
    }

    /// <summary>清空事件。</summary>
    public event EventHandler<RoutedEventArgs>? Cleared
    {
        add => AddHandler(ClearedEvent, value);
        remove => RemoveHandler(ClearedEvent, value);
    }

    /// <summary>字数变化事件。</summary>
    public event EventHandler<CharCountChangedEventArgs>? CharCountChanged
    {
        add => AddHandler(CharCountChangedEvent, value);
        remove => RemoveHandler(CharCountChangedEvent, value);
    }

    #endregion

    #region Static Ctor — 属性联动注册

    static AvTextBox()
    {
        // 使用 TextBox 内置的 TextProperty
        Avalonia.Controls.TextBox.TextProperty.Changed.AddClassHandler<AvTextBox>((o, e) => o.OnTextChangedInternal(e));
        HasErrorProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        SizeProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        VariantProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        InputTypeProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        // 使用 TextBox 内置的 IsReadOnlyProperty
        Avalonia.Controls.TextBox.IsReadOnlyProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        IsClearableProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        ShowCountProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        // 使用 TextBox 内置的 AcceptsReturnProperty
        Avalonia.Controls.TextBox.AcceptsReturnProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdatePseudoClasses());
        // MaxLength 变化时重算 DisplayCountText / IsOverLimit
        Avalonia.Controls.TextBox.MaxLengthProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.UpdateDisplayCountAndLimit());
        PlaceholderProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.SyncAutomationName());
        Avalonia.Controls.TextBox.PlaceholderTextProperty.Changed.AddClassHandler<AvTextBox>((o, _) => o.SyncAutomationName());
    }

    #endregion

    #region Ctor

    private DispatcherTimer? _debounceTimer;
    private string? _pendingText;

    /// <summary>创建 AvTextBox 实例。</summary>
    public AvTextBox()
    {
        Focusable = true;
        IsTabStop = true;
        UpdatePseudoClasses();
        RecalculateDerived(Text);
        SyncAutomationName();
    }

    private string? _autoAutomationName;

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
        if (!string.IsNullOrWhiteSpace(Placeholder)) return Placeholder!.Trim();
        if (!string.IsNullOrWhiteSpace(PlaceholderText)) return PlaceholderText!.Trim();
        if (!string.IsNullOrWhiteSpace(Name)) return Name!;
        return "文本输入框";
    }

    #endregion

    #region Template Parts

    /// <summary>模板部件：清空按钮。</summary>
    public const string PART_ClearButton = "PART_ClearButton";
    /// <summary>模板部件：密码切换按钮。</summary>
    public const string PART_PasswordToggle = "PART_PasswordToggle";
    /// <summary>模板部件：文本呈现器（用于自定义拖选命中）。</summary>
    public const string PART_TextPresenter = "PART_TextPresenter";

    private Button? _clearButtonPart;
    private ToggleButton? _passwordTogglePart;
    private TextPresenter? _presenterPart;

    // 自定义拖选状态
    private bool _isDragSelecting;
    private int _dragAnchor;

    // Shift 选区扩展的锚点：
    // 标准编辑器行为——首次按 Shift+方向键时记下锚点（当前 CaretIndex），
    // 之后连续按 Shift+方向键时锚点保持不变，再次无 Shift 移动时清掉。
    private int _shiftAnchor = -1;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // 解绑旧的
        if (_clearButtonPart != null)
        {
            _clearButtonPart.Click -= OnClearButtonClicked;
        }
        if (_passwordTogglePart != null)
        {
            _passwordTogglePart.IsCheckedChanged -= OnPasswordToggleChanged;
        }

        _clearButtonPart = e.NameScope.Find<Button>(PART_ClearButton);
        if (_clearButtonPart != null)
        {
            _clearButtonPart.Click += OnClearButtonClicked;
        }

        _passwordTogglePart = e.NameScope.Find<ToggleButton>(PART_PasswordToggle);
        if (_passwordTogglePart != null)
        {
            _passwordTogglePart.IsCheckedChanged += OnPasswordToggleChanged;
        }

        _presenterPart = e.NameScope.Find<TextPresenter>(PART_TextPresenter);
    }

    private void OnPasswordToggleChanged(object? sender, RoutedEventArgs e)
    {
        // 使用 TextBox 内置的 RevealPassword 属性切换密码可见性
        RevealPassword = _passwordTogglePart?.IsChecked == true;
    }

    private void OnClearButtonClicked(object? sender, RoutedEventArgs e)
    {
        Clear();
    }

    /// <summary>
    /// 编程式清空 <see cref="Avalonia.Controls.TextBox.Text"/>，同时触发 <see cref="Cleared"/> 路由事件。
    /// </summary>
    public new void Clear()
    {
        if (IsReadOnly || !IsEnabled) return;
        Text = string.Empty;
        RaiseEvent(new RoutedEventArgs(ClearedEvent, this));
    }

    #endregion

    #region 属性联动 & 派生更新

    private void OnTextChangedInternal(AvaloniaPropertyChangedEventArgs e)
    {
        var oldText = e.OldValue as string;
        var newText = e.NewValue as string;

        // MaxLength 截断（>0 时生效）- 使用 TextBox 内置的 MaxLength
        if (MaxLength > 0 && newText != null && newText.Length > MaxLength)
        {
            // 避免递归：先关闭再重设；截断后新 TextProperty Changed 回调会再次进入本方法
            // 由下一轮 RecalculateDerived 走 UpdateDisplayCountAndLimit，所以这里直接 return 即可
            SetCurrentValue(Avalonia.Controls.TextBox.TextProperty, newText[..MaxLength]);
            return;
        }

        RecalculateDerived(newText);
        UpdatePseudoClasses();

        // 字数变化事件
        var oldCount = oldText?.Length ?? 0;
        var newCount = newText?.Length ?? 0;
        if (oldCount != newCount)
        {
            RaiseEvent(new CharCountChangedEventArgs(CharCountChangedEvent, this, oldCount, newCount));
        }

        // TextChanged（受防抖影响）
        if (DebounceDelay > 0)
        {
            _pendingText = newText;
            EnsureDebounceTimer();
            _debounceTimer!.Stop();
            _debounceTimer.Interval = TimeSpan.FromMilliseconds(DebounceDelay);
            _debounceTimer.Start();
        }
        else
        {
            RaiseEvent(new TextChangedEventArgs(TextChangedEvent, this, oldText, newText));
        }
    }

    private void EnsureDebounceTimer()
    {
        if (_debounceTimer != null) return;
        _debounceTimer = new DispatcherTimer();
        _debounceTimer.Tick += (_, _) =>
        {
            _debounceTimer!.Stop();
            RaiseEvent(new TextChangedEventArgs(TextChangedEvent, this, null, _pendingText));
        };
    }

    private void RecalculateDerived(string? current)
    {
        var oldCount = _charCount;
        var oldEmpty = _isEmpty;

        _charCount = current?.Length ?? 0;
        _isEmpty = string.IsNullOrWhiteSpace(current);

        // 同步更新 StyledProperty 版本的 CharCount（用于模板绑定）
        SetCurrentValue(CharCountProperty, _charCount);

        // 派生：当前字数显示文本 + 是否已达上限
        UpdateDisplayCountAndLimit();

        if (oldEmpty != _isEmpty)
        {
            RaisePropertyChanged(IsEmptyProperty, oldEmpty, _isEmpty);
        }
    }

    /// <summary>
    /// 重算 <see cref="DisplayCountText"/> 与 <see cref="IsOverLimit"/>。
    /// 在 Text 或 MaxLength 变化时调用。
    /// </summary>
    private void UpdateDisplayCountAndLimit()
    {
        // IsOverLimit：仅在 MaxLength>0 时有意义，== 视为到限
        var newOverLimit = MaxLength > 0 && _charCount >= MaxLength;
        if (newOverLimit != _isOverLimit)
        {
            var old = _isOverLimit;
            _isOverLimit = newOverLimit;
            RaisePropertyChanged(IsOverLimitProperty, old, _isOverLimit);
        }
        // 伪类：超限
        PseudoClasses.Set(":over-limit", _isOverLimit);

        // DisplayCountText：仅当 (CharCount, MaxLength) 实际变化时才重算+通知，避免重复 RaisePropertyChanged
        if (_charCount == _displayCountSnapshot && MaxLength == _displayMaxSnapshot)
        {
            return;
        }
        var newText = MaxLength > 0
            ? $"{_charCount} / {MaxLength}"
            : _charCount.ToString();
        var oldText = _displayCountText;
        _displayCountSnapshot = _charCount;
        _displayMaxSnapshot = MaxLength;
        _displayCountText = newText;
        RaisePropertyChanged(DisplayCountTextProperty, oldText, newText);
    }

    #endregion

    #region 拖选（自定义接管）

    // 背景：本控件模板把 TextPresenter 包在一层 Grid 内，导致基类
    // OnPointerMoved 里 "e.Pointer.Captured == _presenter" 的门控无法命中
    // （捕获目标不是我们模板中的 presenter 实例），拖动时选区不更新。
    // 这里在控件层自行接管拖选：按下→定位光标并进入拖选；移动→把选区终点
    // 跟到鼠标位置；释放→退出拖选。单击/双击/三击的初始定位仍交给 base 处理。

    /// <inheritdoc/>
    protected override void OnPointerPressed(Avalonia.Input.PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (_presenterPart == null) return;
        if (e.Pointer.Type != PointerType.Mouse) return;

        var props = e.GetCurrentPoint(this).Properties;
        if (!props.IsLeftButtonPressed) return;

        // 双击/三击是选词/全选，不进入字符级拖选
        if (e.ClickCount == 1)
        {
            _isDragSelecting = true;
            // 记下锚点：按下时基类已把光标定位到按下点，caret 即选区起点。
            _dragAnchor = _presenterPart.CaretIndex;
            // 抢占捕获到 presenter：保证后续 Move/Release 都路由到本控件
            e.Pointer.Capture(_presenterPart);
            // 鼠标按下重置 Shift 锚点：标准编辑器行为——点选后 Shift+方向键
            // 应从新点击位置开始扩展，而不是延续之前的锚点。
            _shiftAnchor = -1;
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerMoved(Avalonia.Input.PointerEventArgs e)
    {
        if (_isDragSelecting && _presenterPart != null &&
            e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            var point = e.GetPosition(_presenterPart);
            point = new Point(
                Math.Clamp(point.X, 0, Math.Max(_presenterPart.Bounds.Width - 1, 0)),
                Math.Clamp(point.Y, 0, Math.Max(_presenterPart.Bounds.Height - 1, 0)));

            _presenterPart.MoveCaretToPoint(point);
            int caret = _presenterPart.CaretIndex;
            // 锚点为起点，当前 caret 为终点；caret < anchor 时交换，
            // TextBox 要求 SelectionStart <= SelectionEnd。
            int start = Math.Min(_dragAnchor, caret);
            int end = Math.Max(_dragAnchor, caret);
            SetCurrentValue(SelectionStartProperty, start);
            SetCurrentValue(SelectionEndProperty, end);
            // 拖选结束时把 caret 同步到新位置（不依赖基类折叠回写，
            // 手动放在最后一步——此时 start != end，SetCurrentValue 不会触发级联）。
            SetCurrentValue(CaretIndexProperty, caret);
            // 拖选完成后清掉 Shift 锚点：标准行为——鼠标拖选是新一轮选区起点。
            _shiftAnchor = -1;
            e.Handled = true;
            return;
        }

        base.OnPointerMoved(e);
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(Avalonia.Input.PointerReleasedEventArgs e)
    {
        if (_isDragSelecting)
        {
            _isDragSelecting = false;
            if (e.Pointer.Captured == _presenterPart)
            {
                e.Pointer.Capture(null);
            }
        }

        base.OnPointerReleased(e);
    }

    /// <summary>
    /// Shift + 方向键 / Home / End / 上下键 扩展选区。
    /// <para>
    /// 为什么不在这里 <c>base.OnKeyDown(e)</c>：基类 <see cref="TextBox"/> 的 <c>OnCaretIndexChanged</c>
    /// 会强制把 <c>SelectionStart</c> 和 <c>SelectionEnd</c> 折叠到 <c>CaretIndex</c>——
    /// 任何对 <c>CaretIndex</c> 的 <c>SetCurrentValue</c> 都会瞬间清空选区。
    /// 而 <c>OnSelectionStartChanged / OnSelectionEndChanged</c> 只在折叠态（start == end）
    /// 才会回写 <c>CaretIndex</c>，所以只要选区非折叠，单独改 Start/End 不会被回写。
    /// </para>
    /// <para>
    /// 本实现走"先扩选区，再移 caret"路径：c 步骤基类确实会折叠一次选区，
    /// 但 d 步骤在 c 之后立刻重新拉成扩展态——此时 start != end，回写条件不成立，
    /// CaretIndex 保留为 newCaret。锚点 <c>_shiftAnchor</c> 跨多次 Shift+方向键保持不变，
    /// 模拟标准编辑器的"按住 Shift 持续选区"行为。
    /// </para>
    /// </summary>
    protected override void OnKeyDown(Avalonia.Input.KeyEventArgs e)
    {
        // 只处理 Shift + (Left/Right/Home/End/Up/Down) 这六键。
        if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift) ||
            _presenterPart == null ||
            string.IsNullOrEmpty(Text))
        {
            // 非目标组合键：清掉 shift 锚点（仅在无 Shift 时清；带 Shift 的其它键不应清锚点）
            if (!e.KeyModifiers.HasFlag(KeyModifiers.Shift))
            {
                _shiftAnchor = -1;
            }
            base.OnKeyDown(e);
            return;
        }

        int newCaret = CaretIndex;
        bool handled = false;

        switch (e.Key)
        {
            case Key.Left:
                newCaret = Math.Max(0, CaretIndex - 1);
                handled = true;
                break;
            case Key.Right:
                newCaret = Math.Min(Text.Length, CaretIndex + 1);
                handled = true;
                break;
            case Key.Home:
                newCaret = 0;
                handled = true;
                break;
            case Key.End:
                newCaret = Text.Length;
                handled = true;
                break;
            case Key.Up:
            case Key.Down:
                // HandleShiftVerticalKey 内部处理单行退化和多行 MoveCaretVertical
                handled = HandleShiftVerticalKey(e.Key, out newCaret);
                break;
        }

        if (!handled)
        {
            // Shift + 其它键（PgUp/PgDn/Ctrl+End 等）不在我们处理范围，交给基类。
            // 但也不清 _shiftAnchor，让它保持，等待下一次方向键继续扩展。
            base.OnKeyDown(e);
            return;
        }

        e.Handled = true;

        // 计算锚点：首次 Shift 扩展记下当前 CaretIndex；已有锚点则保持。
        // 锚点语义："选区中用户最初落子的那一端"——以**当前光标位置**为锚点。
        // 理由：
        //   1) 基类 TextBox 的不变量——CaretIndex 必然等于 SelectionStart 或 SelectionEnd
        //      （OnCaretIndexChanged 强制折叠，回写仅在折叠态生效），
        //      所以"光标在哪一端"等价于"用户上次操作落子在哪一端"。
        //   2) 标准编辑器行为——用户点击/方向键移动后，光标位置即为下一次 Shift 扩展的锚点；
        //      选区的另一端（SelectionStart 或 SelectionEnd 中不等于 CaretIndex 的那一个）
        //      不参与锚点计算，避免"从已有选区中间按 Shift"时锚点错位。
        //   3) _shiftAnchor 跨多次 Shift+方向键保持不变，模拟"按住 Shift 持续选区"。
        int anchor = _shiftAnchor >= 0 ? _shiftAnchor : CaretIndex;

        int start = Math.Min(anchor, newCaret);
        int end = Math.Max(anchor, newCaret);

        // 关键：SetCurrentValue 触发基类 OnPropertyChanged 同步派发。
        // a/b：先扩选区到目标范围（非折叠态，回写 CaretIndex 的条件不成立）。
        SetCurrentValue(SelectionStartProperty, start);
        SetCurrentValue(SelectionEndProperty, end);

        // c：基类 OnCaretIndexChanged 会强制把 Start/End 折叠到 newCaret。
        //    这一步是必须的——不更新 CaretIndex，光标位置不会真正移动。
        SetCurrentValue(CaretIndexProperty, newCaret);

        // d：折叠后立刻重新扩展。此时 SelectionStart 刚被折叠成 newCaret，
        //    SelectionEnd == newCaret（折叠态），所以 d 的第一行
        //    SetCurrentValue(SelectionStart, start) 会触发
        //    OnSelectionStartChanged：end != start（已是 end），所以不会回写 CaretIndex ✓
        SetCurrentValue(SelectionStartProperty, start);
        SetCurrentValue(SelectionEndProperty, end);

        // 记录/保留锚点，便于下一次 Shift+方向键继续扩展。
        _shiftAnchor = anchor;
    }

    /// <summary>
    /// 处理 Shift + Up / Down：按行移动光标，自动保持视觉列。
    /// <para>
    /// 单行场景（AcceptsReturn=false 或只有一行）退化为 Shift+Home / Shift+End。
    /// 多行场景委托给 <see cref="TextPresenter.MoveCaretVertical"/>——
    /// presenter 内部已实现"按行移动 + 保持导航列"的标准行为，
    /// 其 _navigationPosition 字段会在每次鼠标点击/方向键移动时由基类或
    /// TextPresenter 自身自动维护，我们无需在外层缓存 X 偏移。
    /// </para>
    /// <para>
    /// <b>注意：</b>此方法必须在已确认 <c>_presenterPart != null &amp;&amp; !string.IsNullOrEmpty(Text)</c> 的前提下调用。
    /// </para>
    /// </summary>
    /// <param name="key">当前按下的键，必为 <see cref="Key.Up"/> 或 <see cref="Key.Down"/>。</param>
    /// <param name="newCaret">输出：移动后的光标位置。</param>
    /// <returns>是否成功计算出 newCaret。</returns>
    private bool HandleShiftVerticalKey(Key key, out int newCaret)
    {
        newCaret = CaretIndex;

        // 单行场景：AcceptsReturn=false 时不存在"行"概念，
        // 标准编辑器退化为 Up=Home / Down=End。
        var textLayout = _presenterPart!.TextLayout;
        if (!AcceptsReturn || textLayout.TextLines.Count <= 1)
        {
            newCaret = key == Key.Up ? 0 : Text!.Length;
            return true;
        }

        // 多行场景：委托给 TextPresenter 内部实现。
        // MoveCaretVertical 内部：
        //   1. 用 _navigationPosition 记住的 X 偏移作为目标列；
        //   2. 在该列对应的上一行/下一行找最近字符；
        //   3. 更新 _presenter.CaretIndex（通过 TemplateBinding 同步到 AvTextBox.CaretIndex）。
        // 边界：首行再按 Up / 末行再按 Down 时方法内部直接 return，光标不动。
        var direction = key == Key.Down
            ? LogicalDirection.Forward
            : LogicalDirection.Backward;
        _presenterPart.MoveCaretVertical(direction);
        newCaret = _presenterPart.CaretIndex;
        return true;
    }

    #endregion

    #region 焦点跟踪

    /// <inheritdoc/>
    protected override void OnGotFocus(Avalonia.Input.FocusChangedEventArgs e)
    {
        base.OnGotFocus(e);
        SetFocusFlag(true);
    }

    /// <inheritdoc/>
    protected override void OnLostFocus(Avalonia.Input.FocusChangedEventArgs e)
    {
        base.OnLostFocus(e);
        SetFocusFlag(false);
    }

    private void SetFocusFlag(bool value)
    {
        if (_hasFocus == value) return;
        var old = _hasFocus;
        _hasFocus = value;
        RaisePropertyChanged(HasFocusProperty, old, value);
    }

    #endregion

    #region Pseudo Classes

    private static readonly string[] SizeClasses =
        { ":size-xs", ":size-sm", ":size-md", ":size-lg" };

    private static readonly string[] VariantClasses =
        { ":variant-outline", ":variant-filled", ":variant-underline" };

    private static readonly string[] InputTypeClasses =
        { ":input-text", ":input-number", ":input-password", ":input-email" };

    private void UpdatePseudoClasses()
    {
        foreach (var c in SizeClasses) PseudoClasses.Remove(c);
        foreach (var c in VariantClasses) PseudoClasses.Remove(c);
        foreach (var c in InputTypeClasses) PseudoClasses.Remove(c);

        PseudoClasses.Set(":size-xs", Size == TextBoxSize.XS);
        PseudoClasses.Set(":size-sm", Size == TextBoxSize.SM);
        PseudoClasses.Set(":size-md", Size == TextBoxSize.MD);
        PseudoClasses.Set(":size-lg", Size == TextBoxSize.LG);

        PseudoClasses.Set(":variant-outline", Variant == TextBoxVariant.Outline);
        PseudoClasses.Set(":variant-filled", Variant == TextBoxVariant.Filled);
        PseudoClasses.Set(":variant-underline", Variant == TextBoxVariant.Underline);

        PseudoClasses.Set(":input-text", InputType == TextInputType.Text);
        PseudoClasses.Set(":input-number", InputType == TextInputType.Number);
        PseudoClasses.Set(":input-password", InputType == TextInputType.Password);
        PseudoClasses.Set(":input-email", InputType == TextInputType.Email);

        PseudoClasses.Set(":error", HasError);
        PseudoClasses.Set(":empty", _isEmpty);
        PseudoClasses.Set(":clearable", IsClearable);
        PseudoClasses.Set(":show-count", ShowCount);
        PseudoClasses.Set(":multiline", AcceptsReturn);
        PseudoClasses.Set(":readonly", IsReadOnly);
    }

    #endregion
}

/// <summary>
/// AvTextBox 文本变更事件参数（含 old/new 文本）。
/// </summary>
public sealed class TextChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧文本（外部改动时可能为 null）。</summary>
    public string? OldText { get; }
    /// <summary>新文本。</summary>
    public string? NewText { get; }

    /// <summary>创建实例。</summary>
    public TextChangedEventArgs(RoutedEvent routedEvent, object source, string? oldText, string? newText)
        : base(routedEvent, source)
    {
        OldText = oldText;
        NewText = newText;
    }
}

/// <summary>
/// AvTextBox 字符数变化事件参数。
/// </summary>
public sealed class CharCountChangedEventArgs : RoutedEventArgs
{
    /// <summary>旧字符数。</summary>
    public int OldCount { get; }
    /// <summary>新字符数。</summary>
    public int NewCount { get; }

    /// <summary>创建实例。</summary>
    public CharCountChangedEventArgs(RoutedEvent routedEvent, object source, int oldCount, int newCount)
        : base(routedEvent, source)
    {
        OldCount = oldCount;
        NewCount = newCount;
    }
}