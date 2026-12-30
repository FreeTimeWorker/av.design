using Av.Select;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AvGallery.Views.SelectDemo
{
    /// <summary>
    /// 示例数据项
    /// </summary>
    public class SampleDataItem : INotifyPropertyChanged
    {
        private int _id;
        private string _name = string.Empty;
        private string _description = string.Empty;
        private string _value = string.Empty;
        private bool _isSelected;
        private string _icon = string.Empty;
        private IBrush _iconColor = new SolidColorBrush(default(Color));

        public int Id
        {
            get => _id;
            set
            {
                if (_id != value)
                {
                    _id = value;
                    OnPropertyChanged(nameof(Id));
                }
            }
        }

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

        public string Description
        {
            get => _description;
            set
            {
                if (_description != value)
                {
                    _description = value;
                    OnPropertyChanged(nameof(Description));
                }
            }
        }

        public string Value
        {
            get => _value;
            set
            {
                if (_value != value)
                {
                    _value = value;
                    OnPropertyChanged(nameof(Value));
                }
            }
        }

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

        public string Icon
        {
            get => _icon;
            set
            {
                if (_icon != value)
                {
                    _icon = value;
                    OnPropertyChanged(nameof(Icon));
                }
            }
        }

        public IBrush IconColor
        {
            get => _iconColor;
            set
            {
                if (_iconColor != value)
                {
                    _iconColor = value;
                    OnPropertyChanged(nameof(IconColor));
                }
            }
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>
    /// Select 的帮助类，提供常用功能
    /// </summary>
    public static class SelectHelper
    {
        /// <summary>
        /// 创建示例数据
        /// </summary>
        /// <returns>示例数据集合（Icon 存图标名，由 IconKeyConverter 映射主题几何键，不依赖字体字形/emoji）</returns>
        public static ObservableCollection<SampleDataItem> CreateSampleData()
        {
            return new ObservableCollection<SampleDataItem>
        {
            new() { Id = 1, Name = "选项1", Value = "value1", Description = "这是第一个选项", Icon = "file", IconColor = ResolveThemeBrush("Av.Brush.Primary.500") },
            new() { Id = 2, Name = "选项2", Value = "value2", Description = "这是第二个选项", Icon = "image", IconColor = ResolveThemeBrush("Av.Brush.Success.500") },
            new() { Id = 3, Name = "选项3", Value = "value3", Description = "这是第三个选项", Icon = "music", IconColor = ResolveThemeBrush("Av.Brush.Warning.500") },
            new() { Id = 4, Name = "选项4", Value = "value4", Description = "这是第四个选项", Icon = "package", IconColor = ResolveThemeBrush("Av.Brush.Primary.700") },
            new() { Id = 5, Name = "选项5", Value = "value5", Description = "这是第五个选项", Icon = "settings", IconColor = ResolveThemeBrush("Av.Brush.Error.500") },
            new() { Id = 6, Name = "选项6", Value = "value6", Description = "这是第六个选项", Icon = "chart", IconColor = ResolveThemeBrush("Av.Brush.Primary.300") },
            new() { Id = 7, Name = "选项7", Value = "value7", Description = "这是第七个选项", Icon = "lock", IconColor = ResolveThemeBrush("Av.Brush.Neutral.500") },
            new() { Id = 8, Name = "选项8", Value = "value8", Description = "这是第八个选项", Icon = "star", IconColor = ResolveThemeBrush("Av.Brush.Primary.600") },
        };
        }

        /// <summary>从当前主题解析语义画刷，避免在演示数据里写死颜色。</summary>
        private static IBrush ResolveThemeBrush(string key)
        {
            if (Application.Current is { } app
                && app.TryFindResource(key, out var value)
                && value is IBrush brush)
            {
                return brush;
            }

            return new SolidColorBrush(default(Color));
        }

        /// <summary>
        /// 创建大量数据用于性能测试
        /// </summary>
        /// <param name="count">数据数量，默认10000</param>
        /// <returns>大数据集合</returns>
        public static ObservableCollection<SampleDataItem> CreateLargeDataSet(int count = 10000)
        {
            var items = new ObservableCollection<SampleDataItem>();
            var categories = new[] { "用户", "订单", "产品", "部门", "项目", "任务", "文档", "资源" };
            var adjectives = new[] { "重要的", "紧急的", "普通的", "临时的", "正式的", "测试的", "示例的", "标准的" };
            
            for (int i = 1; i <= count; i++)
            {
                var category = categories[i % categories.Length];
                var adjective = adjectives[(i / categories.Length) % adjectives.Length];
                
                items.Add(new SampleDataItem
                {
                    Id = i,
                    Name = $"{adjective}{category}{i:D6}",
                    Value = $"value_{i}",
                    Description = $"这是第{i}个{adjective}{category}，用于性能测试"
                });
            }

            return items;
        }

        /// <summary>
        /// 创建带有自定义数据的示例
        /// </summary>
        /// <param name="count">数据数量</param>
        /// <param name="prefix">名称前缀</param>
        /// <returns>示例数据集合</returns>
        public static ObservableCollection<SampleDataItem> CreateCustomSampleData(int count, string prefix = "选项")
        {
            var items = new ObservableCollection<SampleDataItem>();

            for (int i = 1; i <= count; i++)
            {
                items.Add(new SampleDataItem
                {
                    Id = i,
                    Name = $"{prefix}{i}",
                    Value = $"value{i}",
                    Description = $"这是第{i}个{prefix}"
                });
            }

            return items;
        }

        /// <summary>
        /// 验证选择状态是否一致
        /// </summary>
        /// <param name="control">Select 控件</param>
        /// <returns>是否一致</returns>
        public static bool ValidateSelectionConsistency(Select control)
        {
            if (!control.IsMultiSelect || control.SelectedItems == null)
                return true;

            // 检查所有选中项是否存在于数据源中
            if (control.ItemsSource != null)
            {
                var sourceItems = control.ItemsSource.Cast<object>().ToList();
                var invalidItems = control.SelectedItems.Where(item => !sourceItems.Contains(item)).ToList();

                if (invalidItems.Any())
                {
                    return false;
                }
            }

            // 检查选中值是否与选中项匹配
            if (control.SelectedValues != null)
            {
                var expectedCount = control.SelectedItems.Count;
                var actualCount = control.SelectedValues.Count;

                if (expectedCount != actualCount)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 配置Select的默认样式
        /// </summary>
        /// <param name="control">Select 控件</param>
        /// <param name="itemHeight">项目高度，默认32</param>
        /// <param name="fontSize">字体大小，默认14</param>
        public static void ApplyDefaultItemStyle(Select control, double itemHeight = 32.0, double fontSize = 14.0)
        {
            control.ItemHeight = itemHeight;
            control.ItemFontSize = fontSize;
            control.ItemFontWeight = FontWeight.Normal;
            control.ItemPadding = new Thickness(12, 6);
            control.ItemMargin = new Thickness(0, 1);

            // 颜色走主题语义令牌
            control.ItemBackground = new SolidColorBrush(default(Color));
            control.ItemHoverBackground = ResolveThemeBrush("Av.Brush.Primary.50");
            control.ItemForeground = ResolveThemeBrush("Av.Brush.Text.Primary");
        }

        /// <summary>
        /// 配置Select的紧凑样式
        /// </summary>
        /// <param name="control">Select 控件</param>
        public static void ApplyCompactItemStyle(Select control)
        {
            control.ItemHeight = 28.0;
            control.ItemFontSize = 12.0;
            control.ItemFontWeight = FontWeight.Normal;
            control.ItemPadding = new Thickness(8, 4);
            control.ItemMargin = new Thickness(0, 0);

            // 颜色走主题语义令牌
            control.ItemBackground = new SolidColorBrush(default(Color));
            control.ItemHoverBackground = ResolveThemeBrush("Av.Brush.Primary.50");
            control.ItemForeground = ResolveThemeBrush("Av.Brush.Text.Primary");
        }

        /// <summary>
        /// 配置Select的宽松样式
        /// </summary>
        /// <param name="control">Select 控件</param>
        public static void ApplySpacedItemStyle(Select control)
        {
            control.ItemHeight = 40.0;
            control.ItemFontSize = 16.0;
            control.ItemFontWeight = FontWeight.Normal;
            control.ItemPadding = new Thickness(16, 8);
            control.ItemMargin = new Thickness(0, 2);

            // 颜色走主题语义令牌
            control.ItemBackground = new SolidColorBrush(default(Color));
            control.ItemHoverBackground = ResolveThemeBrush("Av.Brush.Primary.50");
            control.ItemForeground = ResolveThemeBrush("Av.Brush.Text.Primary");
        }

        /// <summary>
        /// 性能测试工具
        /// </summary>
        public static class PerformanceHelper
        {
            /// <summary>
            /// 测试 Select 控件的加载性能
            /// </summary>
            /// <param name="control">Select 控件</param>
            /// <param name="dataSize">数据大小</param>
            /// <returns>加载时间（毫秒）</returns>
            public static long MeasureLoadTime(Select control, int dataSize)
            {
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                var testData = CreateLargeDataSet(dataSize);
                control.ItemsSource = testData;
                
                stopwatch.Stop();
                return stopwatch.ElapsedMilliseconds;
            }

            /// <summary>
            /// 测试筛选性能
            /// </summary>
            /// <param name="dataSize">数据大小</param>
            /// <param name="filterText">筛选文本</param>
            /// <returns>筛选时间（毫秒）</returns>
            public static long MeasureFilterTime(int dataSize, string filterText)
            {
                var testData = CreateLargeDataSet(dataSize);
                var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                
                var searchText = filterText.ToLowerInvariant().Trim();
                var filteredCount = testData.Count(item => 
                    item.Name.ToLowerInvariant().Contains(searchText));
                
                stopwatch.Stop();
                System.Diagnostics.Debug.WriteLine($"筛选 {dataSize} 项数据，找到 {filteredCount} 个匹配项");
                return stopwatch.ElapsedMilliseconds;
            }

            /// <summary>
            /// 内存使用情况监控
            /// </summary>
            /// <returns>当前内存使用量（MB）</returns>
            public static double GetMemoryUsageMB()
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                
                var bytes = GC.GetTotalMemory(false);
                return bytes / (1024.0 * 1024.0);
            }

            /// <summary>
            /// 生成性能报告
            /// </summary>
            /// <param name="control">Select 控件</param>
            /// <returns>性能报告文本</returns>
            public static string GeneratePerformanceReport(Select control)
            {
                var report = new System.Text.StringBuilder();
                report.AppendLine("=== Select 控件性能报告 ===");
                report.AppendLine($"生成时间: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                report.AppendLine();

                // 测试不同数据量的加载性能
                var testSizes = new[] { 100, 1000, 5000, 10000 };
                report.AppendLine("数据加载性能测试:");
                
                foreach (var size in testSizes)
                {
                    var loadTime = MeasureLoadTime(control, size);
                    report.AppendLine($"  {size:N0} 项数据: {loadTime} ms");
                }

                report.AppendLine();
                
                // 测试筛选性能
                report.AppendLine("筛选性能测试:");
                foreach (var size in testSizes)
                {
                    var filterTime = MeasureFilterTime(size, "测试");
                    report.AppendLine($"  {size:N0} 项数据筛选: {filterTime} ms");
                }

                report.AppendLine();
                report.AppendLine($"当前内存使用: {GetMemoryUsageMB():F2} MB");
                
                return report.ToString();
            }
        }
    }
}
