using Avalonia;
using System.Collections.ObjectModel;

namespace Av.Tree
{
    /// <summary>
    /// Tree组件的选择逻辑处理部分
    /// </summary>
    public partial class Tree
    {

        /// <summary>
        /// 内部全选方法，绕过递归检查
        /// </summary>
        internal void InternalSelectAll()
        {
            if (_flattenedNodes.Count == 0) return;

            // 不设置_isUpdatingSelection标志，允许递归调用
            switch (SelectionMode)
            {
                case TreeSelectionMode.Independent:
                case TreeSelectionMode.Cascading:
                    // 独立选择和级联选择模式：所有节点都可以选择（禁用节点由下方各分支逐个跳过）
                    foreach (var treeNode in _flattenedNodes)
                    {
                        if (SelectionMode == TreeSelectionMode.Cascading)
                        {
                            // 级联模式：只选择根节点，让级联逻辑处理子节点
                            if (treeNode.Parent == null)
                            {
                                HandleNodeSelectionChanged(treeNode, true);
                            }
                        }
                        else
                        {
                            // 独立模式：直接选择所有节点
                            HandleIndependentSelection(treeNode, true);
                        }
                    }
                    break;

                case TreeSelectionMode.Constrained:
                    // 限制选择模式：根据约束条件过滤节点
                    if (ConstrainedSelectionType == ConstrainedSelectionType.LeafNodesOnly)
                    {
                        // 仅叶子节点：选择所有符合条件的叶子节点
                        var leafNodes = _flattenedNodes.Where(n => n.IsLeaf && CanSelectNode(n)).ToList();
                        foreach (var treeNode in leafNodes)
                        {
                            HandleIndependentSelection(treeNode, true);
                        }
                    }
                    else
                    {
                        // 其他限制模式：选择所有符合条件的节点
                        var selectableNodes = _flattenedNodes.Where(n => CanSelectNode(n)).ToList();
                        foreach (var treeNode in selectableNodes)
                        {
                            HandleIndependentSelection(treeNode, true);
                        }
                    }
                    break;
            }

            // 更新SelectedItems集合
            UpdateSelectedItemsCollection();
        }
        /// <summary>
        /// 处理节点选择状态变化
        /// </summary>
        public void HandleNodeSelectionChanged(TreeNode node, bool isSelected)
        {
            if (node?.Data == null) return;

            // 防止递归调用
            if (_isUpdatingSelection) return;
            _isUpdatingSelection = true;

            try
            {
                switch (SelectionMode)
                {
                    case TreeSelectionMode.Independent:
                        HandleIndependentSelection(node, isSelected);
                        break;
                    case TreeSelectionMode.Cascading:
                        HandleCascadingSelection(node, isSelected);
                        break;
                    case TreeSelectionMode.Constrained:
                        HandleConstrainedSelection(node, isSelected);
                        break;
                }

                // 更新SelectedItems集合
                UpdateSelectedItemsCollection();
            }
            finally
            {
                _isUpdatingSelection = false;
            }
        }

        /// <summary>
        /// 独立选择模式处理。选中时跳过禁用节点（取消选择一律执行——已选中的禁用节点同样可被取消）。
        /// </summary>
        private void HandleIndependentSelection(TreeNode node, bool isSelected)
        {
            if (isSelected && !IsNodeSelectable(node)) return;

            node.IsSelected = isSelected;
        }

        /// <summary>
        /// 级联选择模式处理。禁用节点自身不参与选中（其后代仍按各自可选性参与级联）；
        /// 取消选择一律执行。
        /// </summary>
        private void HandleCascadingSelection(TreeNode node, bool isSelected)
        {
            // 设置当前节点状态
            if (!isSelected || IsNodeSelectable(node))
            {
                node.IsSelected = isSelected;
            }

            SelectAllDescendants(node, isSelected);

            // 更新父节点状态
            UpdateParentSelectionState(node.Parent);
        }

        /// <summary>
        /// 限制选择模式处理
        /// </summary>
        private void HandleConstrainedSelection(TreeNode node, bool isSelected)
        {
            switch (ConstrainedSelectionType)
            {
                case ConstrainedSelectionType.MaxCount:
                    HandleMaxCountConstraint(node, isSelected);
                    break;
                case ConstrainedSelectionType.LeafNodesOnly:
                    HandleLeafNodesOnlyConstraint(node, isSelected);
                    break;
                case ConstrainedSelectionType.SpecificLevel:
                    HandleSpecificLevelConstraint(node, isSelected);
                    break;
            }
        }

