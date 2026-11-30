using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Av.NavMenu.Models;

/// <summary>
/// IHierarchicalMenuItem 的可绑定默认实现（手写 INotifyPropertyChanged，
/// 组件库本体不依赖 CommunityToolkit.Mvvm，见计划 §2.4）。
/// </summary>
public class NavMenuItem : IHierarchicalMenuItem, INotifyPropertyChanged
{
    private string _key;
    private string? _title;
    private object? _icon;
    private ObservableCollection<IHierarchicalMenuItem>? _children;
    private bool _isDisabled;
    private bool _isVisible = true;
    private System.Windows.Input.ICommand? _command;
    private object? _commandParameter;
    private object? _tag;

    /// <summary>默认构造（Key 必填）。</summary>
    public NavMenuItem(string key) => _key = key;

    /// <summary>便捷构造：Key + 标题。</summary>
    public NavMenuItem(string key, string? title) : this(key) => _title = title;

    /// <summary>便捷构造：Key + 标题 + 子级。</summary>
    public NavMenuItem(string key, string? title, IEnumerable<IHierarchicalMenuItem> children)
        : this(key, title) => _children = new ObservableCollection<IHierarchicalMenuItem>(children);

    /// <summary>
    /// 唯一标识（构造时必填，见 <see cref="NavMenuItem(string)"/>）：菜单内不可重复，参与"展开集合 OpenKeys"与"选中 SelectedKey"的匹配、
    /// Key→项控件映射以及扁平化的去重。运行时改动它会让既有 OpenKeys/SelectedKey 失去对应关系（不会自动迁移）。
    /// </summary>
    public string Key { get => _key; set => SetField(ref _key, value); }

    /// <summary>显示标题。null 或空串时不渲染标题文本（折叠态下标题恒不显示，只留图标）。</summary>
    public string? Title { get => _title; set => SetField(ref _title, value); }

    /// <summary>
    /// 图标数据，取值形态决定默认渲染方式：<see cref="Avalonia.Media.Geometry"/> → Path；string → 字体图标字形文本（不是图标名/IconKey）；
    /// <see cref="Avalonia.Media.IImage"/> → Image；其他类型不渲染图标。也可改用 <c>AvNavMenu.IconTemplate</c> 完全接管渲染。
    /// </summary>
    public object? Icon { get => _icon; set => SetField(ref _icon, value); }

    /// <summary>是否禁用。默认 false；为 true 时用户点击/键盘确认都不生效（指针按下直接返回、键盘导航跳过该项、不执行命令），视觉上按 <c>:disabled</c> 置灰。注意它不拦程序化选中：把 <c>AvNavMenu.SelectedKey</c> 指向禁用项的 Key 仍会选中。</summary>
    public bool IsDisabled { get => _isDisabled; set => SetField(ref _isDisabled, value); }

    /// <summary>是否可见。默认 true；为 false 时该项及其整棵子树都不进入扁平列表、不渲染（<see cref="Av.NavMenu.Services.MenuFlattener"/> 遍历时直接跳过该节点）。</summary>
    public bool IsVisible { get => _isVisible; set => SetField(ref _isVisible, value); }

    /// <summary>
    /// 激活时执行的命令（点击或键盘确认）。null 时静默跳过（不抛异常）。执行前会用 <c>CanExecute</c> 校验，为 false 则不执行。
    /// 注意与父子菜单的交互：Inline 模式下点击"有子级的父项"只切换展开/折叠、**不执行命令**；Vertical 模式或折叠态下父项若带命令，
    /// 则在打开飞出面板的同时选中该项并执行命令（随即收起飞出链）。
    /// </summary>
    public System.Windows.Input.ICommand? Command { get => _command; set => SetField(ref _command, value); }

    /// <summary>命令参数；为 null 时以本项自身（<see cref="IHierarchicalMenuItem"/>）作为参数传给 <see cref="Command"/>。</summary>
    public object? CommandParameter { get => _commandParameter; set => SetField(ref _commandParameter, value); }

    /// <summary>任意附加数据（如路由字符串、ViewModel 引用）。组件不解释、不参与渲染/选中/命令逻辑，原样透传供调用方自取。</summary>
    public object? Tag { get => _tag; set => SetField(ref _tag, value); }

    /// <summary>子级集合（可写，运行时增删触发 UI 刷新）。</summary>
    public ObservableCollection<IHierarchicalMenuItem>? Children
    {
        get => _children;
        set => SetField(ref _children, value);
    }

    // 显式接口实现：C# 协变返回仅适用于类成员重写，接口实现需精确匹配返回类型。
    // 公开 API 保持文档规定的 ObservableCollection 可写集合，接口侧桥接到 IReadOnlyList。
    IReadOnlyList<IHierarchicalMenuItem>? IHierarchicalMenuItem.Children => Children;

    /// <summary>
    /// 属性变化通知：<see cref="Key"/>、<see cref="Title"/>、<see cref="Icon"/>、<see cref="IsDisabled"/>、<see cref="IsVisible"/>、
    /// <see cref="Command"/>、<see cref="CommandParameter"/>、<see cref="Tag"/>、<see cref="Children"/> 任一实际变化时触发（属性名由调用方成员名推导）。
    /// 值未变化（<c>EqualityComparer&lt;T&gt;.Default</c> 判定相等）时不触发；集合内部增删另由 <see cref="Children"/> 自身的
    /// ObservableCollection 通知向外传播，不会走本事件。
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetField<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
