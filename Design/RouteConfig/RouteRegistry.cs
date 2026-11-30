using Design.Views.FilePage;
using Design.Views.FontTest;
using Design.Views.Home;
using Design.Views.Profile;
using Design.Views.Settings;
using Design.Views.SubPage;
using Design.Views.DataCenter;
using System;
using System.Collections.Generic;
using Design.Views.TreeTestPage;
using Design.Views.EmptyPage;
using Design.Views.SelectDemo;
using Design.Views.DataGridDemo;
using Design.Views.PaginationDemo;
using Design.Views.ThemePreview;
using Design.Views.TextBoxDemo;
using Design.Views.AnimationDemo;
using Design.Views.FormItemDemo;
using Design.Views.NewFormDemo;
using Design.RouteConfig;
using Design.Views.ThemeDemo;
using Design.Views.TreeDemo;
using Design.Views.ButtonDemo;
using Design.Views.CheckBoxDemo;
using Design.Views.RadioButtonDemo;
using Design.Views.NumberInputDemo;
using Design.Views.SliderDemo;
using Design.Views.DatePickerDemo;
using Design.Views.SwitchDemo;
using Design.Views.TimePickerDemo;
using Design.Views.DateTimePickerDemo;
using Design.Views.DateRangePickerDemo;
using Design.Views.TooltipDemo;
using Design.Views.ToastDemo;
using Design.Views.DialogDemo;
using Design.Views.DrawerDemo;
using Design.Views.ProgressDemo;
using Design.Views.SkeletonDemo;
using Design.Views.NotificationDemo;
using Design.Views.EmptyDemo;
using Design.Views.LoadingDemo;
using Design.Views.DropdownDemo;
using Design.Views.NavMenuDemo;
using Design.Views.TabsDemo;
using Design.Views.BreadcrumbDemo;
using Design.Views.StepsDemo;
using Design.Views.TopMenuDemo;
using Design.Views.CardDemo;
using Design.Views.MarkerDemo;
using Design.Views.DividerDemo;
using Design.Views.SpaceDemo;
using Design.Views.AlertDemo;
using Design.Views.SelectTableDemo;
using Design.Views.SelectTreeDemo;
using Design.Views.ThemeEditor;

namespace Design.RouteConfig
{
    public static class RouteRegistry
    {
        public static Dictionary<string, Func<object>> GetRouteFactories()
        {
            return new Dictionary<string, Func<object>>
            {
                { Routes.FilePage, () => new FilePageViewModel() },
                { Routes.Settings, () => new SettingsViewModel() },
                { Routes.FontTest, () => new FontTestViewModel(App.NavigationService) },
                { Routes.Home, () => new HomeViewModel() },
                { Routes.Profile, () => new ProfileViewModel() },
                { Routes.SubPage, () => new SubPageViewModel() },
                { Routes.DataCenter, () => new DataCenterViewModel() },
                { Routes.DataCenterTreeTest, () => new TreeTestPageViewModel() },
                { Routes.DataCenterEmpty, () => new EmptyPageViewModel() },
                { Routes.SelectDemo, () => new SelectDemoViewModel() },
                { Routes.SelectTableDemo, () => new SelectTableDemoViewModel() },
                { Routes.SelectTreeDemo, () => new SelectTreeDemoViewModel() },
                { Routes.DataGridDemo, () => new DataGridDemoViewModel(App.NavigationService) },
                { Routes.PaginationDemo, () => new PaginationDemoViewModel(App.NavigationService) },
                { Routes.TextBoxDemo, () => new TextBoxDemoViewModel(App.NavigationService) },
                { Routes.AnimationDemo, () => new AnimationDemoViewModel(App.NavigationService) },
                { Routes.FormItemDemo, () => new FormItemDemoViewModel(App.NavigationService) },
                { Routes.NewFormDemo, () => new NewFormDemoViewModel(App.NavigationService) },
                { Routes.ThemeDemo, () => new ThemeDemoViewModel() },
                { Routes.ThemeEditorDemo, () => new ThemeEditorViewModel() },
                { Routes.ButtonDemo, () => new ButtonDemoViewModel() },
                { Routes.TreeDemo, () => new TreeDemoViewModel(App.NavigationService) },
                { Routes.CheckBoxDemo, () => new CheckBoxDemoViewModel(App.NavigationService) },
                { Routes.RadioButtonDemo, () => new RadioButtonDemoViewModel(App.NavigationService) },
                { Routes.NumberInputDemo, () => new NumberInputDemoViewModel(App.NavigationService) },
                { Routes.SliderDemo, () => new SliderDemoViewModel(App.NavigationService) },
                { Routes.DatePickerDemo, () => new DatePickerDemoViewModel(App.NavigationService) },
                { Routes.SwitchDemo, () => new SwitchDemoViewModel(App.NavigationService) },
                { Routes.TimePickerDemo, () => new TimePickerDemoViewModel(App.NavigationService) },
                { Routes.DateTimePickerDemo, () => new DateTimePickerDemoViewModel(App.NavigationService) },
                { Routes.DateRangePickerDemo, () => new DateRangePickerDemoViewModel(App.NavigationService) },
                { Routes.TooltipDemo, () => new TooltipDemoViewModel(App.NavigationService) },
                { Routes.ToastDemo, () => new ToastDemoViewModel(App.NavigationService) },
                { Routes.DialogDemo, () => new DialogDemoViewModel(App.NavigationService) },
                { Routes.DrawerDemo, () => new DrawerDemoViewModel(App.NavigationService) },
                { Routes.ProgressDemo, () => new ProgressDemoViewModel(App.NavigationService) },
                { Routes.SkeletonDemo, () => new SkeletonDemoViewModel(App.NavigationService) },
                { Routes.NotificationDemo, () => new NotificationDemoViewModel() },
                { Routes.EmptyDemo, () => new EmptyDemoViewModel(App.NavigationService) },
                { Routes.LoadingDemo, () => new LoadingDemoViewModel(App.NavigationService) },
                { Routes.DropdownDemo, () => new DropdownDemoViewModel(App.NavigationService) },
                { Routes.NavMenuDemo, () => new NavMenuDemoViewModel(App.NavigationService) },
                { Routes.TabsDemo, () => new TabsDemoViewModel(App.NavigationService) },
                { Routes.BreadcrumbDemo, () => new BreadcrumbDemoViewModel(App.NavigationService) },
                { Routes.StepsDemo, () => new StepsDemoViewModel(App.NavigationService) },
                { Routes.TopMenuDemo, () => new TopMenuDemoViewModel(App.NavigationService) },
                { Routes.CardDemo, () => new CardDemoViewModel(App.NavigationService) },
                { Routes.MarkerDemo, () => new MarkerDemoViewModel(App.NavigationService) },
                { Routes.DividerDemo, () => new DividerDemoViewModel(App.NavigationService) },
                { Routes.SpaceDemo, () => new SpaceDemoViewModel(App.NavigationService) },
                { Routes.AlertDemo, () => new AlertDemoViewModel(App.NavigationService) },
            };
        }
    }
}