        /// <summary>
        /// 处理最大数量限制
        /// </summary>
        private void HandleMaxCountConstraint(TreeNode node, bool isSelected)
        {
            if (isSelected)
            {
                // 检查当前选中数量
                var currentSelectedCount = GetSelectedNodesCount();
                if (currentSelectedCount >= MaxSelectionCount)
                {
                    // 达到最大选择数量，不允许选择
                    return;
                }
            }

            node.IsSelected = isSelected;
        }

        /// <summary>
        /// 处理只能选择叶子节点的限制
        /// </summary>
        private void HandleLeafNodesOnlyConstraint(TreeNode node, bool isSelected)
        {
            if (isSelected && !node.IsLeaf)
            {
                // 非叶子节点不允许选择
                return;
            }

            node.IsSelected = isSelected;
        }

        /// <summary>
        /// 处理只能选择特定层级节点的限制
        /// </summary>
        private void HandleSpecificLevelConstraint(TreeNode node, bool isSelected)
        {
            if (isSelected && node.Level != SelectableSpecificLevel)
            {
                // 不是指定层级的节点不允许选择
                return;
            }

            node.IsSelected = isSelected;
        }

        /// <summary>
        /// 选择/取消选择所有后代节点（级联模式）。禁用节点不参与选中级联（其后代仍按自身可选性参与），
        /// 取消级联一律执行（禁用节点被选中时同样可被父节点取消）。
        /// </summary>
        private void SelectAllDescendants(TreeNode node, bool isSelected)
        {
            foreach (var child in node.Children)
            {
                if (!isSelected || IsNodeSelectable(child))
                {
                    child.IsSelected = isSelected;
                }

                SelectAllDescendants(child, isSelected);
            }
        }

        /// <summary>
        /// 更新父节点的选择状态（级联模式下使用）。禁用子节点不参与聚合——
        /// 仅按"可选子节点"判定全部选中/无人选中，避免禁用节点把父节点永久卡在未选中。
        /// </summary>
        private void UpdateParentSelectionState(TreeNode? parent)
        {
            if (parent == null) return;

            var selectableChildren = parent.Children.Where(IsNodeSelectable).ToList();

            // 检查所有可选子节点的选择状态
            bool allSelected = selectableChildren.Count > 0 && selectableChildren.All(c => c.IsSelected);
            bool anySelected = selectableChildren.Any(c => c.IsSelected);

            if (allSelected)
            {
                // 所有子节点都选中 → 父节点自动选中
                parent.IsSelected = true;
            }
            else if (!anySelected)
            {
                // 没有子节点选中 → 父节点取消选中
                parent.IsSelected = false;
            }
            // 部分子节点选中的情况：父节点保持当前状态

            // 递归更新父节点的父节点
            UpdateParentSelectionState(parent.Parent);
        }

        /// <summary>
        /// 获取当前选中的节点数量
        /// </summary>
        private int GetSelectedNodesCount()
        {
            return _flattenedNodes.Count(n => n.IsSelected);
        }

        /// <summary>
        /// 更新SelectedItems集合
        /// </summary>
        private void UpdateSelectedItemsCollection()
        {
            if (SelectedItems == null)
                SelectedItems = new ObservableCollection<object>();

            SelectedItems.Clear();

            foreach (var node in _flattenedNodes.Where(n => n.IsSelected))
            {
                if (node.Data != null)
                {
                    SelectedItems.Add(node.Data);
                }
            }
        }

        /// <summary>
        /// 检查节点是否可以选择
        /// </summary>
        public bool CanSelectNode(TreeNode node)
        {
            if (node?.Data == null) return false;
            if (node.IsSelected) return true; // 已选中的节点总是可以取消选择

            // 数据级禁用（IsSelectableMember / SelectablePredicate）与结构级约束（非叶/非目标层级）
            if (!IsNodeSelectable(node)) return false;

            if (SelectionMode == TreeSelectionMode.Constrained
                && ConstrainedSelectionType == ConstrainedSelectionType.MaxCount)
            {
                return GetSelectedNodesCount() < MaxSelectionCount;
            }

            return true;
        }

