using Microsoft.AspNetCore.Mvc;
using UnifiedCheckout.Api.Application;
using UnifiedCheckout.Api.Domain;

namespace UnifiedCheckout.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class CatalogController(CheckoutService checkoutService) : ControllerBase
{
    [HttpGet("stores")]
    public async Task<ActionResult<IReadOnlyList<StoreDto>>> GetStores(CancellationToken ct)
    {
        return Ok(await checkoutService.GetStoresAsync(ct));
    }

    [HttpGet("catalog")]
    public async Task<ActionResult<IReadOnlyList<CatalogItemDto>>> GetCatalog(
        [FromQuery] string storeId = "SP-PAULISTA",
        [FromQuery] SalesChannel? channel = null,
        CancellationToken ct = default)
    {
        return Ok(await checkoutService.GetCatalogAsync(storeId, channel, ct));
    }
}
