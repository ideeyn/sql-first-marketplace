// Example on how the stored-procedure calls are done:

using System.Data;
using System.Xml.Linq;
using Microsoft.Data.SqlClient;

namespace marketplace.features.purchase;

public static partial class purchase_query
{
    public static async Task<purchase_preview_model> preview(
        bool is_dev, string language, string session, purchase_preview_fromBody input, CancellationToken ct)
    {
        await using var conn = new SqlConnection(GLOBAL.ConnectionString_mssql(is_dev));
        await conn.OpenAsync(ct);

        await using var cmd = new SqlCommand(
            "EXEC dbo.sp_purchase_preview @session_key, @language, @product_ids_csv, @shipments_xml, @vouchers_xml", conn)
        {
            CommandType = CommandType.Text
        };
        cmd.Parameters.AddWithValue("@session_key", session);
        cmd.Parameters.AddWithValue("@language", language);
        cmd.Parameters.AddWithValue("@product_ids_csv", string.Join(",", input.product_ids));
        cmd.Parameters.AddWithValue("@shipments_xml", to_xml("shipments", input.shipments).nullable());
        cmd.Parameters.AddWithValue("@vouchers_xml", to_xml("vouchers", input.vouchers).nullable());
        // why I used positional argument and addwithvalue instead of explicit types? because not many that know API
        // while many of them might change the procedure parameter names or types. so this is just my pragmatic take,
        // this will work as long the param orders are not changed. 

        await using var reader = await cmd.ExecuteReaderAsync(ct);
        return await purchase_preview_model.from_reader_async(reader, ct) ?? new();
    }

    // checkout, history, detail, rating follow the exact same thin proc-dispatch pattern
    private static string? to_xml<T>(string root, List<T>? items)
        => items is { Count: > 0 } ? new XElement(root /* serialized rows */).ToString(SaveOptions.DisableFormatting) : null;
}
