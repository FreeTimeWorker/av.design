using System;
using System.Threading.Tasks;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using Av.Alert.Enums;
using Path = Avalonia.Controls.Shapes.Path;

namespace Av.Alert.Controls;

/// <summary>
/// AvAlert 交互逻辑（§4 关闭契约 / §6 模板装配 / §7 伪类维护）。
/// </summary>
public partial class AvAlert
{
    private Border? _partRoot;
    private Path? _partIcon;
    private Button? _partCloseButton;

    /// <summary>
    /// 防重入标志（§4.3）：同一显示周期内 <c>Close()</c> 只触发一次 <c>Closed</c>；
    /// 外部将 IsVisible 置回 true 时复位（§4.4）。
    /// </summary>
    private bool _isClosed;

    #region OnApplyTemplate

    /// <summary>
    /// 应用控件模板：重新订阅关闭按钮点击，定位图标部件并刷新图标几何。
    /// </summary>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        // §6.4：仅 PART_CloseButton（订阅 Click）与 PART_Icon（写 Data）有逻辑依赖
        if (_partCloseButton is not null)
        {
            _partCloseButton.Click -= OnCloseButtonClick;
        }
        _partCloseButton = e.NameScope.Find<Button>(AlertParts.CloseButton);
        if (_partCloseButton is not null)
        {
            _partCloseButton.Click += OnCloseButtonClick;
            AutomationProperties.SetName(_partCloseButton, "关闭提示");
            AutomationProperties.SetHelpText(_partCloseButton, "关闭当前提示");
            _partCloseButton.Focusable = true;
            _partCloseButton.IsTabStop = true;
        }

        _partIcon = e.NameScope.Find<Path>(AlertParts.Icon);
        _partRoot = e.NameScope.Find<Border>(AlertParts.Root);

        RefreshIcon();
    }

    #endregion

    #region 关闭契约（§4）

    /// <summary>
    /// 关闭提示条：将 IsVisible 置为 false（内联空间塌陷，布局自然回收）并触发 <c>Closed</c>（Bubble）。
    /// <para>幂等：同一关闭周期内重复调用不重复触发 <c>Closed</c>；IsVisible == false 时直接返回。</para>
    /// <para>重新显示：外部将 IsVisible 置回 true 即恢复，防重入标志自动复位，之后再次调用可再次触发 <c>Closed</c>。</para>
    /// </summary>
    public void Close()
    {
        // §4.3 幂等：已隐藏（含外部隐藏）或本周期已关闭 → 直接返回
        if (!IsVisible || _isClosed)
        {
            return;
        }
        _isClosed = true;

        var root = _partRoot;
        if (root is not null && root.Opacity > 0.01)
        {
            // §6.1：OpacityTransition（Av.Duration.Alert.Closed）驱动淡出，结束后再置 IsVisible=false
            root.Opacity = 0;
            var fadeMs = GetClosedDuration();
            Dispatcher.UIThread.Post(async () =>
            {
                await Task.Delay(fadeMs);
                // 防竞态：淡出期间若被外部重新显示（_isClosed 已复位）则放弃本次关闭
                if (!_isClosed)
                {
                    return;
                }
                FinishClose();
            });
        }
        else
        {
            FinishClose();
        }
    }

    /// <summary>淡出结束后的收尾：隐藏自身 + 触发 Closed（Bubble）。</summary>
    private void FinishClose()
    {
        IsVisible = false;
        RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
    }

    /// <summary>读取 Av.Duration.Alert.Closed 令牌时长（毫秒）；解析失败时回退文档 §5.3 默认值 150。</summary>
    private int GetClosedDuration()
    {
        if (Avalonia.Controls.ResourceNodeExtensions.TryFindResource(this, "Av.Duration.Alert.Closed", out var value)
            && value is TimeSpan ts)
        {
            return (int)ts.TotalMilliseconds;
        }
        return 150;
    }

    /// <summary>关闭按钮点击 → Close()（§4 关闭途径汇总）。</summary>
    private void OnCloseButtonClick(object? sender, RoutedEventArgs e)
    {
        Close();
    }

    /// <summary>显隐变化：重新显示时复位防重入标志并恢复淡出后的不透明度（§4.4 / §6.1）。</summary>
    private void OnIsVisibleChanged(bool isVisible)
    {
        if (isVisible)
        {
            _isClosed = false;
            if (_partRoot is not null)
            {
                _partRoot.Opacity = 1;
            }
        }
    }

    #endregion

    #region 属性联动（§7.3）

    /// <summary>Type 变化 → 刷新互斥伪类 + PART_Icon.Data（几何常量表 §6.3）。</summary>
    private void OnTypeChanged()
    {
        UpdatePseudoClasses();
        RefreshIcon();
    }

    /// <summary>按当前 Type 写入 PART_Icon.Data（§6.3 语义不得变）。</summary>
    private void RefreshIcon()
    {
        if (_partIcon is null)
        {
            return;
        }

        _partIcon.Data = Type switch
        {
            AlertType.Success => AvAlertIcons.Success,
            AlertType.Warning => AvAlertIcons.Warning,
            AlertType.Error => AvAlertIcons.Error,
            _ => AvAlertIcons.Info,
        };
    }

    /// <summary>伪类维护（§7.1，8 个；类型伪类互斥，同一时刻仅一个为 true）。</summary>
    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":type-info", Type == AlertType.Info);
        PseudoClasses.Set(":type-success", Type == AlertType.Success);
        PseudoClasses.Set(":type-warning", Type == AlertType.Warning);
        PseudoClasses.Set(":type-error", Type == AlertType.Error);
        PseudoClasses.Set(":closable", Closable);
        PseudoClasses.Set(":has-title", Title != null);
        PseudoClasses.Set(":has-description", Description != null);
        PseudoClasses.Set(":has-action", Action != null);
        SyncAutomationLabels();
    }

    #endregion
}
