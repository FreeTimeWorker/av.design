using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Av.Pagination.Enums;
using Av.Pagination.Events;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using AvGallery.Services;

namespace AvGallery.Views.PaginationDemo;

/// <summary>演示用数据行（只读表格：DataGrid 只读单元格文本可选中复制）。</summary>
public class PaginationRow
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string Owner { get; set; } = string.Empty;
}

/// <summary>
/// Pagination Demo ViewModel（文档 Document/Av.Pagination.md §16，共 7 区）。
/// 区 1~4 演示组件自身能力；区 5/6 演示与 Av.DataGrid 的两种集成模式（本地切片 / 模拟服务端查询）。
/// </summary>
public partial class PaginationDemoViewModel : ObservableObject
{
    private readonly NavigationService _navigationService;

    public PaginationDemoViewModel()
        : this(App.NavigationService)
    {
    }

    public PaginationDemoViewModel(NavigationService navigationService)
    {
        _navigationService = navigationService;
        RefreshLocalPage();
        _ = LoadServerPageAsync(1, ServerPageSize, PaginationChangeReason.Page);
    }

    #region 区 1：基础分页

    [ObservableProperty] private int _totalCount = 128;
    [ObservableProperty] private int _pageIndex = 1;
    [ObservableProperty] private int _pageSize = 10;

    public int PageCount => PageSize > 0 ? (int)Math.Ceiling(TotalCount / (double)PageSize) : 0;

    partial void OnPageIndexChanged(int value) => OnPropertyChanged(nameof(PageCount));
    partial void OnPageSizeChanged(int value) => OnPropertyChanged(nameof(PageCount));

    #endregion

    #region 区 2：每页条数（自定义候选）

    [ObservableProperty] private int _customTotalCount = 57;
    [ObservableProperty] private int _customPageIndex = 1;
    [ObservableProperty] private int _customPageSize = 5;

    public IList<int> CustomPageSizeOptions { get; } = new List<int> { 5, 10, 25 };

    #endregion

    #region 区 3：快速跳页 / 三档尺寸 / 对齐

    [ObservableProperty] private int _smPageIndex = 3;
    [ObservableProperty] private int _lgPageIndex = 8;

    #endregion

    #region 区 4：禁用 / 空数据 / 单页边界

    [ObservableProperty] private bool _isDisabled;
    [ObservableProperty] private int _singlePageIndex = 1;

    #endregion

    #region 区 5：与 DataGrid 集成（本地切片，文档 §12.1）

    public ObservableCollection<PaginationRow> AllRows { get; } = new();

    public ObservableCollection<PaginationRow> PagedRows { get; } = new();

    [ObservableProperty] private int _localPageIndex = 1;
    [ObservableProperty] private int _localPageSize = 10;

    partial void OnLocalPageIndexChanged(int value) => RefreshLocalPage();
    partial void OnLocalPageSizeChanged(int value) => RefreshLocalPage();

    private void RefreshLocalPage()
    {
        if (AllRows.Count == 0) SeedRows();
        PagedRows.Clear();
        foreach (var row in AllRows.Skip((LocalPageIndex - 1) * LocalPageSize).Take(LocalPageSize))
        {
            PagedRows.Add(row);
        }
    }

    private void SeedRows()
    {
        for (var i = 1; i <= 43; i++)
        {
            AllRows.Add(new PaginationRow
            {
                Id = i,
                Name = $"任务 {i:D2}",
                Status = i % 3 == 0 ? "已完成" : (i % 3 == 1 ? "进行中" : "待开始"),
                Owner = i % 2 == 0 ? "研发部" : "产品部",
            });
        }
    }

    #endregion

    #region 区 6：与 DataGrid 集成（模拟服务端查询，文档 §12.2）

    private const int ServerTotal = 137;

    public ObservableCollection<PaginationRow> ServerRows { get; } = new();

    [ObservableProperty] private int _serverPageIndex = 1;
    [ObservableProperty] private int _serverPageSize = 20;
    [ObservableProperty] private bool _isServerQuerying;
    [ObservableProperty] private string _serverLog = string.Empty;

    public int ServerTotalCount => ServerTotal;

    /// <summary>分页器 PageChangedCommand 入口：模拟一次"服务端"往返（延迟 400ms）。</summary>
    [RelayCommand]
    private Task ReloadServerPage(PaginationChangedEventArgs e)
        => LoadServerPageAsync(e.NewPageIndex, e.NewPageSize, e.Reason);

    private async Task LoadServerPageAsync(int pageIndex, int pageSize, PaginationChangeReason reason)
    {
        IsServerQuerying = true;
        ServerLog = $"查询第 {pageIndex} 页（每页 {pageSize} 条，来源 {reason}）…";
        try
        {
            await Task.Delay(400);

            ServerPageIndex = pageIndex;
            ServerPageSize = pageSize;
            ServerRows.Clear();

            var start = (ServerPageIndex - 1) * ServerPageSize + 1;
            var count = Math.Min(ServerPageSize, Math.Max(0, ServerTotal - start + 1));
            for (var i = 0; i < count; i++)
            {
                var id = start + i;
                ServerRows.Add(new PaginationRow
                {
                    Id = id,
                    Name = $"服务端记录 {id:D3}",
                    Status = id % 2 == 0 ? "正常" : "待复核",
                    Owner = "数据中心",
                });
            }

            ServerLog = $"已返回第 {ServerPageIndex} 页，{ServerRows.Count} 条（共 {ServerTotal} 条）";
        }
        finally
        {
            IsServerQuerying = false;
        }
    }

    #endregion

    #region 区 7：事件与命令双通道日志

    [ObservableProperty] private string _eventLogText = "（尚未交互）";

    [RelayCommand]
    private void LogPageChanged(PaginationChangedEventArgs e)
        => EventLogText = $"事件：{e.OldPageIndex} → {e.NewPageIndex}｜每页 {e.OldPageSize} → {e.NewPageSize}｜来源 {e.Reason}";

    #endregion

    [RelayCommand]
    private void GoBack() => _navigationService.GoBack();
}
