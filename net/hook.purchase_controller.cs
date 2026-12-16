// Sanitized reference controller: retry-safe payment webhook
// Gateways stop retrying on any 200 OK; transient DB/settlement errors must return 500 loudly.

using Microsoft.AspNetCore.Mvc;

namespace marketplace.features.purchase;

[ApiController]
[Route("hook/purchase")]
public sealed class PurchaseHookController : ControllerBase
{
    [HttpPost("pay")]
    public async Task<ActionResult<purchase_pay_DTO>> pay(
        [FromBody] purchase_pay_fromBody input,
        CancellationToken ct)
    {
        if (Request.xendit_token_invalid())
            return Unauthorized();

        purchase_pay_model model = await purchase_query.pay(Request.is_dev(), input, ct);
        if (!model.is_success)
            return StatusCode(500, Failure_DTO.with_message(model.message));

        return Ok(purchase_pay_DTO.from_model(model));
    }
}
