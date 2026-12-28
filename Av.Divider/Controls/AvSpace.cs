using System;
using System.Collections.Specialized;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Av.Space.Enums;

namespace Av.Space.Controls;

/// <summary>
/// AvSpace：间距布局组件，继承自 <see cref="ItemsControl"/>，命名空间 Av.Space.Controls。
/// <para>为多个子元素提供统一间距（<see cref="Size"/> 四档）、可选换行（<see cref="Wrap"/>）
/// 与元素间分隔符（<see cref="Split"/>）。继承 ItemsControl 的 <c>ItemsSource</c> / <c>ItemTemplate</c>
/// 双数据入口（文档 §2.3），条目由自定义容器 <see cref="SpaceItemContainer"/> 承载（§6.2），
/// 面板为 <see cref="AvSpacePanel"/>（§6.3）。参考 Ant Design Space 与 Element Plus Space。</para>
/// </summary>
public class AvSpace : ItemsControl
{
    /// <summary>模板引用的分隔符间距令牌（double，默认 8）。</summary>
    internal const string SplitGapKey = "Av.Double.Space.Split.Gap";

    #region Styled Properties（文档 §2.1，4 个）

    /// <summary>子元素间距档位：XS / SM / MD / LG，映射间距 4 / 8 / 16 / 24。驱动 :size-* 伪类；面板 Spacing 由 States.axaml 按伪类绑定对应令牌。</summary>
    public static readonly StyledProperty<SpaceSize> SizeProperty =
        AvaloniaProperty.Register<AvSpace, SpaceSize>(nameof(Size), SpaceSize.MD);

    /// <summary>排列方向：Horizontal（水平，默认）/ Vertical（垂直）。驱动 :direction-* 伪类，同时由代码注入面板与各容器方向。</summary>
    public static readonly StyledProperty<SpaceDirection> DirectionProperty =
        AvaloniaProperty.Register<AvSpace, SpaceDirection>(nameof(Direction), SpaceDirection.Horizontal);

    /// <summary>是否换行。true → 面板 Wrap = true，容器宽度不足时子元素自动换行；false → 单行/单列排列。驱动 :wrap 伪类。</summary>
    public static readonly StyledProperty<bool> WrapProperty =
        AvaloniaProperty.Register<AvSpace, bool>(nameof(Wrap), false);

    /// <summary>元素之间的分隔符内容（如 "|"、图标、任意对象）。null → 不用分隔符；非 null 时每个非最后容器的 PART_Split 可见。</summary>
    public static readonly StyledProperty<object?> SplitProperty =
        AvaloniaProperty.Register<AvSpace, object?>(nameof(Split));

    #endregion

    #region Static Ctor

    static AvSpace()
    {
        SizeProperty.Changed.AddClassHandler<AvSpace>((o, _) => o.OnSizeChanged());
        DirectionProperty.Changed.AddClassHandler<AvSpace>((o, _) => o.OnDirectionChanged());
        WrapProperty.Changed.AddClassHandler<AvSpace>((o, _) => o.OnWrapChanged());
        SplitProperty.Changed.AddClassHandler<AvSpace>((o, _) => o.OnSplitChanged());
        ItemTemplateProperty.Changed.AddClassHandler<AvSpace>((o, _) => o.OnItemTemplateChanged());
    }

    #endregion

    #region Ctor

    /// <summary>
    /// 初始化 <see cref="AvSpace"/> 实例：订阅条目集合变化以刷新容器状态，并刷新伪类。
    /// </summary>
    public AvSpace()
    {
        // 条目集合变化（声明式子元素 / ItemsSource 均汇总于此）→ 刷新各容器的 IsLastItem 与分隔符可见性（文档 §6.2）
        Items.CollectionChanged += OnItemsCollectionChanged;

        UpdatePseudoClasses();
    }

    #endregion

    #region 属性访问器

    /// <summary>
    /// 子元素间距档位，映射为 4/8/16/24 像素。
    /// </summary>
    public SpaceSize Size
    {
        get => GetValue(SizeProperty);
        set => SetValue(SizeProperty, value);
    }

    /// <summary>
    /// 排列方向：水平或垂直。
    /// </summary>
    public SpaceDirection Direction
    {
        get => GetValue(DirectionProperty);
        set => SetValue(DirectionProperty, value);
    }

    /// <summary>
    /// 是否允许子元素在主轴空间不足时换行。
    /// </summary>
    public bool Wrap
    {
        get => GetValue(WrapProperty);
        set => SetValue(WrapProperty, value);
    }

    /// <summary>
    /// 元素之间的分隔符内容；为 <c>null</c> 时不显示分隔符。
    /// </summary>
    public object? Split
    {
        get => GetValue(SplitProperty);
        set => SetValue(SplitProperty, value);
    }

    #endregion

    #region 容器生成与 Split 注入（文档 §6.2，Avalonia 12 签名）

    /// <summary>
    /// 所有子元素（含 Control 实例）都包装为 SpaceItemContainer。
    /// Avalonia 12 默认 NeedsContainer&lt;Control&gt;：item 是 Control 时直接作自身容器，
    /// CreateContainerForItemOverride 不被调用，Split/IsLastItem/间距注入对其失效（§6.2）。
    /// </summary>
    protected override bool NeedsContainerOverride(object? item, int index, out object? recycleKey)
    {
        recycleKey = null;
        return true;
    }

    /// <summary>创建自定义容器 SpaceItemContainer，注入容器内部方向与分隔符间距（Av.Double.Space.Split.Gap）。</summary>
    protected override Control CreateContainerForItemOverride(object? item, int index, object? recycleKey)
    {
        return new SpaceItemContainer
        {
            Orientation = Direction == SpaceDirection.Vertical ? Orientation.Vertical : Orientation.Horizontal,
            Spacing = SplitGapValue,
        };
    }

