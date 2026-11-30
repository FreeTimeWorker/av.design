using Avalonia.Controls;
using Av.Tree;
using AvGallery.Views.TreeDemo;

namespace AvGallery.Views.TreeTestPage
{
    public partial class TreeTestPageView : UserControl
    {
        public TreeTestPageView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
        {
            // 可以在这里添加一些初始化逻辑
            if (DataContext is TreeTestPageViewModel viewModel)
            {
                // 设置默认选择模式
                ConfigureTreeForCurrentMode();
            }
        }

        /// <summary>
        /// 根据当前模式配置树形组件（示例代码）
        /// </summary>
        private void ConfigureTreeForCurrentMode()
        {
            if (DataContext is not TreeTestPageViewModel vm) return;
        }
    }
}
