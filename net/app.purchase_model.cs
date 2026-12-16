// Minimal mock models mapped from multi-resultset SqlDataReader

using Microsoft.Data.SqlClient;

namespace marketplace.features.purchase;

public sealed class purchase_preview_model
{
    public bool is_force_logout { get; set; }
    public bool is_success { get; set; }
    public string message { get; set; } = "";
    public decimal grand_total { get; set; }
    // other nested models: user_addresses, companies -> shipments -> items, vouchers

    public static Task<purchase_preview_model?> from_reader_async(SqlDataReader reader, CancellationToken ct)
        => Task.FromResult<purchase_preview_model?>(new());
}

public sealed class purchase_checkout_model
{
    public bool is_force_logout { get; set; }
    public bool is_success { get; set; }
    public string message { get; set; } = "";
    public string checkout_id { get; set; } = "";
    public string payment_url { get; set; } = "";
}

// purchase_history_model, purchase_detail_model, purchase_rating_model follow the same shape
