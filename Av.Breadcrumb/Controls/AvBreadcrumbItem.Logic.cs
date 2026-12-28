using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Av.Breadcrumb.Events;
using PathShape = Avalonia.Controls.Shapes.Path;

namespace Av.Breadcrumb.Controls;

public partial class AvBreadcrumbItem
{
    #region PART

    private ContentPresenter? _partContentPresenter;
    private ContentControl? _partIcon;
    private PathShape? _partIconPath;
    private ContentControl? _partSeparator;

    /// <inheritdoc/>
    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        base.OnApplyTemplate(e);

        _partContentPresenter = e.NameScope.Find<ContentPresenter>(BreadcrumbItemParts.ContentPresenter);
        _partIcon = e.NameScope.Find<ContentControl>(BreadcrumbItemParts.Icon);
        _partIconPath = e.NameScope.Find<PathShape>(BreadcrumbItemParts.IconPath);
        _partSeparator = e.NameScope.Find<ContentControl>(BreadcrumbItemParts.Separator);

        // 图标不单独播报（§12）
        if (_partIcon is not null)
        {
            AutomationProperties.SetAccessibilityView(_partIcon, AccessibilityView.Raw);
        }

        if (_partIconPath is not null)
        {
            AutomationProperties.SetAccessibilityView(_partIconPath, AccessibilityView.Raw);
        }

        ApplyTemplateValues();
    }

    #endregion

    #region 模板内容应用（§8.4：代码只负责初始可见性与内容，其余视觉由 States 伪类覆盖）

    /// <summary>
    /// 按 <c>Text / Content / Icon / Separator / IsLast / IsEllipsis</c> 同步模板各 PART 的内容与可见性。
    /// <para>Icon 分派：<see cref="Geometry"/> 走 <c>PART_IconPath</c>（Stretch 铺满图标槽），
    /// 其余内容（文本字形 / 位图 / 自定义对象 + 模板）走 <c>PART_Icon</c>（ContentControl）。</para>
    /// </summary>
    private void ApplyTemplateValues()
    {
        if (_partContentPresenter is not null)
        {
            // 显示优先级：Content（显式设置时优先）→ Text
            _partContentPresenter.Content = Content ?? Text;
        }

        var icon = Icon;
        var geometry = icon as Geometry;

        if (_partIcon is not null)
        {
            _partIcon.Content = geometry is null ? icon : null;
            _partIcon.IsVisible = icon is not null && geometry is null;
        }

        if (_partIconPath is not null)
        {
            _partIconPath.Data = geometry;
            _partIconPath.IsVisible = geometry is not null;
        }

        if (_partSeparator is not null)
        {
            _partSeparator.Content = Separator;
            _partSeparator.ContentTemplate = SeparatorTemplate;
            _partSeparator.IsVisible = !IsLast && !IsEllipsis;
        }
    }

    #endregion

    #region 状态维护（可点击性 / 伪类 / 焦点 / 无障碍）

    /// <summary>
    /// 可点击性最终判定（§5.4 + §5.3 配置错误兜底）：
    /// 全局开关开启、非禁用、非当前页、非最后一项（或允许最后一项为链接）、
    /// 且 CommandPath 未配置错误。省略号项不参与 <c>ItemClicked</c>。
    /// </summary>
    internal bool CanBeClicked() =>
        !IsEllipsis && ParentIsClickable && !IsDisabled && !IsCurrent &&
        (!IsLast || ParentLastItemIsLink) && !SourceCommandBroken;

    /// <summary>
    /// 刷新伪类 / 焦点可达性 / 无障碍角色，并同步模板内容。
    /// 在容器准备、注入上下文变化、属性变化时调用。
    /// </summary>
    internal void UpdateItemState()
    {
        var clickable = CanBeClicked();

        PseudoClasses.Set(":current", IsCurrent);
        PseudoClasses.Set(":link", clickable);
        PseudoClasses.Set(":last", IsLast);
        PseudoClasses.Set(":ellipsis", IsEllipsis);

        // 焦点可达性（§11.2）：可点击项 / 省略号项可聚焦；IsClickable=false（全局）时全部不可聚焦
        Focusable = ParentIsClickable && (IsEllipsis || clickable);

        // 禁用：同步 IsEnabled 触发 Avalonia 内置 :disabled（不可点击 / 不可聚焦 / 淡化样式）
        IsEnabled = !IsDisabled;

        // 无障碍（§12）：名称 = 数据项文本；角色按状态区分
        if (IsEllipsis)
        {
            AutomationProperties.SetName(this, "展开全部路径");
            AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Button);
            AutomationProperties.SetItemStatus(this, null);
        }
        else
        {
            AutomationProperties.SetName(this, Text ?? Content?.ToString());
            if (clickable)
            {
                AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Hyperlink);
                AutomationProperties.SetItemStatus(this, null);
            }
            else
            {
                AutomationProperties.SetControlTypeOverride(this, AutomationControlType.Text);
                AutomationProperties.SetItemStatus(this, IsDisabled ? "已禁用" : (IsCurrent ? "current" : null));
            }
        }

        ApplyTemplateValues();
    }

    #endregion

    #region 输入（鼠标点击 / Enter / Space）

    private bool _isPointerDown;

    /// <inheritdoc/>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            _isPointerDown = true;
            e.Pointer.Capture(this);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (_isPointerDown
            && e.GetCurrentPoint(this).Properties.PointerUpdateKind == PointerUpdateKind.LeftButtonReleased)
        {
            _isPointerDown = false;

            // 命中判定不能用 IsPointerOver：按下捕获后 Avalonia 会把该项 IsPointerOver 置 False
            // 直到下一次命中测试（释放事件处理时仍为 False），导致正常点击永不触发。
            // 改为「释放位置仍在项边界内」判定，语义等价且与捕获/命中测试解耦。
            var pos = e.GetCurrentPoint(this).Position;
            if (pos.X >= 0 && pos.Y >= 0 && pos.X <= Bounds.Width && pos.Y <= Bounds.Height)
            {
                InvokeClick();
                e.Handled = true;
            }
        }

        if (e.Pointer.Captured == this)
        {
            e.Pointer.Capture(null);
        }
    }

    /// <inheritdoc/>
    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _isPointerDown = false;
    }

    /// <inheritdoc/>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        // §11.1：Enter / Space 触发（重写 OnKeyDown 处理，非依赖默认 Button 行为）
        if (e.Key == Key.Enter || e.Key == Key.Space)
        {
            InvokeClick();
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    /// <summary>
    /// 触发点击：省略号项 → <see cref="EllipsisClicked"/>；普通可点击项 → 先执行命令，再冒泡 <see cref="ItemClicked"/>（§4 顺序约定）。
    /// </summary>
    private void InvokeClick()
    {
        if (IsEllipsis)
        {
            if (!ParentIsClickable) return; // 全局禁用时省略号也不可点
            RaiseEvent(new RoutedEventArgs(EllipsisClickedEvent, this));
            return;
        }

        if (!CanBeClicked()) return;

        // 先执行命令（CanExecute 通过才执行；绑定失败静默），再冒泡 ItemClicked
        if (Command is { } cmd && cmd.CanExecute(CommandParameter))
        {
            cmd.Execute(CommandParameter);
        }

        RaiseEvent(new BreadcrumbItemClickedEventArgs(ItemClickedEvent, this, SourceItem, SourceIndex));
    }

    #endregion
}
