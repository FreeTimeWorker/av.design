using System.Collections.ObjectModel;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvGallery.Views.SpaceDemo;

/// <summary>
/// Space 演示用业务对象（区 8 ItemsSource 模式，§14）。
/// </summary>
public class SpaceAction
{
    public string? Name { get; set; }
    public string? Detail { get; set; }

    /// <summary>区 8 命令列表：由 ViewModel 注入 RelayCommand（按钮直接绑定，避开跨容器祖先绑定）。</summary>
    public ICommand? Command { get; set; }
}

/// <summary>
/// Space 间距 Demo ViewModel（文档 §14，共 8 区）。
/// 双构造函数：parameterless（设计期）+ Services.NavigationService（运行时注入，参照 SkeletonDemoViewModel 模式）。
/// </summary>
public partial class SpaceDemoViewModel : ObservableObject
{
    private readonly Services.NavigationService? _navigationService;

    public SpaceDemoViewModel()
    {
        InitActions();
    }

    public SpaceDemoViewModel(Services.NavigationService navigationService)
    {
        _navigationService = navigationService;
        InitActions();
    }

    /// <summary>填充区 8 命令列表（仅首次；注入的 Command 指向本 VM 的 RunActionCommand）。</summary>
    private void InitActions()
    {
        if (Actions.Count > 0) return;
        Actions.Add(NewAction("保存", "将修改写入配置"));
        Actions.Add(NewAction("发布", "构建并发布当前版本"));
        Actions.Add(NewAction("回滚", "回退到上一稳定版本"));
        Actions.Add(NewAction("清理", "清理构建缓存与临时文件"));
    }

    #region 区 8：ItemsSource 绑定（命令列表 + Split="|"）

    /// <summary>命令列表数据源（区 8 区演示 ItemsSource + ItemTemplate 双数据入口）。</summary>
    public ObservableCollection<SpaceAction> Actions { get; } = new();

    [ObservableProperty]
    private string _clickLog = "点击按钮后在此显示命令日志…";

    [RelayCommand]
    private void RunAction(SpaceAction action)
    {
        ClickLog = $"执行命令：{action.Name}（{action.Detail}）";
    }

    /// <summary>供构造函数填充 Actions（生成命令对象后注入 Command）。</summary>
    private SpaceAction NewAction(string name, string detail)
        => new() { Name = name, Detail = detail, Command = RunActionCommand };

    #endregion
}
