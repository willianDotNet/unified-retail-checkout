using Microsoft.AspNetCore.Mvc;
using UnifiedCheckout.Api.Application;

namespace UnifiedCheckout.Api.Controllers;

[ApiController]
[Route("api/checkout")]
public sealed class CheckoutController(CheckoutService checkoutService) : ControllerBase
{
    [HttpPost("quote")]
    public async Task<ActionResult<QuoteResponse>> CalculateQuote(
        [FromBody] QuoteRequest request,
        CancellationToken ct)
    {
        return Ok(await checkoutService.CalculateQuoteAsync(request, ct));
    }

    [HttpPost("orders")]
    public async Task<ActionResult<OrderResponse>> PlaceOrder(
        [FromBody] CheckoutRequest request,
        CancellationToken ct)
    {
        var order = await checkoutService.PlaceOrderAsync(request, ct);
        return CreatedAtAction(nameof(GetOrderById), new { id = order.Id }, order);
    }

    [HttpGet("orders")]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> GetOrders(CancellationToken ct)
    {
        return Ok(await checkoutService.GetOrdersAsync(ct));
    }

    [HttpGet("orders/{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetOrderById(Guid id, CancellationToken ct)
    {
        return Ok(await checkoutService.GetOrderByIdAsync(id, ct));
    }

    [HttpPost("orders/{id:guid}/return")]
    public async Task<ActionResult<OrderResponse>> ProcessReturn(
        Guid id,
        [FromBody] ReturnRequest request,
        CancellationToken ct)
    {
        return Ok(await checkoutService.ProcessReturnAsync(id, request, ct));
    }

    [HttpGet("reconciliation")]
    public async Task<ActionResult<ReconciliationReportDto>> GetReconciliation(CancellationToken ct)
    {
        return Ok(await checkoutService.GetReconciliationReportAsync(ct));
    }
}
