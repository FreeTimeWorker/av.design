using System;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Av.NumberInput.Enums;
using Av.NumberInput.Events;
using Av.TextBox.Controls;

namespace Av.NumberInput.Controls;

/// <summary>
/// AvNumberInput 的模板应用 / 交互 / 验证逻辑。
/// <para>详见 <c>Av.NumberInput.md</c> §6（模板） / §8（键盘） / §10（验证管道）。</para>
/// </summary>
public partial class AvNumberInput
{
    #region OnApplyTemplate

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        // 解绑旧 PART
        UnbindTemplateParts();

        base.OnApplyTemplate(e);

        // 缓存 PART 引用
        _partTextBox = e.NameScope.Find<AvTextBox>("PART_TextBox");
        _partStepper = e.NameScope.Find<Panel>("PART_Stepper");
        _partStepperUp = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_StepperUp");
        _partStepperDown = e.NameScope.Find<global::Avalonia.Controls.Button>("PART_StepperDown");

        // 绑定 PART 事件
        BindTemplateParts();

        // 同步初始状态（避免首次出现闪烁）
        SyncTemplateState();
    }

    private void UnbindTemplateParts()
    {
        if (_partTextBox is not null)
        {
            _partTextBox.RemoveHandler(InputElement.KeyDownEvent, OnTextBoxKeyDown);
            _partTextBox.RemoveHandler(InputElement.LostFocusEvent, OnTextBoxLostFocus);
            _partTextBox.RemoveHandler(InputElement.PointerWheelChangedEvent, OnTextBoxPointerWheel);
            _partTextBox.RemoveHandler(global::Avalonia.Controls.TextBox.TextChangedEvent, OnTextBoxTextChanged);
            _partTextBox.RemoveHandler(InputElement.TextInputEvent, OnTextBoxTextInput);
        }
        if (_partStepperUp is not null)
        {
            _partStepperUp.RemoveHandler(InputElement.PointerPressedEvent, OnStepperUpPointerPressed);
            _partStepperUp.RemoveHandler(InputElement.PointerReleasedEvent, OnStepperPointerReleased);
            _partStepperUp.RemoveHandler(InputElement.PointerCaptureLostEvent, OnStepperPointerCaptureLost);
        }
        if (_partStepperDown is not null)
        {
            _partStepperDown.RemoveHandler(InputElement.PointerPressedEvent, OnStepperDownPointerPressed);
            _partStepperDown.RemoveHandler(InputElement.PointerReleasedEvent, OnStepperPointerReleased);
            _partStepperDown.RemoveHandler(InputElement.PointerCaptureLostEvent, OnStepperPointerCaptureLost);
        }

        StopLongPressTimer();
    }

    private void BindTemplateParts()
    {
        if (_partTextBox is not null)
        {
            // 强制锁定为数字输入
            _partTextBox.InputType = Av.TextBox.Enums.TextInputType.Number;

            // 代理属性 → 内部 AvTextBox
            _partTextBox.Placeholder = Placeholder;
            _partTextBox.IsReadOnly = IsReadOnly;
            _partTextBox.IsClearable = IsClearable;
            _partTextBox.DebounceDelay = DebounceDelay;
            _partTextBox.HasError = HasError;
            _partTextBox.ErrorMessage = ErrorMessage;
            _partTextBox.Prefix = Prefix;
            _partTextBox.Suffix = Suffix;
            _partTextBox.Text = DisplayText;
            _lastValidText = DisplayText;  // 初始化最后有效文本

            _partTextBox.AddHandler(InputElement.KeyDownEvent, OnTextBoxKeyDown, handledEventsToo: true);
            _partTextBox.AddHandler(InputElement.LostFocusEvent, OnTextBoxLostFocus);
            _partTextBox.AddHandler(InputElement.PointerWheelChangedEvent, OnTextBoxPointerWheel);
            _partTextBox.AddHandler(global::Avalonia.Controls.TextBox.TextChangedEvent, OnTextBoxTextChanged);
            _partTextBox.AddHandler(InputElement.TextInputEvent, OnTextBoxTextInput, handledEventsToo: true);
        }
        if (_partStepperUp is not null)
        {
            _partStepperUp.AddHandler(InputElement.PointerPressedEvent, OnStepperUpPointerPressed, handledEventsToo: true);
            _partStepperUp.AddHandler(InputElement.PointerReleasedEvent, OnStepperPointerReleased, handledEventsToo: true);
            _partStepperUp.AddHandler(InputElement.PointerCaptureLostEvent, OnStepperPointerCaptureLost, handledEventsToo: true);
        }
        if (_partStepperDown is not null)
        {
            _partStepperDown.AddHandler(InputElement.PointerPressedEvent, OnStepperDownPointerPressed, handledEventsToo: true);
            _partStepperDown.AddHandler(InputElement.PointerReleasedEvent, OnStepperPointerReleased, handledEventsToo: true);
            _partStepperDown.AddHandler(InputElement.PointerCaptureLostEvent, OnStepperPointerCaptureLost, handledEventsToo: true);
        }

        // 初始焦点刷新
        RefreshIsFocused();
        SyncAutomationName();
    }

    private void SyncTemplateState()
    {
        // Stepper 可见性
        if (_partStepper is not null)
            _partStepper.IsVisible = ShowStepper;
    }

    /// <summary>
    /// 把代理属性同步到内部 <c>PART_TextBox</c>。
    /// <para>与 DatePicker 一致：属性变化时调用，确保内部 TextBox 状态同步。</para>
    /// </summary>
    private void SyncToTextBox()
    {
        if (_partTextBox is null) return;
        _partTextBox.Placeholder = Placeholder;
        _partTextBox.IsReadOnly = IsReadOnly;
        _partTextBox.IsClearable = IsClearable;
        _partTextBox.DebounceDelay = DebounceDelay;
        _partTextBox.HasError = HasError;
        _partTextBox.ErrorMessage = ErrorMessage;
        _partTextBox.Prefix = Prefix;
        _partTextBox.Suffix = Suffix;
    }

    #endregion

    #region 内部 AvTextBox 事件转发

    /// <summary>
    /// TextInput 事件处理：阻止非数字字符输入。
    /// <para>
    /// 允许的字符：0-9、小数点、负号、退格、删除等控制字符（由 TextBox 基类处理）。
    /// </para>
    /// </summary>
    private void OnTextBoxTextInput(object? sender, TextInputEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        if (string.IsNullOrEmpty(e.Text))
        {
            // 空输入或控制字符，允许通过
            return;
        }

        // 确保 _partTextBox 可用
        if (_partTextBox is null) return;

        try
        {
            // 获取当前文本和光标位置
            var currentText = _partTextBox.Text ?? string.Empty;
            var textLength = currentText.Length;
            var caretIndex = Math.Clamp(_partTextBox.CaretIndex, 0, textLength);
            var selectionStart = Math.Clamp(_partTextBox.SelectionStart, 0, textLength);
            var selectionEnd = Math.Clamp(_partTextBox.SelectionEnd, 0, textLength);

            // 预览输入后的文本
            var textToInsert = e.Text;
            var hasSelection = selectionStart != selectionEnd;

            string newText;
            if (hasSelection)
            {
                // 有选区：替换选区内容
                var start = Math.Min(selectionStart, selectionEnd);
                var end = Math.Max(selectionStart, selectionEnd);
                newText = currentText[..start] + textToInsert + currentText[end..];
            }
            else
            {
                // 无选区：插入到光标位置
                newText = currentText[..caretIndex] + textToInsert + currentText[caretIndex..];
            }

            // 验证新文本是否为有效的数字格式
            if (!IsValidNumberInput(newText))
            {
                e.Handled = true;
            }
        }
        catch
        {
            // 发生任何异常时，允许输入通过（避免阻止正常输入）
        }
    }

    /// <summary>
    /// 验证字符串是否为有效的数字输入格式。
    /// <para>
    /// 允许：空字符串、单独的负号、单独的小数点、负号+小数点、有效的数字字符串（支持千分位逗号）。
    /// </para>
    /// </summary>
    private bool IsValidNumberInput(string text)
    {
        if (string.IsNullOrEmpty(text))
            return true;

        // 允许单独的负号（用户正在输入负数）
        if (text == "-")
            return true;

        // 允许单独的小数点（用户正在输入小数）
        if (text == ".")
            return true;

        // 允许负号+小数点（用户正在输入负小数）
        if (text == "-.")
            return true;

        // 检查是否为有效数字（支持负号、小数点、千分位逗号）
        // NumberStyles.Number 支持：前导符号、千分位分隔符、小数点、尾随符号
        return double.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out _);
    }

    private void OnTextBoxKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled) return;
        if (IsReadOnly || !IsEnabled) return;

        // Ctrl+V 粘贴：在 TextBox 自身处理前介入（标记为 Paste 来源）
        if ((e.KeyModifiers & KeyModifiers.Control) != 0 && e.Key == Key.V)
        {
            // 让 TextBox 自己处理粘贴，TextChanged 时再识别 Source=Paste
            return;
        }

        var shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        var alt = (e.KeyModifiers & KeyModifiers.Alt) != 0;
        var stepMul = shift ? 10d : (alt ? 0.1d : 1d);
        var delta = Step * stepMul;

        switch (e.Key)
        {
            case Key.Up:
                ApplyStepWithBoundary(+delta, ValueChangeSource.Keyboard);
                e.Handled = true;
                break;
            case Key.Down:
                ApplyStepWithBoundary(-delta, ValueChangeSource.Keyboard);
                e.Handled = true;
                break;
            case Key.PageUp:
                ApplyStepWithBoundary(+Step * 10d, ValueChangeSource.Keyboard);
                e.Handled = true;
                break;
            case Key.PageDown:
                ApplyStepWithBoundary(-Step * 10d, ValueChangeSource.Keyboard);
                e.Handled = true;
                break;
            case Key.Home:
                if (Min is double mn)
                {
                    SetCurrentValue(ValueProperty, mn);
                    e.Handled = true;
                }
                break;
            case Key.End:
                if (Max is double mx)
                {
                    SetCurrentValue(ValueProperty, mx);
                    e.Handled = true;
                }
                break;
            case Key.Enter:
                TryCommitValue(ValueChangeSource.EnterCommit);
                e.Handled = true;
                break;
            case Key.Escape:
                // 还原到 CommittedValue
                SetCurrentValue(ValueProperty, CommittedValue);
                if (_partTextBox is not null) _partTextBox.Text = DisplayText;
                e.Handled = true;
                break;
        }
    }

    private void OnTextBoxLostFocus(object? sender, RoutedEventArgs e)
    {
        TryCommitValue(ValueChangeSource.LostFocusCommit);
        RefreshIsFocused();
    }

    private void OnTextBoxPointerWheel(object? sender, PointerWheelEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        var dy = e.Delta.Y;
        if (dy == 0) return;

        // 80ms 防抖：累计 delta，节流到一次 ApplyStepWithBoundary
        _wheelPendingDelta += dy > 0 ? 1 : -1;
        if (_wheelDebounceTimer is null)
        {
            _wheelDebounceTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(80d)
            };
            _wheelDebounceTimer.Tick += (_, _) =>
            {
                var pending = _wheelPendingDelta;
                _wheelPendingDelta = 0;
                _wheelDebounceTimer!.Stop();
                _wheelDebounceTimer = null;
                if (pending == 0) return;
                ApplyStepWithBoundary(pending * Step, ValueChangeSource.MouseWheel);
            };
        }
        _wheelDebounceTimer.Start();
        // 阻止事件冒泡，防止在有滚动条的页面中滚动整个页面
        e.Handled = true;
    }

    private void OnTextBoxTextChanged(object? sender, global::Avalonia.Controls.TextChangedEventArgs e)
    {
        // 不在这里直接修改 Value（避免循环），而是在 TryCommitValue 中按需提交
        if (_partTextBox is null) return;

        var currentText = _partTextBox.Text ?? string.Empty;

        // 验证输入：无效则回滚到最后有效文本
        if (!IsValidNumberInput(currentText))
        {
            _partTextBox.Text = _lastValidText;
            // 将光标移到末尾
            _partTextBox.CaretIndex = _lastValidText.Length;
            return;
        }

        // 更新最后有效文本
        _lastValidText = currentText;

        // 实时预览：更新 DisplayText
        if (TryParse(currentText, out var parsed))
        {
            var clamped = ClampValue(parsed);
            var rounded = RoundToPrecision(clamped);
            // 实时显示：不改变 Value，但刷新 DisplayText 反映用户输入
            var old = _displayText;
            _displayText = FormatValue(rounded);
            if (old != _displayText) RaisePropertyChanged(DisplayTextProperty, old, _displayText);
        }
    }

    #endregion

    #region Stepper 按钮事件

    private void OnStepperUpPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        e.Handled = true;

        if (IsAtMax) { RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this)); return; }

        ApplyStepWithBoundary(+Step, ValueChangeSource.StepperButton, isLongPress: false);
        RaiseEvent(new StepperClickEventArgs(StepperClickEvent, this, StepperDirection.Up, isLongPress: false, repeatCount: 1));
        StartLongPressTimer(StepperDirection.Up);
    }

    private void OnStepperDownPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (IsReadOnly || !IsEnabled) return;
        e.Handled = true;

        if (IsAtMin) { RaiseEvent(new RoutedEventArgs(MinReachedEvent, this)); return; }

        ApplyStepWithBoundary(-Step, ValueChangeSource.StepperButton, isLongPress: false);
        RaiseEvent(new StepperClickEventArgs(StepperClickEvent, this, StepperDirection.Down, isLongPress: false, repeatCount: 1));
        StartLongPressTimer(StepperDirection.Down);
    }

    private void OnStepperPointerReleased(object? sender, PointerReleasedEventArgs e)
    {
        StopLongPressTimer();
    }

    private void OnStepperPointerCaptureLost(object? sender, PointerCaptureLostEventArgs e)
    {
        StopLongPressTimer();
    }

    private void StartLongPressTimer(StepperDirection direction)
    {
        StopLongPressTimer();
        _longPressDirection = direction;
        _longPressRepeatCount = 1;

        // 500ms 后开始 long-press 重复
        _longPressTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500d)
        };
        _longPressTimer.Tick += OnLongPressStart;
        _longPressTimer.Start();
    }

    private void OnLongPressStart(object? sender, EventArgs e)
    {
        // 切换为 60ms 重复间隔
        if (_longPressTimer is null) return;
        _longPressTimer.Stop();
        _longPressTimer.Interval = TimeSpan.FromMilliseconds(60d);
        _longPressTimer.Tick -= OnLongPressStart;
        _longPressTimer.Tick += OnLongPressRepeat;
        _longPressTimer.Start();

        FireLongPressOnce();
    }

    private void OnLongPressRepeat(object? sender, EventArgs e)
    {
        FireLongPressOnce();
    }

    private void FireLongPressOnce()
    {
        _longPressRepeatCount++;
        var dir = _longPressDirection;
        var delta = dir == StepperDirection.Up ? +Step : -Step;
        if (dir == StepperDirection.Up && IsAtMax)
        {
            RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this));
            StopLongPressTimer();
            return;
        }
        if (dir == StepperDirection.Down && IsAtMin)
        {
            RaiseEvent(new RoutedEventArgs(MinReachedEvent, this));
            StopLongPressTimer();
            return;
        }
        ApplyStepWithBoundary(delta, ValueChangeSource.StepperButton, isLongPress: true);
        RaiseEvent(new StepperClickEventArgs(StepperClickEvent, this, dir, isLongPress: true, repeatCount: _longPressRepeatCount));
    }

    private void StopLongPressTimer()
    {
        if (_longPressTimer is null) return;
        _longPressTimer.Stop();
        _longPressTimer = null;
    }

    #endregion

    #region 验证管道 — Parser → Clamp → Precision → Formatter

    /// <summary>解析字符串为 <c>double?</c>。返回 <c>false</c> 表示失败。</summary>
    public bool TryParse(string text, out double value)
    {
        value = 0d;
        if (string.IsNullOrWhiteSpace(text)) return false;

        // 自定义 Parser 优先
        if (Parser is not null)
        {
            var custom = Parser(text);
            if (custom is double d) { value = d; return true; }
            return false;
        }

        // 默认：移除空白，使用 InvariantCulture 解析
        var trimmed = text.Trim();
        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
        {
            value = parsed;
            return true;
        }
        return false;
    }

    /// <summary>夹紧到 <see cref="Min"/> / <see cref="Max"/> 范围内。</summary>
    public double ClampValue(double v)
    {
        var lo = Min ?? double.NegativeInfinity;
        var hi = Max ?? double.PositiveInfinity;
        if (lo > hi)
        {
            // 异常配置：Min > Max → 仅控制台警告（避免异常吞掉用户输入）
            Console.WriteLine($"[AvNumberInput] Min ({lo}) > Max ({hi}) —— 跳过夹紧");
            return v;
        }
        return Math.Clamp(v, lo, hi);
    }

    /// <summary>按 <see cref="Precision"/> 四舍五入。-1 = 不动。</summary>
    public double RoundToPrecision(double v)
    {
        if (Precision < 0) return v;
        return Math.Round(v, Precision, MidpointRounding.AwayFromZero);
    }

    /// <summary>格式化为展示字符串（用户可见）。</summary>
    public string FormatValue(double v)
    {
        if (Formatter is not null) return Formatter(v);
        var rounded = RoundToPrecision(v);
        var fmt = GetFormatString();
        return rounded.ToString(fmt, CultureInfo.InvariantCulture);
    }

    /// <summary>从 <see cref="Precision"/> 派生 .NET 格式串。</summary>
    public string GetFormatString()
    {
        return Precision switch
        {
            -1 => "G",
            0 => "F0",
            var n => $"F{n}"
        };
    }

    /// <summary>尝试提交当前 AvTextBox 文本为 <see cref="Value"/>。失败时回退到 <see cref="CommittedValue"/>。</summary>
    public bool TryCommitValue(ValueChangeSource source)
    {
        if (_partTextBox is null) return false;
        var text = _partTextBox.Text ?? string.Empty;
        var oldValue = Value;

        if (!TryParse(text, out var parsed))
        {
            // 解析失败：恢复文本 → CommittedValue
            _partTextBox.Text = FormatValue(CommittedValue);
            SetCurrentValue(ValueProperty, CommittedValue);
            SetCurrentValue(HasErrorProperty, true);
            if (string.IsNullOrEmpty(ErrorMessage))
                SetCurrentValue(ErrorMessageProperty, "无法解析为数字");
            // 触发 ValueChanged(Source=ParserError)
            RaiseEvent(new ValueChangedEventArgs(
                ValueChangedEvent, this, oldValue, CommittedValue,
                ValueChangeSource.ParserError, isUserInitiated: true));
            return false;
        }

        var clamped = ClampValue(parsed);
        var rounded = RoundToPrecision(clamped);
        var newValue = rounded;

        if (Math.Abs(newValue - oldValue) > double.Epsilon)
        {
            SetCurrentValue(ValueProperty, newValue);
        }
        // 重新格式化显示（可能与用户原始输入不同，如 "1.236" → "1.24"）
        _partTextBox.Text = FormatValue(newValue);

        // 成功提交
        _committedValue = newValue;
        _committedValueCache = newValue;
        RaisePropertyChanged(CommittedValueProperty, oldValue, newValue);
        SetCurrentValue(HasErrorProperty, false);

        RaiseEvent(new ValueChangedEventArgs(
            ValueChangedEvent, this, oldValue, newValue, source, isUserInitiated: source != ValueChangeSource.Unknown));
        RaiseEvent(new ValueChangedEventArgs(
            ValueCommittedEvent, this, oldValue, newValue, source, isUserInitiated: source != ValueChangeSource.Unknown));
        return true;
    }

    /// <summary>按 delta 增减 + 触界检测 + 派发 Source=指定源的 ValueChanged。</summary>
    private void ApplyStepWithBoundary(double delta, ValueChangeSource source, bool isLongPress = false)
    {
        var oldValue = Value;
        var newValue = ClampValue(RoundToPrecision(oldValue + delta));

        if (Math.Abs(newValue - oldValue) < double.Epsilon)
        {
            // 触界：仅派发 Reached 事件
            if (delta > 0 && Max is double mx && Math.Abs(oldValue - mx) < double.Epsilon)
                RaiseEvent(new RoutedEventArgs(MaxReachedEvent, this));
            if (delta < 0 && Min is double mn && Math.Abs(oldValue - mn) < double.Epsilon)
                RaiseEvent(new RoutedEventArgs(MinReachedEvent, this));
            return;
        }

        SetCurrentValue(ValueProperty, newValue);
        if (_partTextBox is not null) _partTextBox.Text = FormatValue(newValue);

        RaiseEvent(new ValueChangedEventArgs(
            ValueChangedEvent, this, oldValue, newValue, source, isUserInitiated: source != ValueChangeSource.Unknown));
    }

    #endregion
}