    /// <summary>注入内容（含 ItemTemplate）、分隔符内容，并按当前位置刷新 IsLastItem 与分隔符可见性。</summary>
    protected override void PrepareContainerForItemOverride(Control container, object? item, int index)
    {
        base.PrepareContainerForItemOverride(container, item, index);

        if (container is SpaceItemContainer c)
        {
            c.SetContent(item, ItemTemplate);
            c.SetSplit(Split);
            RefreshContainer(c);
        }
    }

    /// <summary>容器就绪后整体刷新（集合增删时末尾容器的 IsLastItem 需联动修正），并补注面板参数。</summary>
    protected override void ContainerForItemPreparedOverride(Control container, object? item, int index)
    {
        base.ContainerForItemPreparedOverride(container, item, index);
        RefreshAllContainers();
        ApplyPanelParameters();
    }

    /// <summary>条目集合变化（增/删/重置）→ 刷新全部容器状态（文档 §6.2：容器重建仅由基类机制处理，此处只做状态刷新）。</summary>
    private void OnItemsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        RefreshAllContainers();
        ApplyPanelParameters();
    }

    #endregion

    #region 属性联动（文档 §2.2）

    /// <summary>Size 变化：仅刷新 :size-* 伪类（面板 Spacing 由 States.axaml 选择器驱动，无需代码）。</summary>
    private void OnSizeChanged()
    {
        UpdatePseudoClasses();
    }

    /// <summary>Direction 变化：刷新 :direction-* 伪类 + 注入面板方向 + 更新已生成容器的排列方向。</summary>
    private void OnDirectionChanged()
    {
        UpdatePseudoClasses();
        ApplyPanelParameters();
        ApplyDirectionToContainers();
    }

    /// <summary>Wrap 变化：刷新 :wrap 伪类 + 注入面板换行（面板重排，无需重建容器）。</summary>
    private void OnWrapChanged()
    {
        UpdatePseudoClasses();
        ApplyPanelParameters();
    }

    /// <summary>Split 变化：刷新 :has-split 伪类 + 为所有已生成容器刷新分隔符内容与可见性（不重建容器）。</summary>
    private void OnSplitChanged()
    {
        UpdatePseudoClasses();
        foreach (var c in EnumerateContainers())
        {
            c.SetSplit(Split);
            RefreshContainer(c);
        }
    }

    /// <summary>ItemTemplate 变化：为所有已生成容器更新内容模板。</summary>
    private void OnItemTemplateChanged()
    {
        foreach (var c in EnumerateContainers())
        {
            c.SetContentTemplate(ItemTemplate);
        }
    }

    #endregion

    #region 容器状态刷新

    /// <summary>按容器当前索引刷新 IsLastItem 与分隔符可见性（Split != null 且非最后一项时可见）。</summary>
    private void RefreshContainer(SpaceItemContainer c)
    {
        int index = IndexFromContainer(c);
        c.IsLastItem = index == Items.Count - 1;
        c.UpdateSplitVisibility(Split != null && !c.IsLastItem);
    }

    /// <summary>刷新全部已生成容器（条目结构变化 / 容器就绪时调用）。</summary>
    private void RefreshAllContainers()
    {
        foreach (var c in EnumerateContainers())
        {
            RefreshContainer(c);
        }
    }

    /// <summary>枚举面板中已生成的容器（面板可能尚未创建，安全跳过）。</summary>
    private System.Collections.Generic.IEnumerable<SpaceItemContainer> EnumerateContainers()
    {
        if (ItemsPanelRoot is { } panel)
        {
            foreach (var child in panel.Children)
            {
                if (child is SpaceItemContainer c)
                {
                    yield return c;
                }
            }
        }
    }

    /// <summary>将 Direction 注入面板（Spacing 由 :size-* 样式 Setter 绑定令牌，不经代码，文档 §6.3）。</summary>
    private void ApplyPanelParameters()
    {
        if (ItemsPanelRoot is AvSpacePanel panel)
        {
            panel.Direction = Direction;
            panel.Wrap = Wrap;
        }
    }

    /// <summary>将 Direction 注入已生成容器（容器内部 content + split 的排列方向跟随，文档 §2.2）。</summary>
    private void ApplyDirectionToContainers()
    {
        var orientation = Direction == SpaceDirection.Vertical ? Orientation.Vertical : Orientation.Horizontal;
        foreach (var c in EnumerateContainers())
        {
            c.Orientation = orientation;
        }
    }

    /// <summary>分隔符间距（Av.Double.Space.Split.Gap，解析失败回退 8）。</summary>
    private double SplitGapValue
    {
        get
        {
            if (ResourceNodeExtensions.TryFindResource(this, SplitGapKey, out var value)
                && value is double d && d >= 0)
            {
                return d;
            }
            return 8;
        }
    }

    #endregion

    #region Pseudo Classes（文档 §7.1，8 个）

    private void UpdatePseudoClasses()
    {
        PseudoClasses.Set(":direction-horizontal", Direction == SpaceDirection.Horizontal);
        PseudoClasses.Set(":direction-vertical", Direction == SpaceDirection.Vertical);
        PseudoClasses.Set(":size-xs", Size == SpaceSize.XS);
        PseudoClasses.Set(":size-sm", Size == SpaceSize.SM);
        PseudoClasses.Set(":size-md", Size == SpaceSize.MD);
        PseudoClasses.Set(":size-lg", Size == SpaceSize.LG);
        PseudoClasses.Set(":wrap", Wrap);
        PseudoClasses.Set(":has-split", Split != null);
    }

    #endregion
}
