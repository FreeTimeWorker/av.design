using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using System.Runtime.CompilerServices;

namespace Av.Loading.Controls;

public partial class AvLoading
{
    #region 附加属性（G3.1：任何 Control 可挂载 Loading Overlay）

    /// <summary>是否在目标控件上叠加加载遮罩（AdornerLayer 承载，不侵入目标模板/布局）。</summary>
    public static readonly AttachedProperty<bool> IsLoadingProperty =
        AvaloniaProperty.RegisterAttached<AvLoading, Control, bool>("IsLoading", false);

    /// <summary>叠加层提示文案（null/空白 = 只显示转圈）。</summary>
    public static readonly AttachedProperty<string?> TipProperty =
        AvaloniaProperty.RegisterAttached<AvLoading, Control, string?>("Tip", null);

    /// <summary>读取目标控件是否正在显示加载遮罩。</summary>
    public static bool GetIsLoading(Control element) => element.GetValue(IsLoadingProperty);

    /// <summary>设置目标控件是否显示加载遮罩。置 <c>true</c> 时经 AdornerLayer 挂上叠加层，置 <c>false</c> 时卸载。</summary>
    public static void SetIsLoading(Control element, bool value) => element.SetValue(IsLoadingProperty, value);

    /// <summary>读取目标控件的遮罩提示文案。</summary>
    public static string? GetTip(Control element) => element.GetValue(TipProperty);

    /// <summary>设置遮罩提示文案；遮罩正在显示时会立即刷新。</summary>
    public static void SetTip(Control element, string? value) => element.SetValue(TipProperty, value);

    #endregion

    /// <summary>目标 → 叠加层宿主（同一目标重复开关复用实例，避免 Adorner 反复建/拆）。</summary>
    private static readonly ConditionalWeakTable<Control, LoadingOverlayHost> Hosts = new();

    internal static void OnIsLoadingPropertyChanged(Control target, AvaloniaPropertyChangedEventArgs e)
        => UpdateOverlay(target, e.NewValue is true);

    internal static void OnTipPropertyChanged(Control target, AvaloniaPropertyChangedEventArgs e)
    {
        // 提示变化只在遮罩已显示时刷新（未显示时由下一次 UpdateOverlay 一并带出）
        if (GetIsLoading(target))
        {
            UpdateOverlay(target, true);
        }
    }

    private static void UpdateOverlay(Control target, bool show)
    {
        if (!show)
        {
            if (Hosts.TryGetValue(target, out var host))
            {
                host.Detach();
                Hosts.Remove(target);
            }
            return;
        }

        var overlayHost = Hosts.GetValue(target, static t => new LoadingOverlayHost(t));
        overlayHost.Refresh(GetTip(target));
    }

    /// <summary>
    /// 单个目标的叠加层托管：负责 Adorner 挂/卸与目标挂树时序。
    /// 目标尚未挂入可视树 / 无 AdornerLayer 时挂起，待 AttachedToVisualTree 后再补挂。
    /// </summary>
    private sealed class LoadingOverlayHost
    {
        private readonly Control _target;
        private readonly AvLoadingOverlay _overlay = new();
        private bool _attached;
        private bool _retryPosted;

        public LoadingOverlayHost(Control target)
        {
            _target = target;
        }

        public void Refresh(string? tip)
        {
            _overlay.Tip = tip;
            if (!_attached)
            {
                Attach();
            }
        }

        private void Attach()
        {
            if (_target.GetVisualParent() == null)
            {
                _target.AttachedToVisualTree += OnTargetAttached;
                return;
            }

            var layer = AdornerLayer.GetAdornerLayer(_target);
            if (layer == null)
            {
                // 挂树事件瞬间 AdornerLayer 可能尚未就绪：事件外补一帧重试
                if (!_retryPosted)
                {
                    _retryPosted = true;
                    Avalonia.Threading.Dispatcher.UIThread.Post(() =>
                    {
                        _retryPosted = false;
                        if (!_attached)
                        {
                            Attach();
                        }
                    }, Avalonia.Threading.DispatcherPriority.Background);
                }
                return;
            }

            // Adorner 内容按目标 bounds 参与测量；无需裁剪处理（Avalonia 12 无 AdornerLayer.IsClipEnabled）
            AdornerLayer.SetAdorner(_target, _overlay);
            _attached = true;
            // 目标离开可视树（宿主窗口关闭/内容切换）→ 自动卸载遮罩，避免孤儿 Adorner 残留
            _target.DetachedFromVisualTree += OnTargetDetached;
        }

        private void OnTargetAttached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _target.AttachedToVisualTree -= OnTargetAttached;
            Attach();
        }

        private void OnTargetDetached(object? sender, VisualTreeAttachmentEventArgs e)
        {
            _target.DetachedFromVisualTree -= OnTargetDetached;
            DetachCore();
        }

        public void Detach()
        {
            _target.AttachedToVisualTree -= OnTargetAttached;
            _target.DetachedFromVisualTree -= OnTargetDetached;
            DetachCore();
        }

        private void DetachCore()
        {
            if (_attached)
            {
                AdornerLayer.SetAdorner(_target, null);
                _attached = false;
            }
        }
    }
}
