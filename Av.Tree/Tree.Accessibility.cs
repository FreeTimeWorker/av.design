using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.VisualTree;
using Av.Columns;

namespace Av.Tree
{
    public partial class Tree
    {
        private string? _autoAutomationName;
        private int _focusedRowIndex = -1;

        private void SyncAutomationName()
        {
            var current = AutomationProperties.GetName(this);
            if (!string.IsNullOrEmpty(current) && current != _autoAutomationName) return;

            var next = !string.IsNullOrWhiteSpace(Name) ? Name!.Trim() : "树形表格";
            _autoAutomationName = next;
            if (current != next) AutomationProperties.SetName(this, next);
        }

        private string GetNodeDisplayName(TreeNode treeNode)
        {
            var treeCellColIndex = GetTreeCellColumnIndex();
            if (Columns != null && treeCellColIndex >= 0 && treeCellColIndex < Columns.Count &&
                Columns[treeCellColIndex] is Column column && !string.IsNullOrEmpty(column.Binding))
            {
                try
                {
                    var value = treeNode.Data?.GetType().GetProperty(column.Binding)?.GetValue(treeNode.Data)?.ToString();
                    if (!string.IsNullOrWhiteSpace(value)) return value.Trim();
                }
                catch
                {
                    // 反射取值失败时退回字符串表示
                }
            }

            var fallback = treeNode.Data?.ToString() ?? treeNode.Id?.ToString();
            return string.IsNullOrWhiteSpace(fallback) ? "节点" : fallback.Trim();
        }

        private static string GetColumnDisplayName(BaseColumn col, int colIndex)
        {
            if (!string.IsNullOrWhiteSpace(col.Header)) return col.Header!.Trim();
            return col is SelectionColumn ? "选择" : $"列{colIndex + 1}";
        }

        private string BuildNodeStateText(TreeNode treeNode)
        {
            var parts = new List<string>();
            if (treeNode.HasChildren)
            {
                parts.Add(treeNode.IsExpanded ? "已展开" : "已折叠");
            }
            else
            {
                parts.Add("叶子节点");
            }
            parts.Add(treeNode.IsSelected ? "已选中" : "未选中");
            return string.Join("，", parts);
        }

        private string BuildExpandButtonName(TreeNode treeNode)
        {
            return $"{GetNodeDisplayName(treeNode)} {(treeNode.IsExpanded ? "折叠" : "展开")}";
        }

        private void ApplyExpandButtonAutomation(Button button, TreeNode treeNode)
        {
            AutomationProperties.SetName(button, BuildExpandButtonName(treeNode));
            AutomationProperties.SetHelpText(button,
                treeNode.IsExpanded ? "已展开，按 Enter 折叠" : "已折叠，按 Enter 展开");
            AutomationProperties.SetItemStatus(button, treeNode.IsExpanded ? "已展开" : "已折叠");
        }

        private void ApplyNodeCellAutomation(Border border, object? item, BaseColumn col, int rowIndex, int colIndex, TreeNode treeNode)
        {
            var treeCellColIndex = GetTreeCellColumnIndex();
            var colName = GetColumnDisplayName(col, colIndex);
            string name;
            if (colIndex == treeCellColIndex)
            {
                name = GetNodeDisplayName(treeNode);
            }
            else if (col is SelectionColumn)
            {
                name = $"第{rowIndex + 1}行选择";
            }
            else
            {
                string? value = null;
                if (col is Column c && !string.IsNullOrEmpty(c.Binding))
                {
                    try
                    {
                        value = item?.GetType().GetProperty(c.Binding)?.GetValue(item)?.ToString();
                    }
                    catch
                    {
                        value = null;
                    }
                }
                name = string.IsNullOrWhiteSpace(value) ? colName : $"{colName}：{value!.Trim()}";
            }

            AutomationProperties.SetName(border, name);
            AutomationProperties.SetHelpText(border, $"第 {rowIndex + 1} 行，第 {colIndex + 1} 列");
            AutomationProperties.SetItemStatus(border, BuildNodeStateText(treeNode));
            border.Focusable = true;
            border.IsTabStop = false;
        }

        /// <summary>选中/展开状态变化后，刷新已渲染行单元格的无障碍状态。</summary>
        private void RefreshRowAutomationStates()
        {
            if (_mainGrid == null || Columns == null) return;
            var nodes = _virtualizationActive ? _virtualNodes : _flattenedNodes;
            if (nodes == null || nodes.Count == 0) return;

            foreach (var child in _mainGrid.Children)
            {
                if (child is not Border border) continue;
                var row = Grid.GetRow(border);
                var colIndex = Grid.GetColumn(border);
                if (row < 0 || row >= nodes.Count) continue;
                if (colIndex < 0 || colIndex >= Columns.Count) continue;
                var treeNode = nodes[row];
                ApplyNodeCellAutomation(border, treeNode.Data, Columns[colIndex], row, colIndex, treeNode);
            }
        }

        private Border? FindRowCellBorder(int rowIndex)
        {
            if (_mainGrid == null) return null;
            Border? first = null;
            foreach (var child in _mainGrid.Children)
            {
                if (child is not Border border || Grid.GetRow(border) != rowIndex) continue;
                if (first == null || Grid.GetColumn(border) < Grid.GetColumn(first))
                {
                    first = border;
                }
            }
            return first;
        }

