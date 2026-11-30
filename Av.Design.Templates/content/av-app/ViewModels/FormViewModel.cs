using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace AvApp.ViewModels;

public partial class FormViewModel : ObservableObject
{
    [ObservableProperty]
    private string _name = string.Empty;

    [ObservableProperty]
    private double _age = 30;

    [ObservableProperty]
    private string? _city;

    [ObservableProperty]
    private bool _subscribe = true;

    [ObservableProperty]
    private string _lastAction = "（尚未提交）";

    /// <summary>城市选项（AvSelect ItemsSource）。</summary>
    public IReadOnlyList<string> Cities { get; } = new[]
    {
        "北京", "上海", "广州", "深圳", "杭州", "成都",
    };

    [RelayCommand]
    private void Submit()
    {
        LastAction = $"提交成功：{Name}，{Age} 岁，{City ?? "未选城市"}，订阅={Subscribe}";
    }
}
