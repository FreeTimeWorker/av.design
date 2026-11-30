using System;
using System.Collections.Generic;
using AvGallery.Views.AlertDemo;
using AvGallery.Views.AnimationDemo;
using AvGallery.Views.BreadcrumbDemo;
using AvGallery.Views.ButtonDemo;
using AvGallery.Views.CardDemo;
using AvGallery.Views.CheckBoxDemo;
using AvGallery.Views.DataGridDemo;
using AvGallery.Views.DatePickerDemo;
using AvGallery.Views.DateRangePickerDemo;
using AvGallery.Views.DateTimePickerDemo;
using AvGallery.Views.DialogDemo;
using AvGallery.Views.DividerDemo;
using AvGallery.Views.DrawerDemo;
using AvGallery.Views.DropdownDemo;
using AvGallery.Views.EmptyDemo;
using AvGallery.Views.FormItemDemo;
using AvGallery.Views.LoadingDemo;
using AvGallery.Views.MarkerDemo;
using AvGallery.Views.NavMenuDemo;
using AvGallery.Views.NewFormDemo;
using AvGallery.Views.NotificationDemo;
using AvGallery.Views.NumberInputDemo;
using AvGallery.Views.PaginationDemo;
using AvGallery.Views.ProgressDemo;
using AvGallery.Views.RadioButtonDemo;
using AvGallery.Views.SelectDemo;
using AvGallery.Views.SelectTableDemo;
using AvGallery.Views.SelectTreeDemo;
using AvGallery.Views.SkeletonDemo;
using AvGallery.Views.SliderDemo;
using AvGallery.Views.SpaceDemo;
using AvGallery.Views.StepsDemo;
using AvGallery.Views.SwitchDemo;
using AvGallery.Views.TabsDemo;
using AvGallery.Views.TextBoxDemo;
using AvGallery.Views.ThemeDemo;
using AvGallery.Views.ThemeEditor;
using AvGallery.Views.ThemePreview;
using AvGallery.Views.TimePickerDemo;
using AvGallery.Views.ToastDemo;
using AvGallery.Views.TooltipDemo;
using AvGallery.Views.TopMenuDemo;
using AvGallery.Views.TreeDemo;
using AvGallery.Views.TreeTestPage;

namespace AvGallery.RouteConfig
{
    /// <summary>
    /// 路由 → 页面 ViewModel 工厂表。ViewModel 一律进程内单例（NavigationService.InitializeRoutes 缓存），
    /// 故页面状态在切换间保留，与作者工作台行为一致。
    /// </summary>
    public static class RouteRegistry
    {
        public static Dictionary<string, Func<object>> GetRouteFactories()
        {
            return new Dictionary<string, Func<object>>
            {
                // ---- 基础组件 ----
                { Routes.ButtonDemo, () => new ButtonDemoViewModel() },
                { Routes.CheckBoxDemo, () => new CheckBoxDemoViewModel(App.NavigationService) },
                { Routes.RadioButtonDemo, () => new RadioButtonDemoViewModel(App.NavigationService) },
                { Routes.SwitchDemo, () => new SwitchDemoViewModel(App.NavigationService) },
                { Routes.TextBoxDemo, () => new TextBoxDemoViewModel(App.NavigationService) },
                { Routes.NumberInputDemo, () => new NumberInputDemoViewModel(App.NavigationService) },
                { Routes.SliderDemo, () => new SliderDemoViewModel(App.NavigationService) },

                // ---- 数据与表单 ----
                { Routes.SelectDemo, () => new SelectDemoViewModel() },
                { Routes.SelectTableDemo, () => new SelectTableDemoViewModel() },
                { Routes.SelectTreeDemo, () => new SelectTreeDemoViewModel() },
                { Routes.DataGridDemo, () => new DataGridDemoViewModel(App.NavigationService) },
                { Routes.PaginationDemo, () => new PaginationDemoViewModel(App.NavigationService) },
                { Routes.TreeDemo, () => new TreeDemoViewModel(App.NavigationService) },
                { Routes.TreeTestPage, () => new TreeTestPageViewModel() },
                { Routes.FormItemDemo, () => new FormItemDemoViewModel(App.NavigationService) },
                { Routes.NewFormDemo, () => new NewFormDemoViewModel(App.NavigationService) },

                // ---- 时间选择 ----
                { Routes.DatePickerDemo, () => new DatePickerDemoViewModel(App.NavigationService) },
                { Routes.TimePickerDemo, () => new TimePickerDemoViewModel(App.NavigationService) },
                { Routes.DateTimePickerDemo, () => new DateTimePickerDemoViewModel(App.NavigationService) },
                { Routes.DateRangePickerDemo, () => new DateRangePickerDemoViewModel(App.NavigationService) },

                // ---- 反馈组件 ----
                { Routes.TooltipDemo, () => new TooltipDemoViewModel(App.NavigationService) },
                { Routes.ToastDemo, () => new ToastDemoViewModel(App.NavigationService) },
                { Routes.DialogDemo, () => new DialogDemoViewModel(App.NavigationService) },
                { Routes.DrawerDemo, () => new DrawerDemoViewModel(App.NavigationService) },
                { Routes.ProgressDemo, () => new ProgressDemoViewModel(App.NavigationService) },
                { Routes.SkeletonDemo, () => new SkeletonDemoViewModel(App.NavigationService) },
                { Routes.EmptyDemo, () => new EmptyDemoViewModel(App.NavigationService) },
                { Routes.LoadingDemo, () => new LoadingDemoViewModel(App.NavigationService) },
                { Routes.NotificationDemo, () => new NotificationDemoViewModel() },

                // ---- 导航组件 ----
                { Routes.DropdownDemo, () => new DropdownDemoViewModel(App.NavigationService) },
                { Routes.NavMenuDemo, () => new NavMenuDemoViewModel(App.NavigationService) },
                { Routes.TopMenuDemo, () => new TopMenuDemoViewModel(App.NavigationService) },
                { Routes.TabsDemo, () => new TabsDemoViewModel(App.NavigationService) },
                { Routes.BreadcrumbDemo, () => new BreadcrumbDemoViewModel(App.NavigationService) },
                { Routes.StepsDemo, () => new StepsDemoViewModel(App.NavigationService) },

                // ---- 展示组件 ----
                { Routes.CardDemo, () => new CardDemoViewModel(App.NavigationService) },
                { Routes.MarkerDemo, () => new MarkerDemoViewModel(App.NavigationService) },
                { Routes.DividerDemo, () => new DividerDemoViewModel(App.NavigationService) },
                { Routes.SpaceDemo, () => new SpaceDemoViewModel(App.NavigationService) },
                { Routes.AlertDemo, () => new AlertDemoViewModel(App.NavigationService) },

                // ---- 主题与动画 ----
                { Routes.ThemeEditorDemo, () => new ThemeEditorViewModel() },
                { Routes.AnimationDemo, () => new AnimationDemoViewModel(App.NavigationService) },
                { Routes.ThemeDemo, () => new ThemeDemoViewModel() },
            };
        }
    }
}
