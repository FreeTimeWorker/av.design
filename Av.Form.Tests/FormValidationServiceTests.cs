using Avalonia.Headless.XUnit;
using Av.FormItem.Controls;
using Av.Form.Services;
using Xunit;

namespace Av.Form.Tests;

/// <summary>
/// FormValidationService 校验服务测试。
/// <para>注意：FormValidationService.ValidateAsync 内部用 <c>Task.Run</c> 在线程池线程上校验 FormItem，
/// 而 Avalonia 控件有线程亲和性 —— 实测抛出 "The calling thread cannot access this object because a different
/// thread owns it."，被服务外层 catch 吞成 FieldName="System"/VALIDATION_EXCEPTION 错误；
/// 同步 <c>Validate()</c>（GetAwaiter().GetResult()）在 headless 下还会导致宿主进程挂起。
/// 因此本类只测不经过 Task.Run 的路径（空集合 / ValidateSingleItem 直调 / 手工构造结果），
/// 并行校验缺陷详见最终报告。</para>
/// </summary>
[Collection("Avalonia")]
public class FormValidationServiceTests
{
    [Fact]
    public async Task ValidateAsync_Null_Throws_ArgumentNullException()
    {
        var service = new FormValidationService();

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.ValidateAsync(null!));
    }

    [AvaloniaFact]
    public async Task ValidateAsync_Empty_Collection_Returns_Valid()
    {
        var service = new FormValidationService();

        var result = await service.ValidateAsync(Array.Empty<Av.FormItem.Controls.FormItem>());

        Assert.True(result.IsValid);
        Assert.Empty(result.Errors);
        Assert.Equal(0, result.ValidatedItemsCount);
    }

    [AvaloniaFact]
    public void ValidateSingleItem_Null_Returns_Null()
    {
        var service = new FormValidationService();
        Assert.Null(service.ValidateSingleItem(null!));
    }

    [AvaloniaFact]
    public void ValidateSingleItem_Valid_Returns_Null()
    {
        var service = new FormValidationService();
        Assert.Null(service.ValidateSingleItem(new Av.FormItem.Controls.FormItem()));
    }

    [AvaloniaFact]
    public void ValidateSingleItem_Invalid_Returns_ValidationError()
    {
        var service = new FormValidationService();
        var item = new Av.FormItem.Controls.FormItem { Name = "n", CustomValidator = _ => "err" };

        var error = service.ValidateSingleItem(item);

        Assert.NotNull(error);
        Assert.Equal("n", error!.FieldName);
        Assert.Equal("err", error.ErrorMessage);
        Assert.Equal("VALIDATION_FAILED", error.ErrorCode);
    }

    [AvaloniaFact]
    public void GroupErrorsByField_Groups_Errors_By_FieldName()
    {
        var service = new FormValidationService();
        var result = new Av.Form.Models.ValidationResult();
        result.Errors.Add(new Av.Form.Models.ValidationError { FieldName = "a", ErrorMessage = "1" });
        result.Errors.Add(new Av.Form.Models.ValidationError { FieldName = "b", ErrorMessage = "2" });
        result.Errors.Add(new Av.Form.Models.ValidationError { FieldName = "a", ErrorMessage = "3" });

        var groups = service.GroupErrorsByField(result);

        Assert.Equal(2, groups.Count);
        Assert.Equal(2, groups["a"].Count);
        Assert.Single(groups["b"]);
    }

    [AvaloniaFact]
    public void GetValidationSummary_Computes_Counts_And_SuccessRate()
    {
        var service = new FormValidationService();
        var result = new Av.Form.Models.ValidationResult();
        result.ValidatedItemsCount = 2;
        result.IsValid = false;
        result.Errors.Add(new Av.Form.Models.ValidationError { FieldName = "n" });

        var summary = service.GetValidationSummary(result);

        Assert.Equal(2, summary.TotalFields);
        Assert.Equal(1, summary.ValidFields);
        Assert.Equal(1, summary.InvalidFields);
        Assert.False(summary.IsValid);
        Assert.Equal(0.5, summary.SuccessRate);
    }

    [AvaloniaFact]
    public void GetValidationSummary_Empty_Result_Has_Success_Rate_One()
    {
        var service = new FormValidationService();
        // 空集合不经过 Task.Run 路径，可安全调用
        var result = service.Validate(Array.Empty<Av.FormItem.Controls.FormItem>());

        var summary = service.GetValidationSummary(result);

        Assert.Equal(0, summary.TotalFields);
        Assert.Equal(1.0, summary.SuccessRate);
    }
}
