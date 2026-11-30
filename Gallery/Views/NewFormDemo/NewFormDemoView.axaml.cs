using System;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Input;
using Av.Form.Controls;
using Av.Form.Models;

namespace AvGallery.Views.NewFormDemo
{
    public partial class NewFormDemoView : UserControl
    {
        public NewFormDemoView()
        {
            InitializeComponent();
            this.Loaded += OnLoaded;
        }

        private void OnLoaded(object? sender, RoutedEventArgs e)
        {
            if (this.FindControl<Form>("ResponsiveForm") is Form form)
            {
                form.LayoutChanged += ResponsiveForm_LayoutChanged;
                // 初始同步一次
                SyncBreakpointToVm(form);
            }
        }

        private void ResponsiveForm_LayoutChanged(object? sender, LayoutChangedEventArgs e)
        {
            if (sender is Form form) SyncBreakpointToVm(form);
        }

        private void SyncBreakpointToVm(Form form)
        {
            if (DataContext is NewFormDemoViewModel vm)
            {
                vm.UpdateBreakpointInfo(form.GetCurrentBreakpointDisplayName(), form.CurrentColumns);
            }
        }

        private void CountrySelect_PointerPressed(object? sender, PointerPressedEventArgs e)
        {
            if (sender is Av.Select.Select select)
            {
                select.IsDropDownOpen = !select.IsDropDownOpen;
                e.Handled = true;
            }
        }

        private async void ValidateResponsiveForm_Click(object? sender, RoutedEventArgs e)
            => await ValidateFormByName("ResponsiveForm", "响应式表单");

        private async void ValidateGridForm_Click(object? sender, RoutedEventArgs e)
            => await ValidateFormByName("GridColumnsForm", "栅格表单");

        private async void ValidateLayoutForm_Click(object? sender, RoutedEventArgs e)
            => await ValidateFormByName("LayoutForm", "布局表单");

        private async System.Threading.Tasks.Task ValidateFormByName(string name, string title)
        {
            if (DataContext is not NewFormDemoViewModel vm) return;
            var form = this.FindControl<Form>(name);
            if (form == null)
            {
                vm.SubmitResult = $"未找到表单：{name}";
                return;
            }
            try
            {
                var result = await form.ValidateAsync();
                if (result.IsValid)
                {
                    vm.SubmitResult = $"✅ {title} 校验通过 (字段数={result.ValidatedItemsCount})";
                }
                else
                {
                    var errors = string.Join("\n", result.Errors.Select(x => $"• {x.FieldName}: {x.ErrorMessage}"));
                    vm.SubmitResult = $"❌ {title} 校验失败 ({result.Errors.Count} 个错误)\n{errors}";
                }
            }
            catch (Exception ex)
            {
                vm.SubmitResult = $"⚠ {title} 校验异常: {ex.Message}";
            }
        }
    }
}
