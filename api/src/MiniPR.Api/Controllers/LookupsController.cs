using Microsoft.AspNetCore.Mvc;
using MiniPR.Application.DTOs.Lookups;
using MiniPR.Application.Interfaces.Services;

namespace MiniPR.Api.Controllers;

/// <summary>
/// وحدة التحكم الخاصة بالقوائم المرجعية (الأقسام والأصناف) دون منطق أعمال مباشر.
/// </summary>
[ApiController]
[Route("api/lookups")]
public sealed class LookupsController : ControllerBase
{
    private readonly ILookupService _lookupService;

    public LookupsController(ILookupService lookupService)
    {
        _lookupService = lookupService;
    }

    /// <summary>
    /// إرجاع قائمة الأقسام المتاحة للاستخدام في النماذج والفلاتر.
    /// </summary>
    [HttpGet("departments")]
    [ProducesResponseType(typeof(IReadOnlyList<DepartmentLookupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentLookupDto>>> GetDepartments(
        CancellationToken cancellationToken)
    {
        var departments = await _lookupService.GetDepartmentsAsync(cancellationToken);
        return Ok(departments);
    }

    /// <summary>
    /// إرجاع قائمة الأصناف مع دعم البحث النصي الاختياري عبر قاعدة البيانات.
    /// </summary>
    [HttpGet("items")]
    [ProducesResponseType(typeof(IReadOnlyList<ItemLookupDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ItemLookupDto>>> GetItems(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var items = await _lookupService.GetItemsAsync(search, cancellationToken);
        return Ok(items);
    }
}
