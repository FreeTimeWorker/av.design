using Av.FormItem.Enums;
using Av.FormItem.Services;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Threading;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Av.FormItem.Controls
{
    /// <summary>
    /// 表单项目控件，提供标准的表单布局和校验功能
    /// </summary>
    public class FormItem : ContentControl
    {
        /// <summary>
        /// 定义Label属性
        /// </summary>
        public static readonly StyledProperty<string> LabelProperty =
            AvaloniaProperty.Register<FormItem, string>(nameof(Label));

        /// <summary>
        /// 定义Label宽度属性
        /// </summary>
        public static readonly StyledProperty<GridLength> LabelWidthProperty =
            AvaloniaProperty.Register<FormItem, GridLength>(nameof(LabelWidth), GridLength.Auto);

        /// <summary>
        /// 定义是否必填属性
        /// </summary>
        public static readonly StyledProperty<bool> IsRequiredProperty =
            AvaloniaProperty.Register<FormItem, bool>(nameof(IsRequired));

        /// <summary>
        /// 定义错误消息属性
        /// </summary>
        public static readonly StyledProperty<string> ErrorMessageProperty =
            AvaloniaProperty.Register<FormItem, string>(nameof(ErrorMessage));

        /// <summary>
        /// 定义布局模式属性
        /// </summary>
        public static readonly StyledProperty<FormItemLayoutMode> LayoutModeProperty =
            AvaloniaProperty.Register<FormItem, FormItemLayoutMode>(nameof(LayoutMode), FormItemLayoutMode.Horizontal);

        /// <summary>
        /// 定义实际必填状态属性（只读）
        /// </summary>
        public static readonly DirectProperty<FormItem, bool> ActualIsRequiredProperty =
            AvaloniaProperty.RegisterDirect<FormItem, bool>(
                nameof(ActualIsRequired),
                o => o.ActualIsRequired);

        /// <summary>
        /// 定义校验时机属性
        /// </summary>
        public static readonly StyledProperty<ValidationTiming> ValidationTimingProperty =
            AvaloniaProperty.Register<FormItem, ValidationTiming>(nameof(ValidationTiming), 
                Enums.ValidationTiming.OnInput);

        /// <summary>
        /// 定义是否启用校验属性
        /// </summary>
        public static readonly StyledProperty<bool> EnableValidationProperty =
            AvaloniaProperty.Register<FormItem, bool>(nameof(EnableValidation), true);

        /// <summary>
        /// 定义自定义校验函数属性
        /// </summary>
        public static readonly StyledProperty<Func<object, string>> CustomValidatorProperty =
            AvaloniaProperty.Register<FormItem, Func<object, string>>(nameof(CustomValidator));

        // 在现有属性定义之后添加以下四个对齐属性

        /// <summary>
        /// 定义Label水平对齐属性
        /// </summary>
        public static readonly StyledProperty<HorizontalAlignment> LabelHorizontalAlignmentProperty =
            AvaloniaProperty.Register<FormItem, HorizontalAlignment>(nameof(LabelHorizontalAlignment), HorizontalAlignment.Left);

        /// <summary>
        /// 定义Label垂直对齐属性
        /// </summary>
        public static readonly StyledProperty<VerticalAlignment> LabelVerticalAlignmentProperty =
            AvaloniaProperty.Register<FormItem, VerticalAlignment>(nameof(LabelVerticalAlignment), VerticalAlignment.Center);

        /// <summary>
        /// 定义Content水平对齐属性
        /// </summary>
        public static readonly StyledProperty<HorizontalAlignment> ContentHorizontalAlignmentProperty =
            AvaloniaProperty.Register<FormItem, HorizontalAlignment>(nameof(ContentHorizontalAlignment), HorizontalAlignment.Stretch);

        /// <summary>
        /// 定义Content垂直对齐属性
        /// </summary>
        public static readonly StyledProperty<VerticalAlignment> ContentVerticalAlignmentProperty =
            AvaloniaProperty.Register<FormItem, VerticalAlignment>(nameof(ContentVerticalAlignment), VerticalAlignment.Stretch);

        // 在现有属性访问器之后添加以下属性访问器

        /// <summary>
        /// Label水平对齐方式
        /// </summary>
        public HorizontalAlignment LabelHorizontalAlignment
        {
            get => GetValue(LabelHorizontalAlignmentProperty);
            set => SetValue(LabelHorizontalAlignmentProperty, value);
        }

        /// <summary>
        /// Label垂直对齐方式
        /// </summary>
        public VerticalAlignment LabelVerticalAlignment
        {
            get => GetValue(LabelVerticalAlignmentProperty);
            set => SetValue(LabelVerticalAlignmentProperty, value);
        }

        /// <summary>
        /// Content水平对齐方式
        /// </summary>
        public HorizontalAlignment ContentHorizontalAlignment
        {
            get => GetValue(ContentHorizontalAlignmentProperty);
            set => SetValue(ContentHorizontalAlignmentProperty, value);
        }

        /// <summary>
        /// Content垂直对齐方式
        /// </summary>
        public VerticalAlignment ContentVerticalAlignment
        {
            get => GetValue(ContentVerticalAlignmentProperty);
            set => SetValue(ContentVerticalAlignmentProperty, value);
        }
        /// <summary>
        /// 表单项目的标签文本
        /// </summary>
        public string Label
        {
            get => GetValue(LabelProperty);
            set => SetValue(LabelProperty, value);
        }

        /// <summary>
        /// 标签宽度
        /// </summary>
        public GridLength LabelWidth
        {
            get => GetValue(LabelWidthProperty);
            set => SetValue(LabelWidthProperty, value);
        }

        /// <summary>
        /// 是否必填项
        /// </summary>
        public bool IsRequired
        {
            get => GetValue(IsRequiredProperty);
            set => SetValue(IsRequiredProperty, value);
        }

        /// <summary>
        /// 获取实际的必填状态（考虑绑定值的可空性）
        /// </summary>
        public bool ActualIsRequired
        {
            get
            {
                // 如果显式设置了IsRequired，优先使用显示设置
                if (IsRequired)
                    return true;
                
                
                // 否则根据绑定值的可空性来判断
                return IsValueTypeNullable();
            }
        }

        /// <summary>
        /// 错误消息
        /// </summary>
        public string ErrorMessage
        {
            get => GetValue(ErrorMessageProperty);
            set => SetValue(ErrorMessageProperty, value);
        }

        /// <summary>
        /// 布局模式
        /// </summary>
        public FormItemLayoutMode LayoutMode
        {
            get => GetValue(LayoutModeProperty);
            set => SetValue(LayoutModeProperty, value);
        }
        /// <summary>
        /// 校验时机
        /// </summary>
        public ValidationTiming ValidationTiming
        {
            get => GetValue(ValidationTimingProperty);
            set => SetValue(ValidationTimingProperty, value);
        }

        /// <summary>
        /// 是否启用校验
        /// </summary>
        public bool EnableValidation
        {
            get => GetValue(EnableValidationProperty);
            set => SetValue(EnableValidationProperty, value);
        }

        /// <summary>
        /// 绑定路径属性（字符串形式，支持 XAML）
        /// </summary>
        public static readonly StyledProperty<string?> BindingPathProperty =
            AvaloniaProperty.Register<FormItem, string?>(nameof(BindingPath));

        /// <summary>
        /// 绑定路径
        /// </summary>
        public string? BindingPath
        {
            get => GetValue(BindingPathProperty);
            set => SetValue(BindingPathProperty, value);
        }

        /// <summary>
        /// 内部实际的绑定对象（只读）
        /// </summary>
        private BindingBase? _actualBinding;

        /// <summary>
        /// 获取实际的绑定对象
        /// </summary>
        public BindingBase? ActualBinding
        {
            get
            {
                if (_actualBinding == null && !string.IsNullOrEmpty(BindingPath))
                {
                    _actualBinding = new Avalonia.Data.Binding(BindingPath)
                    {
                        Mode = BindingMode.TwoWay
                    };
                }
                return _actualBinding;
            }
        }




        /// <summary>
        /// 自定义校验函数
        /// </summary>
        public Func<object, string> CustomValidator
        {
            get => GetValue(CustomValidatorProperty);
            set => SetValue(CustomValidatorProperty, value);
        }
        /// <summary>
        /// 初始化 <see cref="FormItem"/> 实例：订阅模板应用、主题与本地化变更事件，并注册绑定路径联动。
        /// </summary>
        public FormItem()
        {
            
            // 订阅模板应用完成事件，用于添加事件处理
            TemplateApplied += OnTemplateApplied;

            // 订阅主题变更事件
            ThemeService.ThemeChanged += OnThemeChanged;
            
            // 订阅本地化文化变更事件
            LocalizationService.CultureChanged += OnCultureChanged;

            BindingPathProperty.Changed.AddClassHandler<FormItem>((x, e) => {
                _actualBinding = null; // 重置缓存的绑定对象
                // 应用新的绑定到子控件
                if (Content is Control control && ActualBinding != null)
                {
                    ApplyBindingToControl(control, ActualBinding);
                }
            });

            // 监听 ErrorMessage 属性变化以更新 CSS 类
            ErrorMessageProperty.Changed.AddClassHandler<FormItem>((formItem, e) => {
                formItem.UpdateErrorClass();
            });
        }

        /// <summary>
        /// 更新错误状态的 CSS 类，并把错误态同步到内部 Av 输入控件（HasError）
        /// </summary>
        private void UpdateErrorClass()
        {
            if (!string.IsNullOrEmpty(ErrorMessage))
            {
                // 有错误消息时添加 error 类
                if (!Classes.Contains("error"))
                {
                    Classes.Add("error");
                    // 调试输出
                    System.Diagnostics.Debug.WriteLine($"FormItem: 添加 error 类，当前类: {string.Join(", ", Classes)}");
                }
            }
            else
            {
                // 没有错误消息时移除 error 类
                Classes.Remove("error");
                // 调试输出
                System.Diagnostics.Debug.WriteLine($"FormItem: 移除 error 类，当前类: {string.Join(", ", Classes)}");
            }

            SyncErrorToContent();
        }

        /// <summary>上次同步到内部控件的错误态（null=尚未同步过，避免覆盖使用者手动设置的 HasError）。</summary>
        private bool? _syncedContentHasError;

        /// <summary>
        /// 把 FormItem 当前错误态同步到内容控件：仅在状态变化时写入，
        /// 使 Av 系列输入控件（AvTextBox/AvNumberInput/AvDatePicker 等）进入自身错误视觉。
        /// </summary>
        private void SyncErrorToContent()
        {
            var target = !string.IsNullOrEmpty(ErrorMessage);
            if (_syncedContentHasError == target)
                return;
            _syncedContentHasError = target;

            if (Content is Control contentControl)
            {
                ApplyHasError(contentControl, target);
            }
        }

        /// <summary>递归为控件（含 Panel 子级）写入 HasError 布尔属性（反射按名解析，组件不依赖具体 Av 类型）。</summary>
        private static void ApplyHasError(Control control, bool hasError)
        {
            TrySetHasError(control, hasError);
            if (control is Panel panel)
            {
                foreach (var child in panel.Children)
                {
                    if (child is Control childControl)
                    {
                        TrySetHasError(childControl, hasError);
                    }
                }
            }
        }

        /// <summary>按属性名缓存解析 HasError（bool）setter，避免每次校验都走反射。</summary>
        private static readonly Dictionary<Type, PropertyInfo?> HasErrorPropertyCache = new();

        private static void TrySetHasError(Control control, bool hasError)
        {
            var type = control.GetType();
            if (!HasErrorPropertyCache.TryGetValue(type, out var property))
            {
                property = type.GetProperty("HasError", typeof(bool));
                HasErrorPropertyCache[type] = property;
            }

            if (property?.CanWrite == true)
            {
                property.SetValue(control, hasError);
            }
        }
        /// <summary>
        /// 应用 Binding 属性的绑定到子控件
        /// </summary>
        private void ApplyBindingToControl(Control control,BindingBase actualBinding)
        {
            if (actualBinding == null) return;

            // 检查控件是否已经有绑定
            if (HasExistingBinding(control)) return;

            // 根据控件类型应用相应的绑定
            ApplyBindingByControlType(control, actualBinding);
        }

        /// <summary>
        /// 模板应用完成时的处理
        /// </summary>
        private void OnTemplateApplied(object? sender, TemplateAppliedEventArgs e)
        {
            // 初始化错误状态类
            UpdateErrorClass();

            // 获取内容呈现器
            var contentPresenter = e.NameScope.Find<ContentPresenter>("PART_ContentPresenter");
            if (contentPresenter != null)
            {
                // 监听内容变化，以便为新内容添加事件处理
                contentPresenter.PropertyChanged += (s, args) =>
                {
                    if (args.Property.Name == nameof(ContentPresenter.Child) && contentPresenter.Child != null)
                    {
                        AttachValidationEvents(contentPresenter.Child);
                        SyncErrorToContent();
                    }
                };

                // 如果已有内容，立即添加事件处理
                if (contentPresenter.Child != null)
                {
                    AttachValidationEvents(contentPresenter.Child);
                    SyncErrorToContent();
                }
            }
        }
        
        /// <summary>
        /// 为内容控件添加校验事件处理
        /// </summary>
        private void AttachValidationEvents(Control control)
        {
            // 移除可能已存在的事件处理，避免重复

            control.LostFocus -= Control_LostFocus;
            
            // 添加焦点事件处理（适用于所有控件）
            control.LostFocus += Control_LostFocus;

            // 监听属性变化
            control.PropertyChanged += Control_PropertyChanged;
            
            // 如果控件是容器，递归处理其子控件
            if (control is Panel panel)
            {
                foreach (var child in panel.Children)
                {
                    if (child is Control childControl)
                    {
                        AttachValidationEvents(childControl);
                    }
                }
            }
        }
        /// <summary>
        /// 控件属性变化事件处理
        /// </summary>
        private void Control_PropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
        {
            if (ValidationTiming == ValidationTiming.OnInput && EnableValidation)
            {
                // 获取控件类型
                var controlType = sender!.GetType();

                // 检查是否是常见输入控件的值属性变化
                if (IsValuePropertyChanged(controlType, e.Property))
                {
                    // 延迟执行校验，避免频繁触发
                    // 直接使用事件参数中的新值，这是最准确的当前值
                    Dispatcher.UIThread.Post(() =>
                    {
                        ErrorMessage = ValidateWithValue(e.NewValue) ?? string.Empty;
                    }, DispatcherPriority.Input);
                }
            }
        }
        /// <summary>
        /// 使用指定值执行校验
        /// </summary>
        /// <param name="value">要校验的值</param>
        /// <returns>校验错误消息，如果校验通过则返回null或空字符串</returns>
        private string? ValidateWithValue(object? value)
        {
            if (!EnableValidation)
                return null;

            try
            {
                // 优先使用自定义校验器
                if (CustomValidator != null)
                {
                    var customResult = CustomValidator(DataContext!);
                    if (!string.IsNullOrEmpty(customResult))
                        return customResult;
                }

                // 执行数据注解校验
                if (ActualBinding is Avalonia.Data.Binding binding && DataContext != null)
                {
                    var propertyPath = binding.Path;
                    var propertyName = propertyPath.Split('.').Last();
                    var dataContextType = DataContext.GetType();
                    var property = dataContextType.GetProperty(propertyName);

                    if (property != null)
                    {
                        // 直接使用传入的值进行校验
                        return ValidateProperty(property, value!);
                    }
                }
            }
            catch (Exception)
            {
                // 忽略校验过程中的异常
            }

            return null;
        }
        /// <summary>
        /// 控件失去焦点时的处理
        /// </summary>
        private void Control_LostFocus(object? sender, RoutedEventArgs e)
        {
            if (sender is Control control)
            {
                // 首先将控件值写入到DataContext
                WriteControlValueToDataContext(control);

                // 然后执行校验
                if ((ValidationTiming == ValidationTiming.OnBlur || ValidationTiming == ValidationTiming.OnInput) && EnableValidation)
                {
                    ErrorMessage = Validate() ?? string.Empty;
                }
            }
        }

        /// <summary>
        /// 将输入控件的值写入到绑定的对象中
        /// </summary>
        private void WriteControlValueToDataContext(Control control)
        {
            if (ActualBinding == null || DataContext == null)
                return;

            try
            {
                // 获取绑定信息
                if (ActualBinding is Avalonia.Data.Binding binding)
                {
                    var propertyPath = binding.Path;
                    var propertyName = propertyPath.Split('.').Last();
                    var dataContextType = DataContext.GetType();
                    var property = dataContextType.GetProperty(propertyName);

                    if (property != null && property.CanWrite)
                    {
                        // 根据控件类型获取当前值
                        var currentValue = GetControlValue(control);

                        if (currentValue != null)
                        {
                            // 类型转换和写入
                            var convertedValue = ConvertValueToPropertyType(currentValue, property.PropertyType);
                            property.SetValue(DataContext, convertedValue);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 记录异常但不抛出，避免影响用户体验
                System.Diagnostics.Debug.WriteLine($"FormItem: 写入值到DataContext时发生异常: {ex.Message}");
            }
        }

        /// <summary>
        /// 从控件获取当前值
        /// </summary>
        private object? GetControlValue(Control control)
        {
            return control switch
            {
                Av.TextBox.Controls.AvTextBox avTextBox => avTextBox.Text,
                global::Avalonia.Controls.TextBox textBox => textBox.Text,
                ComboBox comboBox => comboBox.SelectedItem,
                CheckBox checkBox => checkBox.IsChecked,
                RadioButton radioButton => radioButton.IsChecked,
                ToggleButton toggleButton => toggleButton.IsChecked,
                Slider slider => slider.Value,
                NumericUpDown numericUpDown => numericUpDown.Value,
                global::Avalonia.Controls.DatePicker datePicker => datePicker.SelectedDate,
                TimePicker timePicker => timePicker.SelectedTime,
                Av.NumberInput.Controls.AvNumberInput avNumberInput => avNumberInput.Value,
                global::Av.DatePicker.Controls.AvDatePicker avDatePicker => avDatePicker.SelectedDate,
                global::Av.DatePicker.Controls.AvDateRangePicker avDateRangePicker => avDateRangePicker.StartDate,
                global::Av.DatePicker.Controls.AvDateTimePicker avDateTimePicker => avDateTimePicker.SelectedDateTime,
                global::Av.DatePicker.Controls.AvTimePicker avTimePicker => avTimePicker.SelectedTime,
                // ToggleButton 分支已覆盖 AvSwitch（继承自 ToggleButton，值属性为 IsChecked）
                // 添加对Av.Select的支持
                Av.Select.Select select => select.IsMultiSelect ? select.SelectedValues : select.SelectedValue,
                _ => null
            };
        }

        /// <summary>
        /// 根据控件类型应用绑定
        /// </summary>
        private void ApplyBindingByControlType(Control control, BindingBase binding)
        {
            switch (control)
            {
                case Av.TextBox.Controls.AvTextBox avTextBox:
                    avTextBox.Bind(Av.TextBox.Controls.AvTextBox.TextProperty, binding);
                    break;
                case global::Avalonia.Controls.TextBox textBox:
                    textBox.Bind(global::Avalonia.Controls.TextBox.TextProperty, binding);
                    break;
                case ComboBox comboBox:
                    comboBox.Bind(ComboBox.SelectedItemProperty, binding);
                    break;
                case CheckBox checkBox:
                    checkBox.Bind(ToggleButton.IsCheckedProperty, binding);
                    break;
                case RadioButton radioButton:
                    radioButton.Bind(ToggleButton.IsCheckedProperty, binding);
                    break;
                case ToggleButton toggleButton:
                    toggleButton.Bind(ToggleButton.IsCheckedProperty, binding);
                    break;
                case Slider slider:
                    slider.Bind(RangeBase.ValueProperty, binding);
                    break;
                case NumericUpDown numericUpDown:
                    numericUpDown.Bind(NumericUpDown.ValueProperty, binding);
                    break;
                case global::Avalonia.Controls.DatePicker datePicker:
                    datePicker.Bind(global::Avalonia.Controls.DatePicker.SelectedDateProperty, binding);
                    break;
                case TimePicker timePicker:
                    timePicker.Bind(TimePicker.SelectedTimeProperty, binding);
                    break;
                case Av.NumberInput.Controls.AvNumberInput avNumberInput:
                    avNumberInput.Bind(Av.NumberInput.Controls.AvNumberInput.ValueProperty, binding);
                    break;
                case global::Av.DatePicker.Controls.AvDatePicker avDatePicker:
                    avDatePicker.Bind(global::Av.DatePicker.Controls.AvDatePicker.SelectedDateProperty, binding);
                    break;
                case global::Av.DatePicker.Controls.AvDateRangePicker avDateRangePicker:
                    avDateRangePicker.Bind(global::Av.DatePicker.Controls.AvDateRangePicker.StartDateProperty, binding);
                    break;
                case global::Av.DatePicker.Controls.AvDateTimePicker avDateTimePicker:
                    avDateTimePicker.Bind(global::Av.DatePicker.Controls.AvDateTimePicker.SelectedDateTimeProperty, binding);
                    break;
                case global::Av.DatePicker.Controls.AvTimePicker avTimePicker:
                    avTimePicker.Bind(global::Av.DatePicker.Controls.AvTimePicker.SelectedTimeProperty, binding);
                    break;
                // 添加对Av.Select的支持
                case Av.Select.Select select:
                    if (select.IsMultiSelect)
                    {
                        // 多选模式绑定到SelectedValues
                        select.Bind(Av.Select.Select.SelectedValuesProperty, binding);
                    }
                    else
                    {
                        // 单选模式绑定到SelectedValue
                        select.Bind(Av.Select.Select.SelectedValueProperty, binding);
                    }
                    break;
            }
        }

        /// <summary>
        /// 检查控件是否已有绑定
        /// </summary>
        private bool HasExistingBinding(Control control)
        {
            // 检查常见控件的主要绑定属性
            var bindingProperties = new Dictionary<Type, AvaloniaProperty>
            {
                { typeof(Av.TextBox.Controls.AvTextBox), Av.TextBox.Controls.AvTextBox.TextProperty },
                { typeof(global::Avalonia.Controls.TextBox), global::Avalonia.Controls.TextBox.TextProperty },
                { typeof(ComboBox), ComboBox.SelectedItemProperty },
                { typeof(CheckBox), ToggleButton.IsCheckedProperty },
                { typeof(RadioButton), ToggleButton.IsCheckedProperty },
                { typeof(ToggleButton), ToggleButton.IsCheckedProperty },
                { typeof(Slider), RangeBase.ValueProperty },
                { typeof(NumericUpDown), NumericUpDown.ValueProperty },
                { typeof(global::Avalonia.Controls.DatePicker), global::Avalonia.Controls.DatePicker.SelectedDateProperty },
                { typeof(TimePicker), TimePicker.SelectedTimeProperty },
                { typeof(Av.NumberInput.Controls.AvNumberInput), Av.NumberInput.Controls.AvNumberInput.ValueProperty },
                { typeof(global::Av.DatePicker.Controls.AvDatePicker), global::Av.DatePicker.Controls.AvDatePicker.SelectedDateProperty },
                { typeof(global::Av.DatePicker.Controls.AvDateRangePicker), global::Av.DatePicker.Controls.AvDateRangePicker.StartDateProperty },
                { typeof(global::Av.DatePicker.Controls.AvDateTimePicker), global::Av.DatePicker.Controls.AvDateTimePicker.SelectedDateTimeProperty },
                { typeof(global::Av.DatePicker.Controls.AvTimePicker), global::Av.DatePicker.Controls.AvTimePicker.SelectedTimeProperty }
            };

            // 特殊处理Av.Select控件
            if (control is Av.Select.Select select)
            {
                // 分别检查不同模式下的绑定属性
                if (select.IsMultiSelect)
                {
                    // 多选模式：检查SelectedValuesProperty
                    try
                    {
                        var binding = control[Av.Select.Select.SelectedValuesProperty];
                        if (binding is BindingBase)
                            return true;

                        if (control.IsSet(Av.Select.Select.SelectedValuesProperty))
                            return true;
                    }
                    catch
                    {
                        // 检查过程中出现异常，继续检查其他可能的绑定
                    }
                }
                else
                {
                    // 单选模式：检查SelectedValueProperty
                    try
                    {
                        var binding = control[Av.Select.Select.SelectedValueProperty];
                        if (binding is BindingBase)
                            return true;

                        if (control.IsSet(Av.Select.Select.SelectedValueProperty))
                            return true;
                    }
                    catch
                    {
                        // 检查过程中出现异常，继续检查其他可能的绑定
                    }
                }

                return false;
            }

            foreach (var kvp in bindingProperties)
            {
                if (kvp.Key.IsAssignableFrom(control.GetType()))
                {
                    var binding = BindingOperations.GetBindingExpressionBase(control, kvp.Value);
                    if (binding != null)
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 判断是否是控件的值属性变化
        /// </summary>
        private bool IsValuePropertyChanged(Type controlType, AvaloniaProperty property)
        {
            // 常见输入控件的值属性
            var valueProperties = new Dictionary<Type, AvaloniaProperty>
            {
                { typeof(Av.TextBox.Controls.AvTextBox), Av.TextBox.Controls.AvTextBox.TextProperty },
                { typeof(global::Avalonia.Controls.TextBox), global::Avalonia.Controls.TextBox.TextProperty },
                { typeof(ComboBox), ComboBox.SelectedItemProperty },
                { typeof(ToggleButton), ToggleButton.IsCheckedProperty },
                { typeof(CheckBox), ToggleButton.IsCheckedProperty },
                { typeof(RadioButton), ToggleButton.IsCheckedProperty },
                { typeof(Slider), RangeBase.ValueProperty },
                { typeof(NumericUpDown), NumericUpDown.ValueProperty },
                { typeof(global::Avalonia.Controls.DatePicker), global::Avalonia.Controls.DatePicker.SelectedDateProperty },
                { typeof(TimePicker), TimePicker.SelectedTimeProperty },
                { typeof(Av.NumberInput.Controls.AvNumberInput), Av.NumberInput.Controls.AvNumberInput.ValueProperty },
                { typeof(global::Av.DatePicker.Controls.AvDatePicker), global::Av.DatePicker.Controls.AvDatePicker.SelectedDateProperty },
                { typeof(global::Av.DatePicker.Controls.AvDateRangePicker), global::Av.DatePicker.Controls.AvDateRangePicker.StartDateProperty },
                { typeof(global::Av.DatePicker.Controls.AvDateTimePicker), global::Av.DatePicker.Controls.AvDateTimePicker.SelectedDateTimeProperty },
                { typeof(global::Av.DatePicker.Controls.AvTimePicker), global::Av.DatePicker.Controls.AvTimePicker.SelectedTimeProperty }
            };

            // 特殊处理Av.Select控件
            if (typeof(Av.Select.Select).IsAssignableFrom(controlType))
            {
                return property == Av.Select.Select.SelectedValueProperty ||
                       property == Av.Select.Select.SelectedValuesProperty ||
                       property == Av.Select.Select.SelectedItemProperty ||
                       property == Av.Select.Select.SelectedItemsProperty;
            }

            // 检查是否是已知控件的值属性
            foreach (var kvp in valueProperties)
            {
                if (kvp.Key.IsAssignableFrom(controlType) && property == kvp.Value)
                {
                    return true;
                }
            }

            // 检查属性名是否是常见的值属性名称
            var commonValuePropertyNames = new[] { "Value", "SelectedItem", "SelectedValue", "SelectedDate", "SelectedTime", "Text", "IsChecked", "SelectedValues", "SelectedItems" };
            if (commonValuePropertyNames.Contains(property.Name))
            {
                return true;
            }

            return false;
        }
        /// <summary>
        /// 将值转换为属性的目标类型
        /// </summary>
        private object? ConvertValueToPropertyType(object value, Type targetType)
        {
            if (value == null)
                return null;

            // 如果类型已经匹配，直接返回
            if (targetType.IsAssignableFrom(value.GetType()))
                return value;

            try
            {
                // 处理可空类型
                var underlyingType = Nullable.GetUnderlyingType(targetType);
                if (underlyingType != null)
                {
                    // 目标是可空类型
                    if (value.ToString() == string.Empty)
                        return null;

                    targetType = underlyingType;
                }

                // 特殊处理字符串到其他类型的转换
                if (value is string stringValue)
                {
                    if (string.IsNullOrEmpty(stringValue) && targetType.IsValueType)
                    {
                        // 空字符串转换为值类型的默认值
                        return Activator.CreateInstance(targetType);
                    }
                }

                // 使用 Convert.ChangeType 进行类型转换
                return Convert.ChangeType(value, targetType);
            }
            catch (Exception)
            {
                // 转换失败时返回目标类型的默认值
                return targetType.IsValueType ? Activator.CreateInstance(targetType) : null;
            }
        }
        /// <summary>
        /// 主动触发校验并更新错误状态
        /// </summary>
        /// <returns>如果校验通过返回true，否则返回false</returns>
        public (bool Result,string? ErrorMsg) TriggerValidation()
        {
            if (!EnableValidation)
                return (true,null);

            var errorMessage = Validate();
            ErrorMessage = errorMessage ?? string.Empty;

            return (string.IsNullOrEmpty(errorMessage),errorMessage);
        }
        /// <summary>
        /// 主动触发校验并更新错误状态（<see cref="TriggerValidation"/> 的 Task 形式，便于异步调用点 await）。
        /// <b>实现本身是同步的</b>：内部直接调用 <c>Validate()</c>、写回 <see cref="ErrorMessage"/>，再用 <c>Task.FromResult</c> 包装返回，不切线程、不产生真实异步等待。
        /// <c>EnableValidation=false</c> 时短路返回 <c>(true, null)</c>，且<b>不会清空已有 ErrorMessage</b>。
        /// </summary>
        /// <returns>校验通过返回 <c>(true, null)</c>；不通过返回 <c>(false, 错误消息)</c>。</returns>
        public Task<(bool Result, string? ErrorMsg)> TriggerValidationAsync()
        {
            if (!EnableValidation)
                return Task.FromResult<(bool,string?)>((true, null));

            var errorMessage = Validate();
            ErrorMessage = errorMessage ?? string.Empty;

            return Task.FromResult<(bool, string?)>((string.IsNullOrEmpty(errorMessage), errorMessage));
        }

        /// <summary>
        /// 清除当前的错误状态
        /// </summary>
        public void ClearValidationError()
        {
            ErrorMessage = string.Empty;
        }

        /// <summary>
        /// 设置自定义错误消息
        /// </summary>
        /// <param name="errorMessage">错误消息</param>
        public void SetValidationError(string errorMessage)
        {
            ErrorMessage = errorMessage ?? string.Empty;
        }
        /// <summary>
        /// 执行校验
        /// </summary>
        /// <returns>校验错误消息，如果校验通过则返回null或空字符串</returns>
        public string? Validate()
        {
            if (!EnableValidation)
                return null;

            try
            {
                // 优先使用自定义校验器
                if (CustomValidator != null)
                {
                    var customResult = CustomValidator(DataContext!);
                    if (!string.IsNullOrEmpty(customResult))
                        return customResult;
                }

                // 执行数据注解校验
                if (ActualBinding is Avalonia.Data.Binding binding && DataContext != null)
                {
                    var propertyPath = binding.Path;
                    var propertyName = propertyPath.Split('.').Last();
                    var dataContextType = DataContext.GetType();
                    var property = dataContextType.GetProperty(propertyName);

                    if (property != null)
                    {
                        // 对于外部调用的Validate方法，仍然从DataContext获取值
                        var value = property.GetValue(DataContext);
                        return ValidateProperty(property, value!);
                    }
                }
            }
            catch (Exception)
            {
                // 忽略校验过程中的异常
            }

            return null;
        }
        /// <summary>
        /// 校验属性值
        /// </summary>
        private string? ValidateProperty(PropertyInfo property, object value)
        {
            var fieldName = GetFieldDisplayName(property);

            // 统一的非空校验逻辑
            // 检查是否需要进行非空校验：RequiredAttribute 或 IsValueTypeNullable 任一满足即可
            bool needsNullValidation = false;
            string? requiredErrorMessage = null;

            // 1. 检查 RequiredAttribute
            var requiredAttr = property.GetCustomAttribute<RequiredAttribute>();
            if (requiredAttr != null)
            {
                needsNullValidation = true;
                requiredErrorMessage = requiredAttr.ErrorMessage;
            }

            // 2. 如果没有 RequiredAttribute，检查类型可空性
            if (!needsNullValidation && !IsPropertyNullable(property))
            {
                needsNullValidation = true;
                // 对于不可空类型，使用默认的必填错误消息
                requiredErrorMessage = null;
            }

            // 3. 执行非空校验（只执行一次）
            if (needsNullValidation)
            {
                if (IsValueNull(value))
                {
                    // 优先使用 RequiredAttribute 的错误消息，否则使用默认消息
                    return requiredErrorMessage ??
                           LocalizationService.GetString("Validation.Required", fieldName) ??
                           $"{fieldName} 为必填项";
                }
            }

            // 4. 检查其他校验特性（跳过 RequiredAttribute，因为已经处理过）
            var validationAttributes = property.GetCustomAttributes<ValidationAttribute>();
            foreach (var attr in validationAttributes)
            {
                if (attr is RequiredAttribute) // 已处理过Required
                    continue;

                if (!attr.IsValid(value))
                {
                    var customErrorMessage = IsExplicitlySetErrorMessage(attr) ? attr.ErrorMessage : null;
                    return customErrorMessage ?? GetDefaultValidationMessage(attr, fieldName, value);
                }
            }

            return null;
        }


        /// <summary>
        /// 判断 ValidationAttribute 的 ErrorMessage 是否是用户显式设置的
        /// 通过检查特性的 ErrorMessageResourceName 和 ErrorMessageResourceType 来判断
        /// </summary>
        private bool IsExplicitlySetErrorMessage(ValidationAttribute attribute)
        {
            // 方法1：检查是否设置了资源相关属性
            // 如果设置了 ErrorMessageResourceName 或 ErrorMessageResourceType，说明是显式配置
            if (!string.IsNullOrEmpty(attribute.ErrorMessageResourceName) ||
                attribute.ErrorMessageResourceType != null)
            {
                return true;
            }

            // 方法2：通过反射检查字段是否被显式设置
            // 获取 ValidationAttribute 类的 _errorMessage 私有字段
            var errorMessageField = typeof(ValidationAttribute).GetField("_errorMessage",
                BindingFlags.NonPublic | BindingFlags.Instance);

            if (errorMessageField != null)
            {
                var fieldValue = errorMessageField.GetValue(attribute);
                // 如果私有字段有值，说明是通过构造函数或属性设置器显式设置了
                return fieldValue != null;
            }

            // 方法3：检查 ErrorMessage 属性是否与默认值不同
            // 创建一个相同类型的默认实例进行比较
            try
            {
                var defaultInstance = Activator.CreateInstance(attribute.GetType()) as ValidationAttribute;
                if (defaultInstance != null)
                {
                    // 如果当前实例的 ErrorMessage 与默认实例不同，说明被显式设置了
                    return !string.Equals(attribute.ErrorMessage, defaultInstance.ErrorMessage, StringComparison.Ordinal);
                }
            }
            catch
            {
                // 如果无法创建默认实例，忽略此检查
            }

            // 如果以上方法都无法确定，保守地认为没有显式设置
            return false;
        }
        /// <summary>
        /// 获取默认的校验错误消息
        /// </summary>
        private string GetDefaultValidationMessage(ValidationAttribute attribute, string fieldName, object? value)
        {
            return attribute switch
            {
                StringLengthAttribute strLen => GetStringLengthMessage(strLen, fieldName),
                RangeAttribute range => LocalizationService.GetString("Validation.Range", fieldName, range.Minimum, range.Maximum),
                RegularExpressionAttribute => LocalizationService.GetString("Validation.InvalidFormat", fieldName),
                EmailAddressAttribute => GetEmailMessage(fieldName, value),
                PhoneAttribute => GetPhoneMessage(fieldName, value),
                UrlAttribute => GetUrlMessage(fieldName, value),
                MinLengthAttribute minLen => LocalizationService.GetString("Validation.MinLength", fieldName, minLen.Length),
                MaxLengthAttribute maxLen => LocalizationService.GetString("Validation.MaxLength", fieldName, maxLen.Length),
                CreditCardAttribute => GetCreditCardMessage(fieldName, value),
                CompareAttribute compare => GetCompareMessage(fieldName, compare, value),
                _ => LocalizationService.GetString("Validation.InvalidFormat", fieldName)
            };
        }

        /// <summary>
        /// 获取字符串长度校验消息
        /// </summary>
        private string GetStringLengthMessage(StringLengthAttribute strLen, string fieldName)
        {
            // 根据最小长度和最大长度的设置情况，选择合适的消息模板
            if (strLen.MinimumLength > 0 && strLen.MaximumLength > 0)
            {
                // 有最小和最大长度限制
                return LocalizationService.GetString("Validation.StringLength", fieldName, strLen.MinimumLength, strLen.MaximumLength);
            }
            else if (strLen.MaximumLength > 0)
            {
                // 只有最大长度限制
                return LocalizationService.GetString("Validation.MaxLength", fieldName, strLen.MaximumLength);
            }
            else
            {
                // 异常情况，返回通用格式错误
                return LocalizationService.GetString("Validation.InvalidFormat", fieldName);
            }
        }

        /// <summary>
        /// 获取邮箱校验消息
        /// </summary>
        private string GetEmailMessage(string fieldName, object? value)
        {
            var inputValue = value?.ToString() ?? "";
            return LocalizationService.GetString("Validation.Email", inputValue);
        }

        /// <summary>
        /// 获取电话号码校验消息
        /// </summary>
        private string GetPhoneMessage(string fieldName, object? value)
        {
            var inputValue = value?.ToString() ?? "";
            return LocalizationService.GetString("Validation.Phone", fieldName, inputValue);
        }

        /// <summary>
        /// 获取URL校验消息
        /// </summary>
        private string GetUrlMessage(string fieldName, object? value)
        {
            var inputValue = value?.ToString() ?? "";
            return LocalizationService.GetString("Validation.Url", fieldName, inputValue);
        }

        /// <summary>
        /// 获取信用卡校验消息
        /// </summary>
        private string GetCreditCardMessage(string fieldName, object? value)
        {
            var inputValue = value?.ToString() ?? "";
            return LocalizationService.GetString("Validation.CreditCard", fieldName, inputValue);
        }

        /// <summary>
        /// 获取比较校验消息
        /// </summary>
        private string GetCompareMessage(string fieldName, CompareAttribute compareAttr, object? value)
        {
            var otherPropertyName = compareAttr.OtherProperty;
            
            // 尝试获取其他属性的显示名称
            string? otherDisplayName = null;
            if (DataContext != null)
            {
                var otherProperty = DataContext.GetType().GetProperty(otherPropertyName);
                if (otherProperty != null)
                {
                    var displayAttr = otherProperty.GetCustomAttribute<System.ComponentModel.DataAnnotations.DisplayAttribute>();
                    otherDisplayName = displayAttr?.Name ?? otherPropertyName;
                }
            }
            
            otherDisplayName ??= otherPropertyName;
            
            return LocalizationService.GetString("Validation.Compare", fieldName, otherDisplayName);
        }
        /// <summary>
        /// 获取字段显示名称
        /// </summary>
        private string GetFieldDisplayName(PropertyInfo property)
        {
            // 优先使用Label属性
            if (!string.IsNullOrEmpty(Label))
                return Label;

            // 其次使用Display特性的Name
            var displayAttr = property.GetCustomAttribute<System.ComponentModel.DataAnnotations.DisplayAttribute>();
            if (displayAttr?.Name != null)
                return displayAttr.Name;
            // 最后使用属性名
            return property.Name;
        }

        /// <summary>
        /// 检查属性是否可空（专门用于校验逻辑）
        /// </summary>
        private bool IsPropertyNullable(PropertyInfo property)
        {
            try
            {
                // 1. 检查是否有 RequiredAttribute，如果有则认为不可空
                var requiredAttr = property.GetCustomAttribute<RequiredAttribute>();
                if (requiredAttr != null)
                    return false;

                // 2. 检查可空性注解
                var nullabilityInfoContext = new NullabilityInfoContext();
                var nullabilityInfo = nullabilityInfoContext.Create(property);

                // 根据可空性注解判断
                if (nullabilityInfo.ReadState == NullabilityState.NotNull)
                {
                    return false; // 明确标记为不可空
                }
                else if (nullabilityInfo.ReadState == NullabilityState.Nullable)
                {
                    return true; // 明确标记为可空
                }

                // 3. 如果没有明确的注解，根据类型判断
                var propertyType = property.PropertyType;
                if (propertyType.IsValueType)
                {
                    // 值类型：检查是否为可空值类型
                    return Nullable.GetUnderlyingType(propertyType) != null;
                }
                else
                {
                    // 引用类型：在启用可空引用类型的上下文中，默认为不可空
                    // 在未启用的上下文中，默认为可空
                    return nullabilityInfo.ReadState == NullabilityState.Unknown;
                }
            }
            catch (Exception)
            {
                // 发生异常时，保守地认为是可空的
                return true;
            }
        }

        /// <summary>
        /// 检查值是否为空
        /// </summary>
        private static bool IsValueNull(object? value)
        {
            if (value == null)
                return true;

            if (value is string str)
                return string.IsNullOrEmpty(str);

            // 对于其他类型，null 就是空
            return false;
        }

        /// <summary>
        /// 检查属性是否可空
        /// </summary>
        private bool IsValueTypeNullable()
        {
            if (ActualBinding == null || DataContext == null)
                return false;

            try
            {
                // 获取绑定表达式
                var binding = ActualBinding as Avalonia.Data.Binding;
                if (binding?.Path == null)
                    return false;

                // 获取属性路径
                var propertyPath = binding.Path;
                var propertyName = propertyPath.Split('.').Last();

                // 通过反射获取属性信息
                var dataContextType = DataContext.GetType();
                var property = dataContextType.GetProperty(propertyName);

                if (property != null)
                {
                    // 检查属性是否有RequiredAttribute
                    var requiredAttr = property.GetCustomAttribute<RequiredAttribute>();
                    if (requiredAttr != null)
                        return false; // 有Required特性，不可空

                    // 检查属性的可空性注解
                    var nullabilityInfoContext = new NullabilityInfoContext();
                    var nullabilityInfo = nullabilityInfoContext.Create(property);
                    
                    // 根据可空性注解判断
                    if (nullabilityInfo.ReadState == NullabilityState.NotNull)
                    {
                        return false; // 明确标记为不可空
                    }
                    else if (nullabilityInfo.ReadState == NullabilityState.Nullable)
                    {
                        return true; // 明确标记为可空
                    }

                    // 如果没有明确的注解，根据类型判断
                    var propertyType = property.PropertyType;
                    if (propertyType.IsValueType)
                    {
                        // 值类型：检查是否为可空值类型
                        return Nullable.GetUnderlyingType(propertyType) != null;
                    }
                    else
                    {
                        // 引用类型：默认情况下不可空（C# 8.0+ 的可空引用类型特性）
                        // 如果没有可空注解，默认为不可空
                        return false;
                    }
                }
            }
            catch (Exception)
            {
                // 忽略反射异常
            }

            return false;
        }

        /// <summary>
        /// 主题变更处理
        /// </summary>
        private void OnThemeChanged(object? sender, ThemeChangedEventArgs e)
        {
            // 使用调度器确保在UI线程上执行
            Dispatcher.UIThread.Post(() =>
            {
                // 触发样式重新计算
                InvalidateVisual();
                InvalidateMeasure();
                InvalidateArrange();

                // 强制重新应用样式类来触发主题资源更新
                var currentClasses = Classes.ToArray();
                Classes.Clear();

                // 重新添加样式类
                foreach (var styleClass in currentClasses)
                {
                    Classes.Add(styleClass);
                }
                ThemeService.SetTheme(e.NewTheme!);
                // 递归更新子控件的主题
                UpdateChildControlsTheme(Content as Control);

            }, DispatcherPriority.Render);
        }
        /// <summary>
        /// 递归更新子控件的主题
        /// </summary>
        /// <param name="control">要更新的控件</param>
        private void UpdateChildControlsTheme(Control? control)
        {
            if (control == null) return;

            // 更新当前控件
            control.InvalidateVisual();
            control.InvalidateMeasure();
            control.InvalidateArrange();

            // 递归更新子控件
            switch (control)
            {
                case Panel panel:
                    foreach (var child in panel.Children)
                    {
                        if (child is Control childControl)
                        {
                            UpdateChildControlsTheme(childControl);
                        }
                    }
                    break;

                case ContentControl contentControl when contentControl.Content is Control childContent:
                    UpdateChildControlsTheme(childContent);
                    break;

                case Decorator decorator when decorator.Child is Control decoratorChild:
                    UpdateChildControlsTheme(decoratorChild);
                    break;
            }
        }
        /// <summary>
        /// 文化变更处理
        /// </summary>
        private void OnCultureChanged(object? sender, CultureChangedEventArgs e)
        {
            // 文化变更时重新执行验证以更新错误消息
            if (!string.IsNullOrEmpty(ErrorMessage) && EnableValidation)
            {
                var newErrorMessage = Validate();
                if (newErrorMessage != ErrorMessage)
                {
                    ErrorMessage = newErrorMessage ?? string.Empty;
                }
            }
        }
    }
}