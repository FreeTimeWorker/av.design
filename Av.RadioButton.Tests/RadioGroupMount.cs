using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Templates;
using Avalonia.Layout;
using Avalonia.Styling;
using Avalonia.Threading;
using Av.RadioButton.Controls;

namespace Av.RadioButton.Tests;

/// <summary>
/// AvRadioGroup 测试挂载辅助。
/// <para>测试 App 保持 FluentTheme（规则：不往 App.axaml 加组件主题），自定义派生 ItemsControl
/// 拿不到 FluentTheme 的 ItemsControl ControlTheme，需在测试内显式提供 ItemsControl 风格
/// ControlTheme（ItemsPresenter 模板）以触发容器生成 —— 属于测试环境适配，不涉及组件逻辑。</para>
/// </summary>
internal static class RadioGroupMount
{
    public static ControlTheme ItemsControlTheme()
    {
        return new ControlTheme(typeof(AvRadioGroup))
        {
            Setters =
            {
                new Setter(ItemsControl.ItemsPanelProperty, new FuncTemplate<Panel>(() => new StackPanel())),
                new Setter(ItemsControl.TemplateProperty,
                    new FuncControlTemplate((control, scope) => new ItemsPresenter
                    {
                        Name = "PART_ItemsPresenter",
                        [~ItemsPresenter.ItemsPanelProperty] = control[~ItemsControl.ItemsPanelProperty],
                    })),
            }
        };
    }

    /// <summary>挂载组控件到窗口并触发布局，返回窗口（测试结束需 Close）。</summary>
    public static Window Mount(AvRadioGroup group)
    {
        group.Theme = ItemsControlTheme();
        var window = new Window { Width = 400, Height = 200, Content = group };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    /// <summary>获取已生成（realized）的 AvRadioButton 子项。</summary>
    public static List<AvRadioButton> Realized(AvRadioGroup group)
    {
        return group.GetRealizedContainers().OfType<AvRadioButton>().ToList();
    }
}
