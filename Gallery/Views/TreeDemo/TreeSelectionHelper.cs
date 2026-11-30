using Avalonia;
using Av.Tree;
using System.Collections.ObjectModel;
using System.ComponentModel;

namespace AvGallery.Views.TreeDemo
{
    /// <summary>
    /// 树形数据项示例
    /// </summary>
    public class TreeDataItem : INotifyPropertyChanged
    {
        private string _name = string.Empty;
        private bool _isSelected;

        public int Id { get; set; }
        public int? ParentId { get; set; }
        
        public string Name
        {
            get => _name;
            set
            {
                if (_name != value)
                {
                    _name = value;
                    OnPropertyChanged(nameof(Name));
                }
            }
        }

        public string Description { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;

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

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    /// <summary>
    /// 树形选择模式帮助类
    /// </summary>
    public static class TreeSelectionHelper
    {
        /// <summary>
        /// 创建示例树形数据
        /// </summary>
        public static ObservableCollection<TreeDataItem> CreateSampleTreeData()
        {
            return new ObservableCollection<TreeDataItem>
            {
                // 根节点
                new() { Id = 1, ParentId = null, Name = "项目管理", Description = "项目管理系统", Category = "管理" },
                new() { Id = 2, ParentId = null, Name = "用户管理", Description = "用户管理系统", Category = "管理" },
                new() { Id = 3, ParentId = null, Name = "系统设置", Description = "系统设置管理", Category = "设置" },

                // 项目管理子节点
                new() { Id = 11, ParentId = 1, Name = "项目列表", Description = "查看所有项目", Category = "查看" },
                new() { Id = 12, ParentId = 1, Name = "项目创建", Description = "创建新项目", Category = "操作" },
                new() { Id = 13, ParentId = 1, Name = "项目统计", Description = "项目统计报表", Category = "报表" },

                // 项目列表子节点
                new() { Id = 111, ParentId = 11, Name = "进行中项目", Description = "正在进行的项目", Category = "状态" },
                new() { Id = 112, ParentId = 11, Name = "已完成项目", Description = "已经完成的项目", Category = "状态" },
                new() { Id = 113, ParentId = 11, Name = "暂停项目", Description = "暂时停止的项目", Category = "状态" },

                // 用户管理子节点
                new() { Id = 21, ParentId = 2, Name = "用户列表", Description = "查看所有用户", Category = "查看" },
                new() { Id = 22, ParentId = 2, Name = "角色管理", Description = "管理用户角色", Category = "管理" },
                new() { Id = 23, ParentId = 2, Name = "权限管理", Description = "管理用户权限", Category = "管理" },

                // 角色管理子节点
                new() { Id = 221, ParentId = 22, Name = "管理员", Description = "系统管理员", Category = "角色" },
                new() { Id = 222, ParentId = 22, Name = "项目经理", Description = "项目管理人员", Category = "角色" },
                new() { Id = 223, ParentId = 22, Name = "开发人员", Description = "软件开发人员", Category = "角色" },
                new() { Id = 224, ParentId = 22, Name = "测试人员", Description = "软件测试人员", Category = "角色" },

                // 系统设置子节点
                new() { Id = 31, ParentId = 3, Name = "基础设置", Description = "系统基础配置", Category = "配置" },
                new() { Id = 32, ParentId = 3, Name = "安全设置", Description = "系统安全配置", Category = "配置" },
                new() { Id = 33, ParentId = 3, Name = "备份设置", Description = "数据备份配置", Category = "配置" },
            };
        }

        /// <summary>
        /// 配置独立选择模式
        /// </summary>
        public static void ConfigureIndependentSelection(Tree tree)
        {
            tree.SelectionMode = TreeSelectionMode.Independent;
            tree.IsMultiple = true;
        }

        /// <summary>
        /// 配置级联选择模式
        /// </summary>
        public static void ConfigureCascadingSelection(Tree tree)
        {
            tree.SelectionMode = TreeSelectionMode.Cascading;
            tree.IsMultiple = true;
        }

        /// <summary>
        /// 配置限制选择模式 - 最大数量限制
        /// </summary>
        public static void ConfigureMaxCountConstraint(Tree tree, int maxCount = 3)
        {
            tree.SelectionMode = TreeSelectionMode.Constrained;
            tree.ConstrainedSelectionType = ConstrainedSelectionType.MaxCount;
            tree.MaxSelectionCount = maxCount;
            tree.IsMultiple = true;
        }

        /// <summary>
        /// 配置限制选择模式 - 只能选择叶子节点
        /// </summary>
        public static void ConfigureLeafNodesOnlyConstraint(Tree tree)
        {
            tree.SelectionMode = TreeSelectionMode.Constrained;
            tree.ConstrainedSelectionType = ConstrainedSelectionType.LeafNodesOnly;
            tree.IsMultiple = true;
        }

        /// <summary>
        /// 配置限制选择模式 - 只能选择特定层级
        /// </summary>
        public static void ConfigureSpecificLevelConstraint(Tree tree, int level = 1)
        {
            tree.SelectionMode = TreeSelectionMode.Constrained;
            tree.ConstrainedSelectionType = ConstrainedSelectionType.SpecificLevel;
            tree.SelectableSpecificLevel = level;
            tree.IsMultiple = true;
        }

        /// <summary>
        /// 配置单选模式（仍使用限制选择类型）
        /// </summary>
        public static void ConfigureSingleSelection(Tree tree)
        {
            tree.IsMultiple = false;
            tree.SelectionMode = TreeSelectionMode.Constrained;
            tree.ConstrainedSelectionType = ConstrainedSelectionType.MaxCount;
            tree.MaxSelectionCount = 1;
        }
    }
}