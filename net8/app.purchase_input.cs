// Minimal mock input shapes for the purchase slice

namespace marketplace.features.purchase;

public sealed class purchase_checkout_decisions_fromBody : purchase_preview_fromBody
{
    public decimal? expected_total { get; set; }
}

public class purchase_preview_fromBody
{
    public required List<string> product_ids { get; set; }
    public List<purchase_preview_shipment>? shipments { get; set; }
    public List<purchase_preview_voucher>? vouchers { get; set; }

    public sealed class purchase_preview_shipment
    {
        public required List<string> product_ids { get; set; }
        public string? address_id { get; set; }
        // other shipment fields: note, self_pickup_branch_id
    }

    public sealed class purchase_preview_voucher
    {
        public required string id { get; set; }
        public required List<string> product_ids { get; set; }
    }
}

public sealed class purchase_history_fromQuery
{
    public int? page_number { get; set; }
    public int? page_size { get; set; }
}

public sealed class purchase_detail_fromQuery
{
    public required string purchase_id { get; set; }
}

public sealed class purchase_rating_fromBody
{
    public required List<purchase_rating_item> items { get; set; }

    public sealed class purchase_rating_item
    {
        public required string detail_id { get; set; }
        public required byte rating { get; set; }
        public string? comment { get; set; }
    }
}
