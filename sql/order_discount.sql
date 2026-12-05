CREATE TABLE dbo.order_discount (
    surrogate_key   VARCHAR(40)   NOT NULL
        CONSTRAINT DF_order_discount_id DEFAULT ('disc-' + LOWER(REPLACE(NEWID(), '-', ''))),
    detail_id       VARCHAR(40)   NULL,
    voucher_id      VARCHAR(40)   NOT NULL,
    discount_amount DECIMAL(19,4) NOT NULL,
    -- other order-voucher data: shipment_id (nullable for courier-level vouchers), claim_id, scope_level, audit timestamps

    CONSTRAINT PK_order_discount PRIMARY KEY CLUSTERED (surrogate_key),
    CONSTRAINT CK_order_discount_amount CHECK (discount_amount >= 0)
);

CREATE NONCLUSTERED INDEX NCI_order_discount_detail
    ON dbo.order_discount (detail_id)
    WHERE detail_id IS NOT NULL;
