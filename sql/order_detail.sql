CREATE TABLE dbo.order_detail (
    detail_id      VARCHAR(40)   NOT NULL
        CONSTRAINT DF_order_detail_id DEFAULT ('detail-' + LOWER(REPLACE(NEWID(), '-', ''))),
    checkout_id    VARCHAR(45)   NOT NULL,
    product_id     VARCHAR(40)   NOT NULL,
    sub_invoice_no VARCHAR(30)   NULL,
    shipment_id    VARCHAR(40)   NOT NULL,
    qty            INT           NOT NULL,
    unit_price     DECIMAL(19,4) NOT NULL,
    tax_percent    DECIMAL(5,2)  NOT NULL CONSTRAINT DF_order_detail_tax DEFAULT 0,
    -- other order-detail data: created_by, created_at

    CONSTRAINT PK_order_detail PRIMARY KEY CLUSTERED (detail_id),
    CONSTRAINT CK_order_detail_qty        CHECK (qty > 0),
    CONSTRAINT CK_order_detail_unit_price CHECK (unit_price >= 0),
    CONSTRAINT CK_order_detail_tax        CHECK (tax_percent >= 0 AND tax_percent <= 100)
);

-- Covering index avoids key lookups on hot checkout summary & settlement joins.
CREATE NONCLUSTERED INDEX NCI_order_detail_checkout
    ON dbo.order_detail (checkout_id)
    INCLUDE (sub_invoice_no, qty, unit_price, tax_percent);

CREATE NONCLUSTERED INDEX NCI_order_subinvoice_no
    ON dbo.order_detail (sub_invoice_no)
    WHERE sub_invoice_no IS NOT NULL;