        private void EnsureRowVisible(int rowIndex)
        {
            if (_scrollViewer == null || !_virtualizationActive || _virtualRowHeight <= 0) return;
            double top = rowIndex * _virtualRowHeight;
            double bottom = top + _virtualRowHeight;
            double offset = _scrollViewer.Offset.Y;
            double viewport = _scrollViewer.Viewport.Height;
            double targetOffset = offset;
            if (top < offset)
            {
                targetOffset = top;
            }
            else if (viewport > 0 && bottom > offset + viewport)
            {
                targetOffset = bottom - viewport;
            }
            if (System.Math.Abs(targetOffset - offset) > 0.01)
            {
                _scrollViewer.Offset = new Vector(_scrollViewer.Offset.X, targetOffset);
                UpdateVirtualWindow(true);
            }
        }

        private bool FocusRow(int rowIndex)
        {
            if (_mainGrid == null || rowIndex < 0 || rowIndex >= _flattenedNodes.Count) return false;
            _focusedRowIndex = rowIndex;
            EnsureRowVisible(rowIndex);
            var border = FindRowCellBorder(rowIndex);
            if (border == null) return false;
            border.BringIntoView();
            return border.Focus();
        }

        private int ResolveCurrentKeyRow()
        {
            var focused = TopLevel.GetTopLevel(this)?.FocusManager?.GetFocusedElement() as Control;
            if (focused != null && _mainGrid != null)
            {
                var border = focused is Border own && _mainGrid.Children.Contains(own)
                    ? own
                    : focused.GetVisualAncestors().OfType<Border>()
                        .FirstOrDefault(b => _mainGrid.Children.Contains(b));
                if (border != null)
                {
                    var row = Grid.GetRow(border);
                    if (row >= 0 && row < _flattenedNodes.Count) return row;
                }
            }

            if (_focusedRowIndex >= 0 && _focusedRowIndex < _flattenedNodes.Count)
            {
                return _focusedRowIndex;
            }

            for (int i = 0; i < _flattenedNodes.Count; i++)
            {
                if (_flattenedNodes[i].IsSelected) return i;
            }
            return _flattenedNodes.Count > 0 ? 0 : -1;
        }

        private void ToggleNodeExpansionByKeyboard(TreeNode treeNode)
        {
            ToggleNodeExpansion(treeNode);
            var index = _flattenedNodes.IndexOf(treeNode);
            if (index >= 0) FocusRow(index);
        }

        private void SelectNodeByKeyboard(TreeNode treeNode)
        {
            if (treeNode.Data == null) return;
            var rowIndex = _flattenedNodes.IndexOf(treeNode);
            if (rowIndex < 0) return;

            if (!treeNode.IsSelected && !CanSelectNode(treeNode))
            {
                if (treeNode.HasChildren) ToggleNodeExpansionByKeyboard(treeNode);
                return;
            }

            LastClickedRowIndex = CurrentClickedRowIndex;
            CurrentClickedRowIndex = rowIndex;

            if (!IsMultiple)
            {
                SelectedItems ??= new System.Collections.ObjectModel.ObservableCollection<object>();
                SelectedItems.Clear();
                SelectedItems.Add(treeNode.Data);
                ClearAllNodeSelection();
                treeNode.IsSelected = true;
                ItemCheckStatusChangedCommand?.Execute(treeNode.Data);
                OnItemCheckStatusChanged(treeNode.Data, true);
            }
            else
            {
                var target = !treeNode.IsSelected;
                HandleNodeSelectionChanged(treeNode, target);
                ItemCheckStatusChangedCommand?.Execute(treeNode.Data);
                OnItemCheckStatusChanged(treeNode.Data, target);
            }

            RefreshSelectionVisualState();
            FocusRow(rowIndex);
        }

        private void OnTreeKeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Handled || !IsEnabled) return;
            if (e.Source is TextBox or CheckBox or ComboBox) return;
            if (_flattenedNodes.Count == 0) return;

            var current = ResolveCurrentKeyRow();
            if (current < 0) return;
            var treeNode = _flattenedNodes[current];

            switch (e.Key)
            {
                case Key.Up:
                    FocusRow(System.Math.Max(0, current - 1));
                    e.Handled = true;
                    break;
                case Key.Down:
                    FocusRow(System.Math.Min(_flattenedNodes.Count - 1, current + 1));
                    e.Handled = true;
                    break;
                case Key.Home:
                    FocusRow(0);
                    e.Handled = true;
                    break;
                case Key.End:
                    FocusRow(_flattenedNodes.Count - 1);
                    e.Handled = true;
                    break;
                case Key.Right:
                    if (treeNode.HasChildren)
                    {
                        if (!treeNode.IsExpanded)
                        {
                            ToggleNodeExpansionByKeyboard(treeNode);
                        }
                        else if (current + 1 < _flattenedNodes.Count)
                        {
                            FocusRow(current + 1);
                        }
                        e.Handled = true;
                    }
                    break;
                case Key.Left:
                    if (treeNode.HasChildren && treeNode.IsExpanded)
                    {
                        ToggleNodeExpansionByKeyboard(treeNode);
                        e.Handled = true;
                    }
                    else if (treeNode.Parent != null)
                    {
                        var parentIndex = _flattenedNodes.IndexOf(treeNode.Parent);
                        if (parentIndex >= 0)
                        {
                            FocusRow(parentIndex);
                            e.Handled = true;
                        }
                    }
                    break;
                case Key.Enter:
                case Key.Space:
                    SelectNodeByKeyboard(treeNode);
                    e.Handled = true;
                    break;
            }
        }
    }
}
