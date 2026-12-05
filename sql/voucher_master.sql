CREATE TABLE dbo.voucher_master (
    voucher_id VARCHAR(40) NOT NULL CONSTRAINT DF_voucher_master_id DEFAULT (
        'voucher-' + LOWER(REPLACE(NEWID(), '-', ''))
    ),
    -- other voucher data:
    --   identity & display : claim_code, title, description, photo
    --   validity window    : start_date, end_date (CHECK start_date <= end_date), daily_start_time, daily_end_time
    --   multi-level scopes : per_transaction, per_company, per_shipment, per_product (4 bit flags)
    --   targeting & limits : company_code (nullable), product_id (nullable), claim_quota, min_qty, min_spend
    --   discount math      : discount_flat, discount_percent (0..100), discount_percent_upto
    --   lifecycle & audit  : created_by, created_at, edited_at, hidden_at, deleted_at
    
    CONSTRAINT PK_voucher_master PRIMARY KEY CLUSTERED (voucher_id),
    CONSTRAINT CK_voucher_types CHECK (
        CAST(per_product AS INT) + CAST(per_shipment AS INT) + CAST(per_company AS INT) + CAST(per_transaction AS INT) = 1
    )
    -- just as an example. I actually added more constraints here, just to enforce some things to lower data mistake possibilities
);