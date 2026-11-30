using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Threading;
using Av.Card.Controls;

namespace Av.Card.Tests;

/// <summary>
/// AvCard 无头测试宿主。
/// <para>测试项目不加载 Av.Card 主题（App.axaml 保持 FluentTheme），以代码构建最小 ControlTemplate
/// （PART_Header / PART_HeaderClickArea / PART_Content / PART_ContentPresenter），
/// 挂到 Window 并完成布局，使 OnApplyTemplate 生效（头部焦点、点击区、读屏隐藏等可测）。
/// 折叠动画在 MotionScale=1 时异步推进，测试只断言状态与事件；瞬时路径用 MotionScale=0 注入。</para>
/// </summary>
internal static class CardTestHost
{
    /// <summary>模板内已命名的 PART 引用（模板构建时填充）。</summary>
    public sealed class Parts
    {
        public Border Header = null!;
        public Border HeaderClickArea = null!;
        public Border Content = null!;
        public ContentPresenter ContentPresenter = null!;
    }

    /// <summary>构建最小模板并捕获 PART 引用。</summary>
    public static FuncControlTemplate<AvCard> BuildTemplate(Parts parts)
    {
        return new FuncControlTemplate<AvCard>((card, scope) =>
        {
            var header = new Border { Name = CardParts.Header };
            var clickArea = new Border { Name = CardParts.HeaderClickArea };
            var content = new Border { Name = CardParts.Content };
            var contentPresenter = new ContentPresenter { Name = CardParts.ContentPresenter };
            content.Child = contentPresenter;

            var root = new Grid();
            root.Children.Add(header);
            root.Children.Add(clickArea);
            root.Children.Add(content);

            scope.Register(CardParts.Header, header);
            scope.Register(CardParts.HeaderClickArea, clickArea);
            scope.Register(CardParts.Content, content);
            scope.Register(CardParts.ContentPresenter, contentPresenter);

            parts.Header = header;
            parts.HeaderClickArea = clickArea;
            parts.Content = content;
            parts.ContentPresenter = contentPresenter;
            return root;
        });
    }

    /// <summary>创建已挂载布局的 AvCard（模板已应用）。</summary>
    public static (AvCard Card, Window Window, Parts Parts) Host(Action<AvCard>? configure = null)
    {
        var parts = new Parts();
        var card = new AvCard { Template = BuildTemplate(parts) };
        configure?.Invoke(card);

        var window = new Window { Content = card, Width = 500, Height = 400 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (card, window, parts);
    }

    /// <summary>向头部（PART_Header）抛键盘事件（触发 OnHeaderKeyDown）。</summary>
    public static void RaiseHeaderKey(Border header, Key key)
    {
        header.RaiseEvent(new KeyEventArgs
        {
            RoutedEvent = InputElement.KeyDownEvent,
            Key = key,
        });
        Dispatcher.UIThread.RunJobs();
    }
}
