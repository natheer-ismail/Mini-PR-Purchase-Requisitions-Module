using Microsoft.AspNetCore.Mvc;
using MiniPR.Application.DTOs.Common;
using MiniPR.Application.DTOs.PurchaseRequests;
using MiniPR.Application.Interfaces.Services;

namespace MiniPR.Api.Controllers;

/// <summary>
/// وحدة التحكم الخاصة بعمليات طلبات الشراء ودورة اعتمادها؛ تفوّض كامل منطق الأعمال إلى طبقة الخدمات.
/// </summary>
[ApiController]
[Route("api/purchase-requests")]
public sealed class PurchaseRequestsController : ControllerBase
{
    private readonly IPurchaseRequestService _purchaseRequestService;

    public PurchaseRequestsController(IPurchaseRequestService purchaseRequestService)
    {
        _purchaseRequestService = purchaseRequestService;
    }

    /// <summary>
    /// جلب قائمة طلبات الشراء مع البحث والتصفية والترقيم من جهة الخادم.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<PurchaseRequestListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResponse<PurchaseRequestListItemDto>>> GetAll(
        [FromQuery] PurchaseRequestQueryDto query,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseRequestService.GetAllAsync(query, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// جلب التفاصيل الكاملة لطلب شراء محدد مع جميع أسطره.
    /// </summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> GetById(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseRequestService.GetByIdAsync(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// إنشاء طلب شراء جديد بحالة مسودة مع احتساب الإجماليات من جهة الخادم فقط.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> Create(
        [FromBody] CreatePurchaseRequestDto request,
        CancellationToken cancellationToken)
    {
        var created = await _purchaseRequestService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// تعديل طلب شراء موجود واستبدال أسطره (مسموح للمسودات فقط).
    /// </summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> Update(
        int id,
        [FromBody] UpdatePurchaseRequestDto request,
        CancellationToken cancellationToken)
    {
        var updated = await _purchaseRequestService.UpdateAsync(id, request, cancellationToken);
        return Ok(updated);
    }

    /// <summary>
    /// حذف طلب شراء في حالة مسودة مع حذف أسطره تلقائياً عبر Cascade.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        int id,
        CancellationToken cancellationToken)
    {
        await _purchaseRequestService.DeleteAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// إرسال طلب الشراء للاعتماد (انتقال من Draft إلى Submitted فقط).
    /// </summary>
    [HttpPost("{id:int}/submit")]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> Submit(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseRequestService.SubmitAsync(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// اعتماد طلب شراء مُرسل (انتقال من Submitted إلى Approved فقط).
    /// </summary>
    [HttpPost("{id:int}/approve")]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> Approve(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseRequestService.ApproveAsync(id, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// رفض طلب شراء مُرسل مع تسجيل سبب رفض إلزامي في حقل الملاحظات.
    /// </summary>
    [HttpPost("{id:int}/reject")]
    [ProducesResponseType(typeof(PurchaseRequestDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PurchaseRequestDetailsDto>> Reject(
        int id,
        [FromBody] RejectPurchaseRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _purchaseRequestService.RejectAsync(id, request, cancellationToken);
        return Ok(result);
    }
}
