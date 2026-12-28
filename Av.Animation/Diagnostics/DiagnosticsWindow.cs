using System;
using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia;
using Av.Animation.Core.Parser;
using Av.Animation.Runtime.Service;
using Avalonia.Layout;

namespace Av.Animation.Diagnostics;

/// <summary>
/// 动画诊断窗口（纯代码构建）：列出解析器问题与当前在播动画，并支持手动刷新与清空问题列表。
/// </summary>
public sealed class DiagnosticsWindow : Window, IDisposable
{
    private readonly ListBox _issuesList;
    private readonly ListBox _activeList;
    private readonly DispatcherTimer _timer;

    /// <summary>窗口展示的诊断问题集合（直接绑定内部 ListBox）。构造时与点 "Refresh" 时从 <c>AnimationBootstrap.Issues</c> 重新填充；
    /// 点 "Clear Issues" 只清空本集合，<b>不会</b>清除解析器里累计的问题清单。</summary>
    public ObservableCollection<ParseIssue> Issues { get; } = new();

    /// <summary>当前在播动画的文本快照（每 300ms 刷新），每项形如 <c>描述名 [种类] 进度 起值-&gt;止值 Cur:当前值</c>。
    /// 仅用于人眼诊断：没初始化或没有动画时为空集合。</summary>
    public ObservableCollection<string> Active { get; } = new();

    /// <summary>
    /// 初始化 <see cref="DiagnosticsWindow"/> 实例，构建界面、填充诊断数据并启动定时刷新。
    /// </summary>
    public DiagnosticsWindow()
    {
        Width = 640;
        Height = 480;
        Title = "Animation Diagnostics";

        var refreshBtn = new Button { Content = "Refresh", Margin = new Thickness(0,0,6,0) };
        refreshBtn.Click += (_,_) => Refresh();
        var clearBtn = new Button { Content = "Clear Issues" };
        clearBtn.Click += (_,_) => Issues.Clear();

        var buttons = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Margin = new Thickness(8,8,8,4) };
        buttons.Children.Add(refreshBtn);
        buttons.Children.Add(clearBtn);

        _issuesList = new ListBox { Margin = new Thickness(8,0,8,8), Height = 180 };
        _issuesList.ItemsSource = Issues;
        _activeList = new ListBox { Margin = new Thickness(8,0,8,8) };
        _activeList.ItemsSource = Active;

        var root = new StackPanel();
        root.Children.Add(buttons);
        root.Children.Add(new TextBlock { Text = "Parser Issues", FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(8,0,8,4) });
        root.Children.Add(_issuesList);
        root.Children.Add(new TextBlock { Text = "Active Animations", FontWeight = Avalonia.Media.FontWeight.Bold, Margin = new Thickness(8,8,8,4) });
        root.Children.Add(_activeList);
        Content = root;

        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(300), DispatcherPriority.Background, (_,_) => RefreshActive());
        _timer.Start();

        Refresh();
    }

    private void Refresh()
    {
        Issues.Clear();
        foreach (var i in AnimationBootstrap.Issues)
            Issues.Add(i);
        RefreshActive();
    }

    private void RefreshActive()
    {
        Active.Clear();
        if (AnimationBootstrap.Service is not IAnimationService svc) return;
        foreach (var a in svc.GetActive())
        {
            Active.Add($"{a.DescriptorName} [{a.Kind}] {a.Progress:P0} {a.From:F2}->{a.To:F2} Cur:{a.Current:F2}");
        }
    }

    /// <summary>停止 300ms 的自动刷新定时器。窗口关闭时必须调用，否则定时器会一直持有本窗口（表现为泄漏）。
    /// 不取消任何动画，也不清空 <see cref="Issues"/> / <see cref="Active"/>；重复调用是幂等的。</summary>
    public void Dispose()
    {
        _timer.Stop();
    }
}
