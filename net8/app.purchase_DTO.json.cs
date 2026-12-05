// mock DTO, just to demonstrate how likely I built it.

namespace marketplace.features.purchase;

public sealed record purchase_preview_DTO
{
    public required bool is_success { get; init; }
    public required string message { get; init; }
    public required decimal grand_total { get; init; }
    // other nested DTOs: user_addresses, companies -> shipments -> items, vouchers
    // it could also do server-driven UI concepts, where you decide from server what button and UI to show

    public static purchase_preview_DTO from_model(purchase_preview_model model) => new()
    {
        is_success = model.is_success,
        message = model.message,
        grand_total = model.grand_total
    };

    public static purchase_preview_DTO dummy() => new()
    {
        is_success = true,
        message = "Dummy preview",
        grand_total = 150000
    };
}

public sealed record purchase_checkout_DTO
{
    public required bool is_success { get; init; }
    public required string message { get; init; }
    public required string checkout_id { get; init; }
    public required string payment_url { get; init; }

    public static purchase_checkout_DTO from_model(purchase_checkout_model model) => new()
    {
        is_success = model.is_success,
        message = model.message,
        checkout_id = model.checkout_id,
        payment_url = model.payment_url
    };

    public static purchase_checkout_DTO dummy() => new()
    {
        is_success = true,
        message = "Dummy checkout",
        checkout_id = "checkout-00000000000000000000000000000000",
        payment_url = "https://checkout.example.com/session"
    };
}

// purchase_history_DTO, purchase_detail_DTO, purchase_rating_DTO follow the same pattern
