using Avalonia.Threading;
using System.Threading;

namespace Av.SelectTable;

/// <summary>
/// AvSelectTable 服务端查询逻辑（G1.3，契约 §9.1/§10 v0.2）：
/// FilterMode=Server 时面板不本地过滤——外壳输入关键字经防抖 → Loader(Query{FilterText,PageIndex,PageSize=50})；
/// 打开面板首屏加载页 0（清空关键字恢复全量语义对齐 Select 现状）；滚动触底（DataGrid.ScrollChanged 中继，
/// 偏移 + 视口 ≥ Extent − 阈值）且 已加载数 &lt; TotalCount 且非加载中 → 下一页**累积追加**（无分页 UI，§18#4）；
/// TotalCount 达上限停载；Loader 异常/缺失 → LoadError 错误态 + LoadFailed 事件。L2 Conditions 随 Query 下发
/// 为空组（G1.5 筛选表单产出）。
/// </summary>
public partial class AvSelectTable
{
    private const int DefaultPageSize = 50;
    private const double NearBottomThreshold = 48;

    private readonly List<object> _loadedItems = new();
    private CancellationTokenSource? _loadCts;
    private System.Threading.Timer? _debounceTimer;
    private bool _debouncePending;
    private int _loadSerial;
    private int _currentPage = -1;
    private bool _scrollSubscribed;

    // ---------- 只读派生状态（契约 §4.2 服务端区；模板状态层 + 使用方读取） ----------

    /// <summary>加载中（服务端查询在途）。</summary>
    public bool IsLoading { get; private set; }

    /// <summary>最近一次加载错误（null = 无错误）。</summary>
    public string? LoadError { get; private set; }

    /// <summary>服务端总数（"共 N 条"）；-1 = 尚未成功加载过。</summary>
    public int TotalCount { get; private set; } = -1;

    /// <summary>加载失败事件（Loader 抛错/返回异常）。</summary>
    public event EventHandler<SelectTableLoadFailedEventArgs>? LoadFailed;

    /// <summary>加载成功事件（首屏/翻页；IsAppend = 滚动追加页）。</summary>
    public event EventHandler<SelectTableLoadCompletedEventArgs>? LoadCompleted;

    private bool IsServerMode => FilterMode == SelectTableFilterMode.Server;

    private bool HasMorePages => TotalCount < 0 || _loadedItems.Count < TotalCount;

    // ---------- 生命周期入口（主分部调用） ----------

    /// <summary>打开面板 → 服务端首屏 Loader(Page 0)（契约 §9.1：打开清空关键字恢复全量 → 服务端拉全量首页）。</summary>
    private void OnServerOpening()
    {
        if (ItemsLoader == null)
        {
            SetServerError("FilterMode=Server 需要配置 ItemsLoader（契约 §10，G1.3）。");
            return;
        }
        CancelPendingLoad();
        _ = LoadPageAsync(0, append: false);
    }

    /// <summary>外壳输入关键字变化（FilterMode=Server）：防抖后 Loader(Page 0, FilterText)（§9.1 L1）。</summary>
    private void OnServerKeywordChanged(string? keyword)
    {
        _filterKeyword = keyword;
        if (!IsServerMode) return;

        if (ItemsLoader == null)
        {
            SetServerError("FilterMode=Server 需要配置 ItemsLoader（契约 §10，G1.3）。");
            return;
        }
        ScheduleDebouncedReload();
    }

    /// <summary>关闭面板：取消在途/待发加载（打开时重新首载），保留已加载结果集。</summary>
    private void OnServerClosed()
    {
        CancelPendingLoad();
    }

    private void CancelPendingLoad()
    {
        // 防抖定时器（线程池）停摆 + 在途加载取消（serial 递增使迟到结果作废）
        _debouncePending = false;
        _debounceTimer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        _loadSerial++;
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        _loadCts = null;
    }

    // ---------- 加载执行 ----------

    private void ScheduleDebouncedReload()
    {
        if (DebounceMilliseconds <= 0)
        {
            CancelPendingLoad();
            _ = LoadPageAsync(0, append: false);
            return;
        }
        EnsureDebounceTimer();
        _debouncePending = true;
        _debounceTimer!.Change(TimeSpan.FromMilliseconds(DebounceMilliseconds), Timeout.InfiniteTimeSpan);
    }

