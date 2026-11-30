using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Av.Tabs.Controls;
using Av.Tabs.Events;

namespace AvGallery.Views.TabsDemo;

/// <summary>
/// TabsDemo 视图代码后台：负责把组件路由事件（TabClosed / AddRequested / SelectionChanged）
/// 转发到 ViewModel 记录日志，展示事件时序。
/// </summary>
public partial class TabsDemoView : UserControl
{
    private bool _wired;

    public TabsDemoView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_wired || DataContext is not TabsDemoViewModel vm) return;
        _wired = true;

        // 区 5：可关闭标签 —— TabClosed（可取消）与 SelectionChanged（相邻选中）日志
        tabsClosable.TabClosed += (_, args) =>
        {
            var header = args.Tab?.Header?.ToString() ?? string.Empty;
            vm.LogClose($"TabClosed：关闭「{header}」（Index={args.Index}）");
        };
        tabsClosable.SelectionChanged += (_, args) =>
        {
            var added = args.AddedItems.Cast<object?>().FirstOrDefault()?.ToString() ?? "（无）";
            vm.LogClose($"SelectionChanged：选中「{added}」");
        };

        // 区 6：添加按钮 —— AddRequested 由业务侧追加标签
        tabsAddable.AddRequested += (_, _) => vm.AddTab();

        // 区 7：延迟加载 —— 记录切换时机
        tabsLazy.SelectionChanged += (_, args) =>
        {
            var added = args.AddedItems.Cast<object?>().FirstOrDefault()?.ToString() ?? "（无）";
            vm.LogLazy($"首次选中「{added}」→ 内容在此刻实例化（再次切回不重建）");
        };
    }
}
