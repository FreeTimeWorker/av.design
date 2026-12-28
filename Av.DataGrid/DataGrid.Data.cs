using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
        /// <summary>
        /// 数据源发生变化时的处理方法
        /// </summary>
        private void OnItemsSourceChanged()
        {
            // 取消订阅旧数据源的 CollectionChanged 和 PropertyChanged
            if (_currentItemsSource is INotifyCollectionChanged oldNotify)
            {
                oldNotify.CollectionChanged -= OnCollectionChanged;
            }
            if (_currentItemsSource != null)
            {
                foreach (var item in _currentItemsSource)
                {
                    if (item is INotifyPropertyChanged notify)
                    {
                        notify.PropertyChanged -= OnItemPropertyChanged;
                    }
                }
            }

            // 订阅新数据源的 CollectionChanged 和 PropertyChanged
            _currentItemsSource = ItemsSource;
            if (_currentItemsSource is INotifyCollectionChanged newNotify)
            {
                newNotify.CollectionChanged += OnCollectionChanged;
            }
            if (_currentItemsSource != null)
            {
                foreach (var item in _currentItemsSource)
                {
                    if (item is INotifyPropertyChanged notify)
                    {
                        notify.PropertyChanged += OnItemPropertyChanged;
                    }
                }
            }

            // 清理待合并刷新状态，按数据重建选中镜像（数据真相 = 选中列 BindingPath 属性）
            _dirtySelectionRows.Clear();
            _dirtyRebuildRows.Clear();
            RebuildSelectedItemsFromData();

            // 更新行
            RenderRows();
            UpdateHeaderCheckBoxState();
        }

        /// <summary>
        /// 集合内容变化（增删/清空）时重新渲染全部行。
        /// 注意：ItemsSource 引用可能不变（如 ObservableCollection 的 Clear+Add），
        /// 因此必须订阅 CollectionChanged 而非仅依赖 ItemsSourceProperty.Changed。
        /// 合并多次触发：Clear+Add N 次只重渲染一次，避免高频全量重建卡死界面。
        /// </summary>
        private bool _renderScheduled;
        private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (_renderScheduled) return;
            _renderScheduled = true;
            Dispatcher.UIThread.Post(() =>
            {
                _renderScheduled = false;
                if (_mainGrid != null && ItemsSource != null)
                {
                    // 集合结构变化后，旧的按行号脏状态全部失效；按新数据重建选中镜像
                    _dirtySelectionRows.Clear();
                    _dirtyRebuildRows.Clear();
                    RebuildSelectedItemsFromData();
                    RenderRows();
                    UpdateHeaderCheckBoxState();
                }
            });
        }

        /// <summary>
        /// 数据项属性改变时标记脏行并合并刷新。
        /// PropertyChanged 可能在后台线程触发（如备份任务状态更新），
        /// 因此统一封送到 UI 线程处理；同一批属性变更只合并为一次 flush，
        /// 避免"全选"等逐条置位场景产生 n 次 Post × n 次整行重建的卡死风暴。
        /// 选中列 BindingPath（默认 IsSelected）变更只定向刷新勾选态，不整行重建。
        /// </summary>
        private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (_suppressItemChangeReaction || sender == null) return;
            // 本回调在**数据项所在线程**执行——可能是后台线程。
            // 因此这里只碰普通字段：不能读 ItemsSource（StyledProperty → AvaloniaObject.GetValue 线程亲和校验，
            // 跨线程读直接抛 "The calling thread cannot access this object because a different thread owns it."）。
            // 守卫移入封送后的 lambda，在 UI 线程判断（回归：DataGridBackgroundThreadTests 实测该行抛异常）。
            Dispatcher.UIThread.Post(() =>
            {
                if (_mainGrid == null || ItemsSource == null) return;

                // 找到该对象的行索引
                int rowIndex = -1;
                int idx = 0;
                foreach (var item in ItemsSource)
                {
                    if (item == sender)
                    {
                        rowIndex = idx;
                        break;
                    }
                    idx++;
                }
                if (rowIndex < 0) return;

                // 是否命中选中列绑定属性（外部置位 IsSelected 的同步入口）
                bool isSelectionProp = false;
                var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
                if (selectionCol != null)
                {
                    var bindingPath = selectionCol.BindingPath ?? "IsSelected";
                    isSelectionProp = string.Equals(e.PropertyName, bindingPath, StringComparison.Ordinal);
                }

                if (isSelectionProp)
                    _dirtySelectionRows[rowIndex] = sender;
                else
                    _dirtyRebuildRows[rowIndex] = sender;
                ScheduleDirtyFlush();
            });
        }

        /// <summary>
        /// 排队一次脏行合并刷新（已排队则不重复排队；flush 时统一处理累计的脏行）
        /// </summary>
        private void ScheduleDirtyFlush()
        {
            if (_dirtyFlushScheduled) return;
            _dirtyFlushScheduled = true;
            Dispatcher.UIThread.Post(FlushDirtyRows);
        }

        /// <summary>
        /// 合并刷新脏行：选中态变更行只同步镜像 + 定向更新勾选控件；
        /// 其它属性变更行整行重建；半数以上行需要重建时退化为一次全量 RenderRows。
        /// </summary>
        private void FlushDirtyRows()
        {
            _dirtyFlushScheduled = false;
            if (_mainGrid == null || Columns == null || ItemsSource == null) return;

            if (_dirtySelectionRows.Count > 0)
            {
                SyncSelectionRowsState(_dirtySelectionRows);
                _dirtySelectionRows.Clear();
            }

            if (_dirtyRebuildRows.Count > 0)
            {
                // 大量行整行重建时，逐行 RenderRow 的移除扫描会退化 O(n²)，改一次全量重建
                int dirtyCount = _dirtyRebuildRows.Count;
                if (dirtyCount * 2 >= ItemsSource.Cast<object>().Count())
                {
                    _dirtyRebuildRows.Clear();
                    RenderRows();
                }
                else
                {
                    foreach (var kv in _dirtyRebuildRows)
                    {
                        if (kv.Key == CurrentEditingRow) continue; // 正在编辑的行不重建（避免输入丢失焦点）
                        RenderRow(kv.Key, -1);
                    }
                    _dirtyRebuildRows.Clear();
                }
            }

            UpdateHeaderCheckBoxState();
        }

        /// <summary>
        /// 按数据真相（选中列 BindingPath 属性）同步脏行的 SelectedItems 镜像，并定向刷新行勾选控件。
        /// 单次遍历子控件，避免 RefreshSelectionColumnCheckboxes 的 O(行×全部子控件) 全表扫描。
        /// </summary>
        private void SyncSelectionRowsState(Dictionary<int, object?> dirtyRows)
        {
            if (dirtyRows.Count == 0) return;
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return;
            string bindingPath = selectionCol.BindingPath ?? "IsSelected";
            int selColIndex = Columns!.IndexOf(selectionCol);
            if (selColIndex < 0) return;

            // 收集脏行期望状态（数据真相）
            var desired = new Dictionary<int, bool>();
            foreach (var kv in dirtyRows)
            {
                if (kv.Value == null) continue;
                var prop = kv.Value.GetType().GetProperty(bindingPath);
                if (prop != null && prop.PropertyType == typeof(bool))
                {
                    desired[kv.Key] = (bool)prop.GetValue(kv.Value)!;
                }
            }
            if (desired.Count == 0) return;

            // SelectedItems 镜像同步（幂等：仅增删差异项）
            SelectedItems ??= new ObservableCollection<object>();
            foreach (var kv in dirtyRows)
            {
                if (kv.Value == null) continue;
                bool isSelected = desired.TryGetValue(kv.Key, out var d) && d;
                if (isSelected)
                {
                    if (!SelectedItems.Contains(kv.Value)) SelectedItems.Add(kv.Value);
                }
                else
                {
                    SelectedItems.Remove(kv.Value);
                }
            }

            // 定向刷新勾选控件（单次遍历，抑制 IsCheckedChanged 的级联处理）
            if (_mainGrid == null) return;
            _suppressRowCheckboxEvents = true;
            try
            {
                foreach (var child in _mainGrid.Children)
                {
                    if (child is not Border { Child: CheckBox cb }) continue;
                    if (Grid.GetColumn(child) != selColIndex) continue;
                    if (!desired.TryGetValue(Grid.GetRow(child), out var isSelected)) continue;
                    if (cb.IsChecked != isSelected)
                    {
                        cb.IsChecked = isSelected;
                    }
                }
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }
    }
}
