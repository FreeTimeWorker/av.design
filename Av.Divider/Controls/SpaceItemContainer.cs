using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Markup.Xaml.MarkupExtensions;

namespace Av.Space.Controls;

/// <summary>
/// SpaceItemContainer：AvSpace 的条目容器（文档 §6.2），继承 <see cref="StackPanel"/>。
/// <para>两个子元素：PART_Content（ContentPresenter，承载业务内容）+ PART_Split（Border > ContentPresenter，
/// 承载分隔符）。容器自身 Spacing = Av.Double.Space.Split.Gap（内容 ↔ 分隔符间距）。
/// 分隔符可见性规则 <c>Split != null 且非最后一项</c> 为逐容器代码逻辑（IsLastItem 是每个容器独立的实例状态）。</para>
/// </summary>
public class SpaceItemContainer : StackPanel
{
    private ContentPresenter? _content;
    private Border? _split;
    private ContentPresenter? _splitContent;

    /// <summary>是否为最后一项（由 AvSpace 按容器索引维护，文档 §6.2）。</summary>
    public bool IsLastItem { get; set; }

    /// <summary>
    /// 初始化 <see cref="SpaceItemContainer"/> 实例，创建内容与分隔符两个承载部件。
    /// </summary>
    public SpaceItemContainer()
    {
        // 子项 0：PART_Content —— 业务内容承载
        _content = new ContentPresenter { Name = SpaceItemContainerParts.Content };
        Children.Add(_content);

        // 子项 1：PART_Split —— 分隔符承载（Border > ContentPresenter）
        // 前景色直接绑定令牌 Av.Brush.Space.Split.TextFg（文档 §5.1）；
        // 说明：Avalonia 12 中 /template/ 选择器无法跨越条目容器到达 PART_Split（其 TemplatedParent 为空），
        // 故 :has-split 伪类仅作挂钩，前景色改为代码侧 DynamicResource 绑定，令牌语义与文档一致。
        _splitContent = new ContentPresenter();
        _splitContent.Bind(ContentPresenter.ForegroundProperty,
            new DynamicResourceExtension { ResourceKey = "Av.Brush.Space.Split.TextFg" });
        _split = new Border
        {
            Name = SpaceItemContainerParts.Split,
            Child = _splitContent,
            IsVisible = false, // 默认隐藏，可见性由 AvSpace 逐容器控制（文档 §6.2）
        };
        // 文档 §11.3：分隔符为装饰性内容，读屏跳过
        AutomationProperties.SetAccessibilityView(_split, AccessibilityView.Raw);
        Children.Add(_split);
    }

    /// <summary>注入业务内容与数据模板（由 AvSpace 在 PrepareContainerForItemOverride 时调用）。</summary>
    public void SetContent(object? item, IDataTemplate? itemTemplate)
    {
        if (_content is null) return;
        _content.Content = item;
        _content.ContentTemplate = itemTemplate;
    }

    /// <summary>仅更新内容模板（ItemTemplate 变化时由 AvSpace 调用）。</summary>
    public void SetContentTemplate(IDataTemplate? itemTemplate)
    {
        if (_content is not null)
        {
            _content.ContentTemplate = itemTemplate;
        }
    }

    /// <summary>注入分隔符内容（Split 变化 / 容器准备时由 AvSpace 调用）。</summary>
    public void SetSplit(object? split)
    {
        if (_splitContent is not null)
        {
            _splitContent.Content = split;
        }
    }

    /// <summary>更新分隔符可见性（Split != null 且非最后一项时可见，文档 §6.2）。</summary>
    public void UpdateSplitVisibility(bool visible)
    {
        if (_split is not null)
        {
            _split.IsVisible = visible;
        }
    }
}
