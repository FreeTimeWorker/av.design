using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace Av.Select;

/// <summary>
/// Select 下拉项容器——承载下拉项内容（默认 SelectItem / 用户 ItemTemplate / 多选补复选框组合），
/// 以伪类统一暴露选中与键盘高亮状态，视觉全部由样式驱动，取代早期"裸 Border + 代码刷背景"方案。
/// <para>
/// 伪类契约：:pointerover（系统自动）/ :selected（选中）/ :highlighted（键盘导航焦点项）。
/// 组件内置样式仅对 <c>custom</c> 类容器兜底绘制 hover 中性底与选中淡主题底；默认 SelectItem 内容
/// （选中自绘 accent 文字 + 勾）与模板内自含状态表达（CheckBox/SelectItem）的项不加该类，由内容自绘。
/// 应用/页面级样式可直接命中 SelectItemContainer 的 :selected / :highlighted / :pointerover 覆盖选中视觉。
/// </para>
/// </summary>
public class SelectItemContainer : ContentControl
{
    /// <summary>是否选中（与 Select 选中状态同步）→ :selected 伪类。</summary>
    public static readonly StyledProperty<bool> IsSelectedProperty =
        AvaloniaProperty.Register<SelectItemContainer, bool>(nameof(IsSelected));

    /// <summary>获取或设置是否处于选中状态，并同步 <c>:selected</c> 伪类。</summary>
    public bool IsSelected
    {
        get => GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }

    /// <summary>是否键盘导航高亮（焦点项）→ :highlighted 伪类（视觉由 Select 键盘导航代码托管）。</summary>
    public static readonly StyledProperty<bool> IsHighlightedProperty =
        AvaloniaProperty.Register<SelectItemContainer, bool>(nameof(IsHighlighted));

    /// <summary>获取或设置是否处于键盘导航高亮状态，并同步 <c>:highlighted</c> 伪类。</summary>
    public bool IsHighlighted
    {
        get => GetValue(IsHighlightedProperty);
        set => SetValue(IsHighlightedProperty, value);
    }

    static SelectItemContainer()
    {
        IsSelectedProperty.Changed.AddClassHandler<SelectItemContainer>((o, _) => o.UpdateStatePseudoClasses());
        IsHighlightedProperty.Changed.AddClassHandler<SelectItemContainer>((o, _) => o.UpdateStatePseudoClasses());
    }

    private void UpdateStatePseudoClasses()
    {
        PseudoClasses.Set(":selected", IsSelected);
        PseudoClasses.Set(":highlighted", IsHighlighted);
    }
}
