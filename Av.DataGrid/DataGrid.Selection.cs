using Avalonia.Controls;
using Avalonia.VisualTree;
using Av.Columns;
using System.Collections.ObjectModel;
using System.Reflection;

namespace Av.DataGrid
{
    public partial class DataGrid
    {
        /// <summary>
        /// 读取数据项在选中列上的勾选状态（数据真相，外部置位先于渲染生效也正确）
        /// </summary>
        private bool GetItemIsSelected(object? item)
        {
            if (item == null || Columns == null) return false;
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return false;
            var prop = item.GetType().GetProperty(selectionCol.BindingPath ?? "IsSelected");
            return prop != null && prop.PropertyType == typeof(bool) && (bool)prop.GetValue(item)!;
        }

        /// <summary>
        /// 全部数据项是否都处于勾选态（用于表头全选 CheckBox 状态）
        /// </summary>
        private bool AreAllItemsSelected()
        {
            if (ItemsSource == null) return false;
            bool any = false;
            foreach (var item in ItemsSource)
            {
                any = true;
                if (!GetItemIsSelected(item)) return false;
            }
            return any;
        }

        /// <summary>
        /// 将 SelectedItems 镜像与数据真相（BindingPath 属性）对齐，保留集合实例以便外部绑定不失效。
        /// </summary>
        private void RebuildSelectedItemsFromData()
        {
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null || ItemsSource == null) return;

            var selectedItems = new List<object>();
            foreach (var item in ItemsSource)
            {
                if (GetItemIsSelected(item)) selectedItems.Add(item);
            }

            SelectedItems ??= new ObservableCollection<object>();
            for (int i = SelectedItems.Count - 1; i >= 0; i--)
            {
                if (!selectedItems.Contains(SelectedItems[i]))
                {
                    SelectedItems.RemoveAt(i);
                }
            }
            foreach (var item in selectedItems)
            {
                if (!SelectedItems.Contains(item))
                {
                    SelectedItems.Add(item);
                }
            }
        }

        /// <summary>
        /// 同步表头全选 CheckBox 显示状态（数据全勾选时才为 true；程序化更新抑制递归触发全选）
        /// </summary>
        private void UpdateHeaderCheckBoxState()
        {
            if (_headerSelectionCheckBox == null || ItemsSource == null) return;
            bool allSelected = AreAllItemsSelected();
            if (_headerSelectionCheckBox.IsChecked == allSelected) return;
            _suppressRowCheckboxEvents = true;
            try
            {
                _headerSelectionCheckBox.IsChecked = allSelected;
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }

        /// <summary>
        /// 定向设置单行勾选控件的显示状态（不触发 IsCheckedChanged 级联处理）
        /// </summary>
        private void SetRowCheckBoxState(int rowIndex, bool isChecked)
        {
            if (_mainGrid == null || Columns == null) return;
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            if (selectionCol == null) return;
            int selColIndex = Columns.IndexOf(selectionCol);
            if (selColIndex < 0) return;

            _suppressRowCheckboxEvents = true;
            try
            {
                foreach (var child in _mainGrid.Children)
                {
                    if (child is not Border { Child: CheckBox cb }) continue;
                    if (Grid.GetColumn(child) != selColIndex || Grid.GetRow(child) != rowIndex) continue;
                    if (cb.IsChecked != isChecked)
                    {
                        cb.IsChecked = isChecked;
                    }
                    return;
                }
            }
            finally
            {
                _suppressRowCheckboxEvents = false;
            }
        }

        /// <summary>
        /// 批量设置全部数据项的勾选状态（全选/取消全选）。
        /// 单次遍历完成 SelectedItems 镜像 + 数据写回 + 行勾选刷新 + 表头同步，
        /// 全程抑制逐项 PropertyChanged 反应，只触发一次 AllItemCheckStatusChanged。
        /// 表头全选 CheckBox 与外部（工具栏按钮/ViewModel）统一走此入口，避免 n 次重建风暴。
        /// </summary>
        public void SetAllChecked(bool isChecked)
        {
            var selectionCol = Columns?.OfType<SelectionColumn>().FirstOrDefault();
            if (!IsMultiple || selectionCol == null || ItemsSource == null) return;
            var items = ItemsSource.Cast<object>().ToList();
            if (items.Count == 0) return;

            _suppressItemChangeReaction = true;
            _suppressRowCheckboxEvents = true;
            try
            {
                // 1) SelectedItems 镜像整批对齐
                SelectedItems ??= new ObservableCollection<object>();
                if (isChecked)
                {
                    foreach (var item in items)
                    {
                        if (!SelectedItems.Contains(item)) SelectedItems.Add(item);
                    }
                }
                else
                {
                    SelectedItems.Clear();
                }

                // 2) 数据真相写回（仅写差异项，抑制期间不触发逐行反应）
                foreach (var item in items)
                {
                    if (GetItemIsSelected(item) != isChecked)
                    {
                        SyncIsSelectedProperty(item, isChecked);
                    }
                }

                // 3) 行勾选控件 + 表头全选控件状态同步（抑制 IsCheckedChanged 级联）
                if (_mainGrid != null)
                {
                    foreach (var child in _mainGrid.Children)
                    {
                        if (child is not Border { Child: CheckBox cb }) continue;
                        if (Grid.GetColumn(child) != Columns!.IndexOf(selectionCol)) continue;
                        if (cb.IsChecked != isChecked)
                        {
                            cb.IsChecked = isChecked;
                        }
                    }
                }
                if (_headerSelectionCheckBox != null && _headerSelectionCheckBox.IsChecked != isChecked)
                {
                    _headerSelectionCheckBox.IsChecked = isChecked;
                }
            }
            finally
            {
                _suppressItemChangeReaction = false;
                _suppressRowCheckboxEvents = false;
            }

            AllItemCheckStatusChangedCommand?.Execute(isChecked);
            OnAllItemCheckStatusChanged(isChecked);
        }

        /// <summary>
        /// 自动同步数据项的 IsSelected 属性（支持 SelectionColumn.BindingPath 配置）
        /// </summary>
        /// <param name="item">数据项</param>
        /// <param name="isSelected">选中状态</param>
        private void SyncIsSelectedProperty(object item, bool isSelected)
        {
            if (item == null || Columns == null) return;
            
            // 获取 SelectionColumn 的绑定路径
            var selectionCol = Columns.OfType<SelectionColumn>().FirstOrDefault();
            var bindingPath = selectionCol?.BindingPath ?? "IsSelected";
            
            // 通过反射设置属性值
            var prop = item.GetType().GetProperty(bindingPath);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(bool))
            {
                prop.SetValue(item, isSelected);
            }
        }
    }
}
