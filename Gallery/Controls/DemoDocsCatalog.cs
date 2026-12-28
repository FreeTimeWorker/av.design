using System;
using System.Collections.Generic;

namespace AvGallery.Controls;

/// <summary>演示页文档内容：使用示例代码、可反映到主题编辑器的组件名、API 表的组件类型。</summary>
public sealed record DemoDocEntry(string Snippet, Type? ApiType, string? ThemeComponent);

/// <summary>演示页「使用示例 + API」内容目录，按演示页目录名（如 ButtonDemo）索引。</summary>
public static class DemoDocsCatalog
{
    public static IReadOnlyDictionary<string, DemoDocEntry> Entries { get; } =
        new Dictionary<string, DemoDocEntry>(StringComparer.Ordinal)
        {
            ["AlertDemo"] = new(
                """
                <av:AvAlert Type="Success"
                            Title="操作成功"
                            Description="数据已保存成功" />
                <av:AvResult Status="Success"
                             Title="支付成功"
                             Description="订单已确认，预计 2 个工作日内发货。" />
                """,
                typeof(Av.Alert.Controls.AvAlert), "Alert"),

            ["AnimationDemo"] = new(
                """
                <Button Classes.ripple="Av.Transition.press"
                        Classes.scale="Av.Transition.hover"
                        Content="Hover Me" />
                """,
                null, null),

            ["BreadcrumbDemo"] = new(
                """
                <av:AvBreadcrumb ItemsSource="{Binding Items}"
                                 Separator="/" />
                """,
                typeof(Av.Breadcrumb.Controls.AvBreadcrumb), "Breadcrumb"),

            ["ButtonDemo"] = new(
                """
                <av:AvButton Content="提交" Variant="Primary"
                             Size="MD" Command="{Binding SubmitCommand}" />
                <av:AvButton Content="取消" Variant="Outline" />
                <av:AvButton Content="删除" Variant="Danger" />
                <av:AvButton Content="加载中" IsLoading="True" />
                """,
                typeof(Av.Button.Controls.AvButton), "Button"),

            ["CardDemo"] = new(
                """
                <av:AvCard Header="订单概览"
                           Footer="创建于 2026-08-12"
                           Size="MD">
                    <TextBlock Text="订单号：#20260812001" />
                </av:AvCard>
                """,
                typeof(Av.Card.Controls.AvCard), "Card"),

            ["CheckBoxDemo"] = new(
                """
                <av:AvCheckBox Label="记住我"
                               IsChecked="{Binding RememberMe, Mode=TwoWay}" />
                <av:AvCheckBoxGroup ItemsSource="{Binding Hobbies}"
                                    SelectedValues="{Binding SelectedHobbies}" />
                """,
                typeof(Av.CheckBox.Controls.AvCheckBox), "CheckBox"),

            ["DataGridDemo"] = new(
                """
                <av:DataGrid ItemsSource="{Binding Rows}"
                             IsMultiple="True"
                             SelectedItems="{Binding SelectedRows}" />
                """,
                typeof(Av.DataGrid.DataGrid), "DataGrid"),

            ["DatePickerDemo"] = new(
                """
                <av:AvDatePicker SelectedDate="{Binding Date, Mode=TwoWay}"
                                 Placeholder="请选择日期"
                                 Format="yyyy-MM-dd"
                                 IsClearable="True" />
                """,
                typeof(Av.DatePicker.Controls.AvDatePicker), "DatePicker"),

            ["DateRangePickerDemo"] = new(
                """
                <av:AvDateRangePicker StartDate="{Binding Start, Mode=TwoWay}"
                                      EndDate="{Binding End, Mode=TwoWay}"
                                      Placeholder="请选择日期范围" />
                """,
                typeof(Av.DatePicker.Controls.AvDateRangePicker), "DateRangePicker"),

            ["DateTimePickerDemo"] = new(
                """
                <av:AvDateTimePicker SelectedDateTime="{Binding Value, Mode=TwoWay}"
                                     Format="yyyy-MM-dd HH:mm:ss" />
                """,
                typeof(Av.DatePicker.Controls.AvDateTimePicker), "TimePicker"),

            ["DialogDemo"] = new(
                """
                var result = await DialogService.ShowConfirmAsync(
                    this, "确认操作", "确定要提交当前表单吗？");
                if (result) { /* 确认 */ }
                """,
                null, "Dialog"),

            ["DividerDemo"] = new(
                """
                <av:AvDivider />
                <av:AvDivider Content="分组" />
                """,
                typeof(Av.Divider.Controls.AvDivider), "Divider"),

            ["DrawerDemo"] = new(
                """
                DrawerService.Show(new DrawerOptions
                {
                    Title = "编辑信息",
                    Placement = DrawerPlacement.Right,
                    Content = new EditPanel()
                });
                """,
                null, "Drawer"),

            ["DropdownDemo"] = new(
                """
                <av:AvDropdown Content="操作菜单"
                               ItemsSource="{Binding MenuItems}" />
                """,
                typeof(Av.Dropdown.Controls.AvDropdown), "Dropdown"),

            ["EmptyDemo"] = new(
                """
                <av:AvEmpty Description="暂无数据">
                    <av:AvEmpty.Icon>
                        <TextBlock Text="📭" FontSize="48" />
                    </av:AvEmpty.Icon>
                </av:AvEmpty>
                """,
                typeof(Av.Empty.Controls.AvEmpty), "Empty"),

            ["FormItemDemo"] = new(
                """
                <av:AvFormItem Label="用户名" IsRequired="True"
                               ErrorMessage="{Binding UserNameError}">
                    <av:AvTextBox Text="{Binding UserName, Mode=TwoWay}" />
                </av:AvFormItem>
                """,
                typeof(Av.FormItem.Controls.FormItem), "FormItem"),

            ["LoadingDemo"] = new(
                """
                <av:AvLoading Size="32" StrokeWidth="3" IsSpinning="True" />
                """,
                typeof(Av.Loading.Controls.AvLoading), "Loading"),

            ["MarkerDemo"] = new(
                """
                <av:AvTag Content="进行中" />
                <av:AvBadge Content="10">
                    <Button Content="消息" />
                </av:AvBadge>
                <av:AvAvatar Content="A" />
                """,
                typeof(Av.Marker.Controls.AvTag), "Tag"),

            ["NavMenuDemo"] = new(
                """
                <av:AvNavMenu ItemsSource="{Binding MenuItems}"
                              SelectedKey="{Binding SelectedKey, Mode=TwoWay}"
                              OpenKeys="{Binding OpenKeys}" />
                """,
                typeof(Av.NavMenu.Controls.AvNavMenu), "NavMenu"),

            ["NewFormDemo"] = new(
                """
                <av:AvForm Columns="2"
                           LabelWidth="100"
                           ItemsSource="{Binding Fields}" />
                """,
                typeof(Av.Form.Controls.Form), "Form"),

            ["NotificationDemo"] = new(
                """
                NotificationService.Show(new NotificationOptions
                {
                    Type = NotificationType.Success,
                    Title = "保存成功",
                    Message = "配置已更新并生效。"
                });
                """,
                null, "Notification"),

            ["NumberInputDemo"] = new(
                """
                <av:AvNumberInput Value="{Binding Count, Mode=TwoWay}"
                                  Min="0" Max="100" Step="1"
                                  ShowStepper="True" />
                """,
                typeof(Av.NumberInput.Controls.AvNumberInput), "NumberInput"),

            ["PaginationDemo"] = new(
                """
                <av:AvPagination TotalCount="{Binding Total}"
                                 PageSize="10"
                                 PageIndex="{Binding PageIndex, Mode=TwoWay}" />
                """,
                typeof(Av.Pagination.Controls.AvPagination), "Pagination"),

            ["ProgressDemo"] = new(
                """
                <av:AvProgress Value="{Binding Value}" Max="100" ShowText="True" />
                <av:AvProgress Value="40" Status="Error" />
                """,
                typeof(Av.Progress.Controls.AvProgress), "Progress"),

            ["RadioButtonDemo"] = new(
                """
                <av:AvRadioGroup ItemsSource="{Binding Cities}"
                                 SelectedValue="{Binding City, Mode=TwoWay}" />
                """,
                typeof(Av.RadioButton.Controls.AvRadioButton), "RadioButton"),

            ["SelectDemo"] = new(
                """
                <av:AvSelect ItemsSource="{Binding Items}"
                             DisplayMember="Name"
                             ValueMember="Value"
                             IsFilterEnabled="True"
                             IsClearable="True" />
                """,
                typeof(Av.Select.Select), "Select"),

            ["SelectTableDemo"] = new(
                """
                <av:AvSelectTable ItemsSource="{Binding Rows}"
                                  Columns="{Binding Columns}"
                                  DisplayMember="Name"
                                  ValueMember="Id" />
                """,
                typeof(Av.SelectTable.AvSelectTable), "SelectTable"),

            ["SelectTreeDemo"] = new(
                """
                <av:AvSelectTree ItemsSource="{Binding Nodes}"
                                 IdMember="Id"
                                 ParentIdMember="ParentId"
                                 TreeCellBinding="Name" />
                """,
                typeof(Av.SelectTree.AvSelectTree), "SelectTree"),

            ["SkeletonDemo"] = new(
                """
                <av:AvSkeleton Width="200" Height="20" />
                <av:AvSkeleton Width="160" Height="16" />
                """,
                typeof(Av.Skeleton.Controls.AvSkeleton), "Skeleton"),

            ["SliderDemo"] = new(
                """
                <av:AvSlider Value="{Binding Value, Mode=TwoWay}"
                             Min="0" Max="100" Step="1"
                             IsTooltipVisible="True" />
                """,
                typeof(Av.Slider.Controls.AvSlider), "Slider"),

            ["SpaceDemo"] = new(
                """
                <av:AvSpace Size="MD">
                    <av:AvButton Content="保存" Variant="Primary" />
                    <av:AvButton Content="取消" />
                </av:AvSpace>
                """,
                typeof(Av.Space.Controls.AvSpace), "Space"),

            ["StepsDemo"] = new(
                """
                <av:AvSteps Current="{Binding Current, Mode=TwoWay}">
                    <av:AvSteps.Steps>
                        <av:AvStepItem Title="填写信息" Description="第一步" />
                        <av:AvStepItem Title="确认内容" Description="第二步" />
                    </av:AvSteps.Steps>
                </av:AvSteps>
                """,
                typeof(Av.Steps.Controls.AvSteps), "Steps"),

            ["SwitchDemo"] = new(
                """
                <av:AvSwitch Label="启用通知"
                             IsChecked="{Binding Enabled, Mode=TwoWay}" />
                """,
                typeof(Av.Switch.Controls.AvSwitch), "Switch"),

            ["TabsDemo"] = new(
                """
                <av:AvTabs ItemsSource="{Binding Tabs}"
                           SelectedIndex="{Binding Index, Mode=TwoWay}" />
                """,
                typeof(Av.Tabs.Controls.AvTabs), "Tabs"),

            ["TextBoxDemo"] = new(
                """
                <av:AvTextBox Text="{Binding Name, Mode=TwoWay}"
                              Placeholder="请输入名称"
                              IsClearable="True"
                              ShowCount="True"
                              MaxLength="50" />
                """,
                typeof(Av.TextBox.Controls.AvTextBox), "TextBox"),

            ["TimePickerDemo"] = new(
                """
                <av:AvTimePicker SelectedTime="{Binding Time, Mode=TwoWay}"
                                 Format="HH:mm:ss"
                                 Use12Hours="False" />
                """,
                typeof(Av.DatePicker.Controls.AvTimePicker), "TimePicker"),

            ["ToastDemo"] = new(
                """
                ToastService.Show("保存成功", ToastType.Success);
                """,
                null, "Toast"),

            ["TooltipDemo"] = new(
                """
                <Button Content="悬停查看提示" />
                <av:AvTooltip.Tip>这是一条提示</av:AvTooltip.Tip>
                """,
                typeof(Av.Tooltip.Controls.AvTooltip), "Tooltip"),

            ["TopMenuDemo"] = new(
                """
                <av:AvTopMenu ItemsSource="{Binding MenuItems}"
                              SelectedKey="{Binding SelectedKey, Mode=TwoWay}" />
                """,
                typeof(Av.TopMenu.Controls.AvTopMenu), "TopMenu"),

            ["TreeDemo"] = new(
                """
                <av:AvTree ItemsSource="{Binding Nodes}"
                           TreeNodeBinding="Name"
                           SelectionMode="Multiple" />
                """,
                typeof(Av.Tree.Tree), "Tree"),
        };
}