        /// <summary>
        /// 节点是否可选（**结构级 + 数据级**判定，不含随选择数量变化的状态约束）：
        /// 数据级 = <see cref="IsSelectableMember"/> 字段为 false 或 <see cref="SelectablePredicate"/> 返回 false；
        /// 结构级 = Constrained 模式下 <see cref="ConstrainedSelectionType.LeafNodesOnly"/>（非叶不可选）与
        /// <see cref="ConstrainedSelectionType.SpecificLevel"/>（非目标层级不可选）。
        /// <see cref="ConstrainedSelectionType.MaxCount"/> 属状态约束（随已选数量变化），不在此判定。
        /// <para>用途：勾选框可用性、禁用行文字置灰、点击拦截、全选/级联的参与域判定。
        /// 与 <see cref="CanSelectNode"/> 的区别：本方法不含"已选中可取消"与 MaxCount 计数放行。</para>
        /// </summary>
        public bool IsNodeSelectable(TreeNode node)
        {
            if (node?.Data == null) return false;
            if (!IsDataSelectable(node.Data)) return false;

            if (SelectionMode != TreeSelectionMode.Constrained) return true;

            return ConstrainedSelectionType switch
            {
                ConstrainedSelectionType.LeafNodesOnly => node.IsLeaf,
                ConstrainedSelectionType.SpecificLevel => node.Level == SelectableSpecificLevel,
                _ => true, // MaxCount = 状态约束，不构成结构级不可选
            };
        }

        /// <summary>数据级可选性判定：IsSelectableMember 字段 + SelectablePredicate 谓词（两者同时配置时 AND）。</summary>
        private bool IsDataSelectable(object data)
        {
            var member = IsSelectableMember;
            if (!string.IsNullOrWhiteSpace(member)
                && GetDataMemberValue(data, member) is bool flag && !flag)
            {
                return false;
            }

            var predicate = SelectablePredicate;
            if (predicate != null && !predicate(data)) return false;

            return true;
        }

        /// <summary>取数据对象成员值（支持一层路径，如 "Org.CanSelect"；成员缺失或不可读返回 null）。</summary>
        internal static object? GetDataMemberValue(object target, string path)
        {
            object? current = target;
            foreach (var segment in path.Split('.'))
            {
                if (current == null) return null;
                var prop = current.GetType().GetProperty(segment,
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (prop == null || !prop.CanRead) return null;
                current = prop.GetValue(current);
            }
            return current;
        }
        /// <summary>
        /// 程序化选择节点
        /// </summary>
        public void SelectNode(TreeNode node, bool isSelected = true)
        {
            if (CanSelectNode(node))
            {
                HandleNodeSelectionChanged(node, isSelected);
                
                // 触发选择变化事件
                OnItemCheckStatusChanged(node.Data!, isSelected);
                ItemCheckStatusChangedCommand?.Execute(node.Data);
                
                // 刷新UI
                RefreshSelectionVisualState();
            }
        }

        /// <summary>
        /// 程序化选择数据项
        /// </summary>
        public void SelectDataItem(object dataItem, bool isSelected = true)
        {
            if (_nodeMap.TryGetValue(dataItem, out var node))
            {
                SelectNode(node, isSelected);
            }
        }

        /// <summary>
        /// 清空所有选择
        /// </summary>
        public void ClearAllSelection()
        {
            _isUpdatingSelection = true;
            try
            {
                foreach (var node in _flattenedNodes)
                {
                    node.IsSelected = false;
                }
                
                SelectedItems?.Clear();
            }
            finally
            {
                _isUpdatingSelection = false;
            }
            
            RefreshSelectionVisualState();
        }

        /// <summary>
        /// 刷新选择的视觉状态
        /// </summary>
        private void RefreshSelectionVisualState()
        {
            // 刷新选择列的复选框状态
            RefreshSelectionColumnCheckboxes(false);
            RefreshRowAutomationStates();
        }

        /// <summary>
        /// 标记是否正在更新选择状态，防止递归调用
        /// </summary>
        private bool _isUpdatingSelection = false;
    }
}