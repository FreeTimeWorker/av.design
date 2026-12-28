using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace Av.Tree
{
    /// <summary>
    /// 树节点包装类，用于包装原始数据并添加树形结构相关属性
    /// </summary>
    public class TreeNode : INotifyPropertyChanged
    {
        private bool _isExpanded;
        private bool _isVisible = true;
        private bool _isSelected;

        /// <summary>
        /// 原始数据对象
        /// </summary>
        public object? Data { get; set; }

        /// <summary>
        /// 节点ID
        /// </summary>
        public object? Id { get; set; }

        /// <summary>
        /// 父节点ID
        /// </summary>
        public object? ParentId { get; set; }

        /// <summary>
        /// 父节点引用
        /// </summary>
        public TreeNode? Parent { get; set; }

        /// <summary>
        /// 子节点集合
        /// </summary>
        public ObservableCollection<TreeNode> Children { get; } = new();

        /// <summary>
        /// 节点层级（从0开始）
        /// </summary>
        public int Level { get; set; }

        /// <summary>
        /// 是否展开
        /// </summary>
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded != value)
                {
                    _isExpanded = value;
                    OnPropertyChanged(nameof(IsExpanded));
                    UpdateChildrenVisibility();
                }
            }
        }

        /// <summary>
        /// 是否可见（受父节点展开状态影响）
        /// </summary>
        public bool IsVisible
        {
            get => _isVisible;
            set
            {
                if (_isVisible != value)
                {
                    _isVisible = value;
                    OnPropertyChanged(nameof(IsVisible));
                }
            }
        }

        /// <summary>
        /// 是否被选中
        /// </summary>
        public bool IsSelected
        {
            get => _isSelected;
            set
            {
                if (_isSelected != value)
                {
                    _isSelected = value;
                    OnPropertyChanged(nameof(IsSelected));
                }
            }
        }

        /// <summary>
        /// 是否有子节点
        /// </summary>
        public bool HasChildren => Children.Count > 0;

        /// <summary>
        /// 是否为叶子节点（没有子节点）
        /// </summary>
        public bool IsLeaf => !HasChildren;

        /// <summary>
        /// 是否为根节点
        /// </summary>
        public bool IsRoot => Parent == null;

        /// <summary>节点属性变化通知（<see cref="INotifyPropertyChanged"/> 实现）。只在
        /// <see cref="IsExpanded"/>、<see cref="IsVisible"/>、<see cref="IsSelected"/> 三个属性真正变化时触发，
        /// 属性名即对应的属性名；<see cref="Children"/> 集合内容变化、以及 <see cref="Data"/>、<see cref="Id"/>、
        /// <see cref="ParentId"/>、<see cref="Parent"/>、<see cref="Level"/> 等普通自动属性赋值均不触发。</summary>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>
        /// 触发 <see cref="PropertyChanged"/> 事件，通知指定属性已变更。
        /// </summary>
        /// <param name="propertyName">发生变化的属性名。</param>
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// 更新子节点的可见性
        /// </summary>
        private void UpdateChildrenVisibility()
        {
            foreach (var child in Children)
            {
                child.IsVisible = IsExpanded && IsVisible;
                if (!IsExpanded)
                {
                    // 如果当前节点折叠，所有后代节点都不可见
                    child.UpdateChildrenVisibility();
                }
            }
        }

        /// <summary>
        /// 切换展开/折叠状态
        /// </summary>
        public void ToggleExpanded()
        {
            IsExpanded = !IsExpanded;
        }

        /// <summary>
        /// 展开所有子节点
        /// </summary>
        public void ExpandAll()
        {
            IsExpanded = true;
            foreach (var child in Children)
            {
                child.ExpandAll();
            }
        }

        /// <summary>
        /// 折叠所有子节点
        /// </summary>
        public void CollapseAll()
        {
            IsExpanded = false;
            foreach (var child in Children)
            {
                child.CollapseAll();
            }
        }

        /// <summary>
        /// 获取所有可见的后代节点（平铺列表）
        /// </summary>
        public List<TreeNode> GetVisibleDescendants()
        {
            var result = new List<TreeNode>();
            
            foreach (var child in Children)
            {
                if (child.IsVisible)
                {
                    result.Add(child);
                    result.AddRange(child.GetVisibleDescendants());
                }
            }
            
            return result;
        }

        /// <summary>
        /// 获取节点路径（从根节点到当前节点的路径）
        /// </summary>
        public List<TreeNode> GetPath()
        {
            var path = new List<TreeNode>();
            var current = this;
            
            while (current != null)
            {
                path.Insert(0, current);
                current = current.Parent;
            }
            
            return path;
        }
    }
}