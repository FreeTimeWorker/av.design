using System.Globalization;
using Avalonia;
using Avalonia.Headless.XUnit;
using Av.FormItem.Services;
using Xunit;

namespace Av.FormItem.Tests;

/// <summary>
/// LocalizationService / AdvancedLocalizationService 本地化测试。
/// <para>注：此类加入 Avalonia 集合与 UI 测试串行执行，避免静态单例（LocalizationService.Instance）
/// 在不同测试类间并行时互相覆盖文化设置。静态构造函数把单例重置为默认实例，
/// 防止 FormItemInitializer 测试（按字母序先运行）替换实例后污染本类断言。</para>
/// </summary>
[Collection("Avalonia")]
public class LocalizationServiceTests
{
    static LocalizationServiceTests()
    {
        LocalizationService.Configure(new LocalizationOptions());
    }

    [Fact]
    public void GetString_Returns_Resource_Format_For_Default_Culture()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));

        Assert.Equal("{0} is required", LocalizationService.GetString("Validation.Required"));
    }

    [Fact]
    public void GetString_Formats_Arguments()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));

        Assert.Equal("Name is required", LocalizationService.GetString("Validation.Required", "Name"));
    }

    [Fact]
    public void GetString_Returns_Key_For_Missing_Resource()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));

        Assert.Equal("No.Such.Key", LocalizationService.GetString("No.Such.Key"));
    }

    [Fact]
    public void GetString_Returns_Key_For_Missing_Resource_With_Args()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));

        Assert.Equal("No.Such.Key", LocalizationService.GetString("No.Such.Key", "arg1", "arg2"));
    }

    [Fact]
    public void SetCulture_To_Chinese_Changes_Localized_Message()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));
        LocalizationService.SetCulture(new CultureInfo("zh-CN"));

        Assert.Equal("名称 为必填项", LocalizationService.GetString("Validation.Required", "名称"));

        LocalizationService.SetCulture(new CultureInfo("en-US"));
    }

    [Fact]
    public void CultureChanged_Raised_When_Culture_Changes()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));
        CultureChangedEventArgs? captured = null;
        LocalizationService.CultureChanged += (_, e) => captured = e;

        LocalizationService.SetCulture(new CultureInfo("zh-CN"));

        Assert.NotNull(captured);
        Assert.Equal("en-US", captured!.OldCulture.Name);
        Assert.Equal("zh-CN", captured.NewCulture.Name);

        LocalizationService.SetCulture(new CultureInfo("en-US"));
    }

    [Fact]
    public void CultureChanged_Not_Raised_When_Culture_Unchanged()
    {
        LocalizationService.SetCulture(new CultureInfo("en-US"));
        var count = 0;
        LocalizationService.CultureChanged += (_, _) => count++;

        LocalizationService.SetCulture(new CultureInfo("en-US"));

        Assert.Equal(0, count);
    }

    [Fact]
    public void SupportedCultures_Contains_En_And_Zh()
    {
        var names = LocalizationService.SupportedCultures.Select(c => c.Name).ToArray();
        Assert.Contains("en-US", names);
        Assert.Contains("zh-CN", names);
    }

    [Fact]
    public void IsCultureSupported_Returns_True_Only_For_Supported_Cultures()
    {
        Assert.True(LocalizationService.IsCultureSupported(new CultureInfo("en-US")));
        Assert.True(LocalizationService.IsCultureSupported(new CultureInfo("zh-CN")));
        Assert.False(LocalizationService.IsCultureSupported(new CultureInfo("fr-FR")));
    }

    [Fact]
    public void AdvancedLocalizationService_Default_Culture_From_Options()
    {
        var service = new AdvancedLocalizationService(new LocalizationOptions
        {
            EnableAutoCultureDetection = false,
            DefaultCulture = new CultureInfo("en-US"),
            SupportedCultures = new[] { new CultureInfo("en-US"), new CultureInfo("zh-CN") }
        });

        Assert.Equal("en-US", service.CurrentCulture.Name);
        Assert.Equal("Name is required", service.GetString("Validation.Required", "Name"));
    }
}

/// <summary>
/// ThemeService 主题服务测试（只测初始化/资源查询等无副作用路径）。
/// <para>注：不测试 SetTheme/ToggleTheme——该操作会改变全局 Application.RequestedThemeVariant，
/// 触发所有已创建 FormItem 的 OnThemeChanged → Dispatcher.Post(Render) → 递归 SetTheme 的回调链，
/// 在 headless 下会导致测试进程挂起（组件回调链重入问题，见报告）。</para>
/// </summary>
[Collection("Avalonia")]
public class ThemeServiceTests
{
    [AvaloniaFact]
    public void Initialize_Throws_On_Null_Application()
    {
        Assert.Throws<ArgumentNullException>(() => ThemeService.Initialize(null!));
    }

    [AvaloniaFact]
    public void Initialize_Sets_CurrentTheme_From_Application()
    {
        ThemeService.Initialize(Application.Current!);
        Assert.NotNull(ThemeService.CurrentTheme);
    }

    [AvaloniaFact]
    public void GetThemeResource_Returns_Null_For_Unknown_Key()
    {
        ThemeService.Initialize(Application.Current!);

        Assert.Null(ThemeService.GetThemeResource("Av.FormItem.NoSuchResource"));
        Assert.Null(ThemeService.GetThemeResource<string>("Av.FormItem.NoSuchResource"));
    }
}

/// <summary>
/// FormItemInitializer 初始化服务测试。
/// </summary>
[Collection("Avalonia")]
public class FormItemInitializerTests
{
    [AvaloniaFact]
    public void QuickInitialize_Is_Idempotent_And_Reset_Works()
    {
        FormItemInitializer.Reset();
        FormItemInitializer.QuickInitialize(Application.Current!);

        Assert.True(FormItemInitializer.IsInitialized);

        FormItemInitializer.QuickInitialize(Application.Current!);
        Assert.True(FormItemInitializer.IsInitialized);

        FormItemInitializer.Reset();
        Assert.False(FormItemInitializer.IsInitialized);

        // 恢复默认本地化实例，避免污染后续测试
        LocalizationService.Configure(new LocalizationOptions());
    }

    [AvaloniaFact]
    public void InitializeForChinese_Sets_Chinese_Culture()
    {
        FormItemInitializer.Reset();
        FormItemInitializer.InitializeForChinese(Application.Current!);

        Assert.True(FormItemInitializer.IsInitialized);
        Assert.Equal("zh-CN", LocalizationService.CurrentCulture.Name);

        FormItemInitializer.Reset();
        LocalizationService.Configure(new LocalizationOptions());
        LocalizationService.SetCulture(new CultureInfo("en-US"));
    }

    [AvaloniaFact]
    public void Initialize_With_Custom_Localization_Options()
    {
        FormItemInitializer.Reset();
        FormItemInitializer.Initialize(Application.Current!, new LocalizationOptions
        {
            EnableAutoCultureDetection = false,
            DefaultCulture = new CultureInfo("en-US"),
            SupportedCultures = new[] { new CultureInfo("en-US") }
        });

        Assert.True(FormItemInitializer.IsInitialized);
        Assert.Equal("en-US", LocalizationService.CurrentCulture.Name);

        FormItemInitializer.Reset();
        LocalizationService.Configure(new LocalizationOptions());
    }
}
