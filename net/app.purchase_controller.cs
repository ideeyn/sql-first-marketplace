// Mock controller just for demo on how likely the code was done
using Microsoft.AspNetCore.Mvc;

namespace marketplace.features.purchase;

[LaravelGenerator]
[FlutterGenerator] // this has another story (separate repo), related to automated versioning for endpoints (so swagger and postman-like are optional)
[ApiController]
[Route(AppRoute.Purchase_app.Controller)]
public sealed class PurchaseAppController : ControllerBase
{
    [NeedToken]
    [HttpPost(AppRoute.Purchase_app.preview)]
    public async Task<ActionResult<purchase_preview_DTO>> preview([FromBody] purchase_preview_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(purchase_preview_DTO.dummy());
        (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized(); // this also has another story, related to "kill a specific session" capability

        purchase_preview_model model = await purchase_query.preview(is_dev, language, session, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(purchase_preview_DTO.from_model(model));
    }

    [NeedToken]
    [HttpPost(AppRoute.Purchase_app.checkout)]
    public async Task<ActionResult<purchase_checkout_DTO>> checkout([FromBody] purchase_checkout_decisions_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(purchase_checkout_DTO.dummy());
        (bool is_dev, string language, string session, string idempotency) = (Request.is_dev(), Request.header_language(), Request.header_session(), Request.header_idempotency());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized();
        if (idempotency.missing_in(HttpContext, out var error2)) return StatusCode(500, error2);

        purchase_checkout_model model = await purchase_query.checkout(is_dev, language, session, idempotency, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(purchase_checkout_DTO.from_model(model));
    }

    [NeedToken]
    [HttpGet(AppRoute.Purchase_app.history)]
    public async Task<ActionResult<purchase_history_DTO>> history([FromQuery] purchase_history_fromQuery input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(purchase_history_DTO.dummy());
        (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized();

        purchase_history_model model = await purchase_query.history(is_dev, language, session, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(purchase_history_DTO.from_model(is_dev, model));
    }

    [NeedToken]
    [HttpGet(AppRoute.Purchase_app.detail)]
    public async Task<ActionResult<purchase_detail_DTO>> detail([FromQuery] purchase_detail_fromQuery input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(purchase_detail_DTO.dummy());
        (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized();

        purchase_detail_model model = await purchase_query.detail(is_dev, language, session, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(purchase_detail_DTO.from_model(is_dev, model));
    }

    [NeedToken]
    [HttpPost(AppRoute.Purchase_app.rating)]
    public async Task<ActionResult<purchase_rating_DTO>> rating([FromBody] purchase_rating_fromBody input, CancellationToken ct)
    {
        if (Request.is_dummy()) return Ok(purchase_rating_DTO.dummy());
        (bool is_dev, string language, string session) = (Request.is_dev(), Request.header_language(), Request.header_session());
        if (session.missing_in(HttpContext, out var error)) return StatusCode(500, error);
        if (session.token_invalid()) return Unauthorized();

        purchase_rating_model model = await purchase_query.rating(is_dev, language, session, input, ct);
        if (model.is_force_logout) return Unauthorized();
        if (!model.is_success) return Ok(Failure_DTO.with_message(model.message));

        return Ok(purchase_rating_DTO.from_model(model));
    }
}
