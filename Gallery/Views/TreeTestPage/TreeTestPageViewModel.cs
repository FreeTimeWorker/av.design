using AvGallery.ViewModels;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using Avalonia.Controls;
using Av.Tree;

namespace AvGallery.Views.TreeTestPage
{
    public class TreeTestPageViewModel : ViewModelBase
    {
        private string _selectedModeDescription = "独立选择模式：每个节点的选择状态完全独立";
        private TreeSelectionMode _currentSelectionMode = TreeSelectionMode.Independent;
        private int _maxSelectionCount = 3;
        private ConstrainedSelectionType _constrainedType = ConstrainedSelectionType.MaxCount;
        private int _specificLevel = 1;

        private SelectionModeOption _selectedModeOption;
        private ConstraintTypeOption _selectedConstraintOption;

        public ObservableCollection<TreeTestItem> TreeData { get; set; }
        public ObservableCollection<TreeTestItem> SelectedItems { get; set; } = new();

        /// <summary>
        /// 当前选择模式
        /// </summary>
        public TreeSelectionMode CurrentSelectionMode
        {
            get => _currentSelectionMode;
            set
            {
                _currentSelectionMode = value;
                OnPropertyChanged();
                UpdateModeDescription();
            }
        }

        /// <summary>
        /// 限制选择类型
        /// </summary>
        public ConstrainedSelectionType ConstrainedType
        {
            get => _constrainedType;
            set
            {
                _constrainedType = value;
                OnPropertyChanged();
                UpdateModeDescription();
            }
        }

        /// <summary>
        /// 最大选择数量
        /// </summary>
        public int MaxSelectionCount
        {
            get => _maxSelectionCount;
            set
            {
                _maxSelectionCount = value;
                OnPropertyChanged();
                UpdateModeDescription();
            }
        }

        /// <summary>
        /// 指定层级
        /// </summary>
        public int SpecificLevel
        {
            get => _specificLevel;
            set
            {
                _specificLevel = value;
                OnPropertyChanged();
                UpdateModeDescription();
            }
        }

        /// <summary>
        /// 当前模式描述
        /// </summary>
        public string SelectedModeDescription
        {
            get => _selectedModeDescription;
            set
            {
                _selectedModeDescription = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选中的模式选项
        /// </summary>
        public SelectionModeOption SelectedModeOption
        {
            get => _selectedModeOption;
            set
            {
                _selectedModeOption = value;
                CurrentSelectionMode = value.Mode;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选中的限制类型选项
        /// </summary>
        public ConstraintTypeOption SelectedConstraintOption
        {
            get => _selectedConstraintOption;
            set
            {
                _selectedConstraintOption = value;
                ConstrainedType = value.Type;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 选择模式选项
        /// </summary>
        public ObservableCollection<SelectionModeOption> SelectionModeOptions { get; } = new()
        {
            new("独立选择", TreeSelectionMode.Independent, "每个节点选择状态完全独立"),
            new("级联选择", TreeSelectionMode.Cascading, "父子节点选择状态相互关联"),
            new("限制选择", TreeSelectionMode.Constrained, "对选择数量或范围有限制")
        };

        /// <summary>
        /// 限制类型选项
        /// </summary>
        public ObservableCollection<ConstraintTypeOption> ConstraintTypeOptions { get; } = new()
        {
            new("最大数量", ConstrainedSelectionType.MaxCount, "限制最大选择数量"),
            new("仅叶子节点", ConstrainedSelectionType.LeafNodesOnly, "只能选择叶子节点"),
            new("特定层级", ConstrainedSelectionType.SpecificLevel, "只能选择指定层级的节点")
        };

        public TreeTestPageViewModel()
        {
            TreeData = CreateSampleTreeData();
            
            // 初始化选择项
            _selectedModeOption = SelectionModeOptions[0];
            _selectedConstraintOption = ConstraintTypeOptions[0];
            
            UpdateModeDescription();
        }

        private ObservableCollection<TreeTestItem> CreateSampleTreeData()
        {
            return new ObservableCollection<TreeTestItem>
            {
                // 根节点 - 第0层
                new TreeTestItem { Id = "1", ParentId = null, Name = "项目管理", Description = "项目管理系统" },
                new TreeTestItem { Id = "2", ParentId = null, Name = "用户管理", Description = "用户管理系统" },
                new TreeTestItem { Id = "3", ParentId = null, Name = "系统设置", Description = "系统设置管理" },

                // 第1层节点
                new TreeTestItem { Id = "11", ParentId = "1", Name = "项目列表", Description = "查看所有项目" },
                new TreeTestItem { Id = "12", ParentId = "1", Name = "项目创建", Description = "创建新项目" },
                new TreeTestItem { Id = "13", ParentId = "1", Name = "项目统计", Description = "项目统计报表" },

                new TreeTestItem { Id = "21", ParentId = "2", Name = "用户列表", Description = "查看所有用户" },
                new TreeTestItem { Id = "22", ParentId = "2", Name = "角色管理", Description = "管理用户角色" },
                new TreeTestItem { Id = "23", ParentId = "2", Name = "权限管理", Description = "管理用户权限" },

                new TreeTestItem { Id = "31", ParentId = "3", Name = "基础设置", Description = "系统基础配置" },
                new TreeTestItem { Id = "32", ParentId = "3", Name = "安全设置", Description = "系统安全配置" },

                // 第2层节点（叶子节点）
                new TreeTestItem { Id = "111", ParentId = "11", Name = "进行中项目", Description = "正在进行的项目" },
                new TreeTestItem { Id = "112", ParentId = "11", Name = "已完成项目", Description = "已经完成的项目" },
                new TreeTestItem { Id = "113", ParentId = "11", Name = "暂停项目", Description = "暂时停止的项目" },

                new TreeTestItem { Id = "221", ParentId = "22", Name = "管理员", Description = "系统管理员" },
                new TreeTestItem { Id = "222", ParentId = "22", Name = "项目经理", Description = "项目管理人员" },
                new TreeTestItem { Id = "223", ParentId = "22", Name = "开发人员", Description = "软件开发人员" },
                new TreeTestItem { Id = "224", ParentId = "22", Name = "测试人员", Description = "软件测试人员" },
            };
        }

        private void UpdateModeDescription()
        {
            SelectedModeDescription = CurrentSelectionMode switch
            {
                TreeSelectionMode.Independent => "独立选择模式：每个节点的选择状态完全独立，互不影响",
                TreeSelectionMode.Cascading => "级联选择模式：选中父节点会自动选中所有子节点，取消父节点会自动取消所有子节点",
                TreeSelectionMode.Constrained => ConstrainedType switch
                {
                    ConstrainedSelectionType.MaxCount => $"限制选择模式 - 最大数量：最多只能选择 {MaxSelectionCount} 个节点",
                    ConstrainedSelectionType.LeafNodesOnly => "限制选择模式 - 仅叶子节点：只能选择没有子节点的叶子节点",
                    ConstrainedSelectionType.SpecificLevel => $"限制选择模式 - 特定层级：只能选择第 {SpecificLevel} 层级的节点",
                    _ => "限制选择模式"
                },
                _ => "未知模式"
            };
        }
    }

    public class TreeTestItem : INotifyPropertyChanged
    {
        private bool _isSelected;

        public string Id { get; set; } = string.Empty;
        public string? ParentId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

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
    /// 选择模式选项
    /// </summary>
    public record SelectionModeOption(string Name, TreeSelectionMode Mode, string Description);

    /// <summary>
    /// 限制类型选项
    /// </summary>
    public record ConstraintTypeOption(string Name, ConstrainedSelectionType Type, string Description);
}
