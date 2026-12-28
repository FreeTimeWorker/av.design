using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using ShapesPath = Avalonia.Controls.Shapes.Path;

namespace Av.Tree
{
    public partial class Tree
    {
        private void BuildTreeStructure()
        {
            _rootNodes.Clear();
            _flattenedNodes.Clear();
            _nodeMap.Clear();

            if (ItemsSource == null) return;

            var allNodes = new List<TreeNode>();
            var nodeDict = new Dictionary<object, TreeNode>();

            // 第一步：为每个数据项创建TreeNode
            foreach (var item in ItemsSource)
            {
                var node = CreateTreeNode(item);
                if (node != null)
                {
                    allNodes.Add(node);
                    if (node.Id != null)
                    {
                        nodeDict[node.Id] = node;
                        _nodeMap[item] = node;
                    }
                }
            }

            // 第二步：建立父子关系
            foreach (var node in allNodes)
            {
                if (node.ParentId != null && nodeDict.TryGetValue(node.ParentId, out var parent))
                {
                    parent.Children.Add(node);
                    node.Parent = parent;
                    node.Level = parent.Level + 1;
                }
                else
                {
                    // 没有父节点的是根节点
                    _rootNodes.Add(node);
                    node.Level = 0;
                }
            }

            // 第三步：设置初始展开状态
            foreach (var rootNode in _rootNodes)
            {
                if (ExpandAll)
                {
                    rootNode.ExpandAll();
                }
                else
                {
                    rootNode.IsExpanded = false;
                }
            }

            // 第四步：生成平铺列表
            RefreshFlattenedNodes();
        }

        /// <summary>
        /// 创建树节点
        /// </summary>
        private TreeNode? CreateTreeNode(object item)
        {
            if (item == null) return null;

            var itemType = item.GetType();
            var idProperty = itemType.GetProperty(IdField);
            var parentIdProperty = itemType.GetProperty(ParentIdField);

            var node = new TreeNode
            {
                Data = item,
                Id = idProperty?.GetValue(item),
                ParentId = parentIdProperty?.GetValue(item),
                IsExpanded = ExpandAll
            };

            return node;
        }

        /// <summary>
        /// 刷新平铺节点列表
        /// </summary>
        private void RefreshFlattenedNodes()
        {
            _flattenedNodes.Clear();
            
            foreach (var rootNode in _rootNodes)
            {
                AddNodeToFlattenedList(rootNode);
            }
        }

        /// <summary>
        /// 递归添加节点到平铺列表
        /// </summary>
        private void AddNodeToFlattenedList(TreeNode node)
        {
            _flattenedNodes.Add(node);
            
            if (node.IsExpanded)
            {
                foreach (var child in node.Children)
                {
                    AddNodeToFlattenedList(child);
                }
            }
        }

        /// <summary>
        /// ExpandAll属性变化处理
        /// </summary>
        private void OnExpandAllChanged()
        {
            if (_rootNodes.Count == 0) return;

            foreach (var rootNode in _rootNodes)
            {
                if (ExpandAll)
                {
                    rootNode.ExpandAll();
                }
                else
                {
                    rootNode.CollapseAll();
                }
            }

            RefreshFlattenedNodes();
            RenderRows();
        }

        /// <summary>
        /// 切换节点展开/折叠状态
        /// </summary>
        public void ToggleNodeExpansion(TreeNode node)
        {
            node.ToggleExpanded();
            RefreshFlattenedNodes();
            RenderRows();
        }

        /// <summary>
        /// 创建树形展开/折叠图标
        /// </summary>
        private Control CreateTreeIcon(bool isExpanded, bool isHovered = false)
        {
            var geometry = isExpanded ? CollapseGeometry : ExpandGeometry;
            IBrush iconColor;

            if (isHovered)
            {
                iconColor = TreeIconHoverBrush ??
                           (Application.Current?.FindResource("SystemAccentColor") as IBrush) ??
                           new SolidColorBrush(Color.FromRgb(0, 120, 215));
            }
            else
            {
                iconColor = TreeIconBrush ??
                           GetEffectiveBodyForeground() ??
                           (Application.Current?.FindResource("SystemControlForegroundBaseHighBrush") as IBrush) ??
                           Brushes.Gray;
            }

            var iconPath = new ShapesPath
            {
                Data = geometry,
                Fill = iconColor,
                Stroke = null,
                StrokeThickness = 0,
                Stretch = Stretch.Uniform
            };

            // 用 Viewbox 包装，提供更好的对齐控制
            var viewbox = new Viewbox
            {
                Child = iconPath,
                Width = TreeIconSize,
                Height = TreeIconSize,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                // 微调位置
                Margin = new Thickness(0, -0.5, 0, 0.5) // 细微向上调整
            };

            return viewbox;
        }
    }
}
