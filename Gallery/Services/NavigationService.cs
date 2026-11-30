using AvGallery.State;
using AvGallery.ViewModels;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace AvGallery.Services;

public class NavigationService
{
    private readonly Stack<object> _history = new();
    private readonly Dictionary<string, object> _routePages = new();
    public event Action<object>? Navigated;

    public object? CurrentViewModel => _history.Count > 0 ? _history.Peek() : null;
    public void NavigateTo(string route,bool loadState=false)
    {
        var segments = route.Split('/');
        var mainRoute = segments[0];
        if (!_routePages.TryGetValue(mainRoute, out var mainVM))
        {
            throw new ArgumentException($"No ViewModel found for route: {mainRoute}");
        }
        if (_history.Count == 0 || _history.Peek() != mainVM)
        {
            _history.Push(mainVM);
            if (loadState) 
            {
                (mainVM as IStateful)?.LoadState(); // 确保状态被加载
            }
            Navigated?.Invoke(mainVM);
        }
        // 如果有二级页面，调用ShowSubPage
        if (segments.Length > 1)
        {
            var subPage = string.Join('/', segments, 1, segments.Length - 1);
            var showSubPageMethod = mainVM.GetType().GetMethod(nameof(SubPageContainerViewModel.ShowSubPage), BindingFlags.Public | BindingFlags.Instance);
            if (showSubPageMethod != null)
            {
                showSubPageMethod.Invoke(mainVM, new object[] { subPage, loadState });
            }
        }
    }

    public void GoBack()
    {
        if (_history.Count > 1)
        {
            _history.Pop();
            var vm = _history.Peek();
            // 处理二级页面回退（如果有需要，可扩展）
            Navigated?.Invoke(vm);
        }
    }
    public void GoBackTo(string route)
    {
        if (_routePages.TryGetValue(route, out var vm))
        {
            while (_history.Count > 1 && _history.Peek() != vm)
            {
                _history.Pop();
            }
            Navigated?.Invoke(_history.Peek());
        }
    }

    public object? GetPage(string route)
    {
        return _routePages.TryGetValue(route, out var vm) ? vm : null;
    }

    public void Replace(string route, Func<object> viewModelFactory)
    {
        var vm = _routePages.TryGetValue(route, out var existingVm)
            ? existingVm
            : viewModelFactory();

        _routePages[route] = vm;

        if (_history.Count > 0)
            _history.Pop(); // 移除当前页面

        _history.Push(vm); // 压入新页面
        Navigated?.Invoke(vm);
    }

    public void InitializeRoutes(Dictionary<string, Func<object>> routeFactories)
    {
        foreach (var kvp in routeFactories)
        {
            if (!_routePages.ContainsKey(kvp.Key))
            {
                var vm = kvp.Value();
                _routePages[kvp.Key] = vm;
            }
        }
    }
}