    /// <summary>线程池防抖定时器：到点把加载动作 Post 回 UI 线程（headless/UI 均可靠触发；串行由 serial 守护）。</summary>
    private void EnsureDebounceTimer()
    {
        if (_debounceTimer != null) return;
        _debounceTimer = new System.Threading.Timer(_ =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                if (!_debouncePending) return;
                _debouncePending = false;
                _ = LoadPageAsync(0, append: false);
            });
        });
    }

    private async Task LoadPageAsync(int page, bool append)
    {
        if (!IsServerMode || ItemsLoader == null)
        {
            SetLoading(false);
            return;
        }

        var serial = ++_loadSerial;
        var cts = _loadCts = new CancellationTokenSource();
        SetLoading(true);
        try
        {
            var query = new AvSelectTableQuery
            {
                FilterText = _filterKeyword,
                Conditions = EffectiveConditions(),
                PageIndex = page,
                PageSize = DefaultPageSize,
            };
            var result = await ItemsLoader(query, cts.Token).ConfigureAwait(true);
            if (serial != _loadSerial || cts.IsCancellationRequested) return; // 已被更新的加载/关闭取代

            if (page == 0 || !append)
            {
                _loadedItems.Clear();
            }
            _loadedItems.AddRange(result.Items);
            _currentPage = page;
            TotalCount = result.TotalCount;
            LoadError = null;

            RefreshAutoColumnsIfNeeded(); // 服务端首屏后数据项类型已知 → 自动列生成
            RebuildDisplay();
            ApplyServerHighlight();
            LoadCompleted?.Invoke(this, new SelectTableLoadCompletedEventArgs(result.TotalCount, append && page > 0));
        }
        catch (OperationCanceledException)
        {
            // 被新查询 / 关闭取代：静默
        }
        catch (Exception ex)
        {
            if (serial != _loadSerial) return;
            SetServerError($"加载失败：{ex.Message}");
            LoadFailed?.Invoke(this, new SelectTableLoadFailedEventArgs(ex.Message, ex));
        }
        finally
        {
            if (serial == _loadSerial)
            {
                SetLoading(false);
            }
        }
    }

    /// <summary>滚动触底追加（§10）：DataGrid.ScrollChanged 中继 → 偏移 + 视口 ≥ Extent − 阈值。
    /// 键盘导航在内容模式下由外壳让位给面板，骨架期无面板内键盘导航 → 不触发误翻页（§11 键盘责任面板，G1.3 后评估）。</summary>
    private void TryLoadNextPage()
    {
        if (!IsServerMode || ItemsLoader == null || IsLoading || !HasMorePages) return;
        if (_currentPage < 0) return; // 尚未首载（首次打开页 0 由 OnServerOpening 负责）
        _ = LoadPageAsync(_currentPage + 1, append: true);
    }

    private void OnDataGridScrollChanged(object? sender, Av.DataGrid.DataGrid.DataGridScrollChangedEventArgs e)
    {
        if (!IsServerMode) return;
        if (e.ExtentHeight <= 0) return; // 内容未撑出视口前不判底
        if (e.OffsetY + e.ViewportHeight >= e.ExtentHeight - NearBottomThreshold)
        {
            TryLoadNextPage();
        }
    }

    // ---------- L2 条件组（G1.5，§18#7/#10 已定） ----------

    /// <summary>Conditions 引用替换 → 服务端按新条件重查页 0（显式按钮语义，外部表单已收敛，无需防抖）。
    /// Client 模式无求值器（L2 由服务端求值，契约 §9.0）——忽略并提示。</summary>
    private void OnConditionsChanged()
    {
        if (!IsServerMode)
        {
            if (Conditions is { Count: > 0 })
            {
                System.Diagnostics.Trace.WriteLine(
                    "[AvSelectTable] Conditions 仅在 FilterMode=Server 生效（L2 条件由服务端求值，契约 §9.0）——已忽略。");
            }
            return;
        }
        if (ItemsLoader == null)
        {
            SetServerError("FilterMode=Server 需要配置 ItemsLoader（契约 §10，G1.3）。");
            return;
        }
        CancelPendingLoad();
        _ = LoadPageAsync(0, append: false);
    }

    /// <summary>下发前的条件清理：Member 空跳过；无值条件（操作符非 IsNull/IsNotNull 且 Value 为 null、
    /// 文本值空白）跳过——空条件不应误导服务端求值。引用语义：原条件对象原样传递，服务端可读 Member/Operator/Value。</summary>
    private System.Collections.Generic.IReadOnlyList<AvSelectTableCondition> EffectiveConditions()
    {
        if (Conditions == null || Conditions.Count == 0) return System.Array.Empty<AvSelectTableCondition>();
        var list = new List<AvSelectTableCondition>(Conditions.Count);
        foreach (var c in Conditions)
        {
            if (c == null || string.IsNullOrEmpty(c.Member)) continue;
            if (c.Operator != AvSelectTableFilterOperator.IsNull &&
                c.Operator != AvSelectTableFilterOperator.IsNotNull)
            {
                if (c.Value == null) continue;
                if (c.Value is string s && string.IsNullOrWhiteSpace(s)) continue;
            }
            list.Add(c);
        }
        return list;
    }

    /// <summary>订阅 DataGrid.ScrollChanged 中继（面板模板就位后调用一次）。</summary>
    private void SubscribeServerScroll()
    {
        if (_scrollSubscribed || _dataGrid == null) return;
        _dataGrid.ScrollChanged += OnDataGridScrollChanged;
        _scrollSubscribed = true;
    }

    /// <summary>单选当前值行高亮（服务端只对已加载集生效，§18#5：不翻页寻找已选值）。</summary>
    private void ApplyServerHighlight()
    {
        if (_dataGrid == null) return;
        var host = Host;
        int row = -1;
        if (host != null && !host.IsMultiSelect && SelectedRowVisual && host.SelectedItem != null && _loadedItems.Count > 0)
        {
            row = _loadedItems.FindIndex(item => Equals(item, host.SelectedItem));
        }
        if (_dataGrid.CurrentEditingRow != row)
        {
            _dataGrid.CurrentEditingRow = row;
        }
        SyncSelectedRowsFromHost(); // 已选行快照对齐外壳当前值（服务端首屏结果落地后）
    }

    // ---------- 状态层 ----------

    private void SetLoading(bool loading)
    {
        if (IsLoading == loading) return;
        IsLoading = loading;
        UpdateOverlayStates();
        UpdateInfoBar();
    }

    private void SetServerError(string message)
    {
        LoadError = message;
        SetLoading(false);
        UpdateOverlayStates();
        UpdateInfoBar();
    }

    private void UpdateInfoBar()
    {
        if (_panelHeader == null || _infoText == null) return;
        bool show = IsServerMode && TotalCount >= 0 && !IsLoading && LoadError == null;
        if (show)
        {
            _infoText.Text = $"共 {TotalCount} 条";
        }
        _panelHeader.IsVisible = show;
    }
}
