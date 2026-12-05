CREATE TABLE dbo.order_header (
    checkout_id VARCHAR(45) NOT NULL CONSTRAINT DF_order_header_id DEFAULT (
        'checkout-' + LOWER(REPLACE(NEWID(), '-', ''))
    ),
    invoice_no VARCHAR(20) NULL,
    user_uid VARCHAR(37) NOT NULL,
    idempotency_key VARCHAR(64) NULL,
    payment_expiry DATETIME2(3) NULL,
    payment_actual_bill DECIMAL(19, 4) NULL,
    payment_actual_paid DECIMAL(19, 4) NULL,
    stock_restore_at DATETIME2(3) NULL,
    -- other header data: paid_at, payment_gateway_id, payment_method, payment_channel, payment_url, gateway_fee, audit timestamps
    CONSTRAINT PK_order_header PRIMARY KEY CLUSTERED (checkout_id),
    CONSTRAINT CK_order_header_invoice_no CHECK (
        invoice_no IS NULL
        OR LEN(LTRIM(RTRIM(invoice_no))) > 0
    ),
    CONSTRAINT CK_order_header_bill CHECK (
        payment_actual_bill IS NULL
        OR payment_actual_bill >= 0
    ),
    CONSTRAINT CK_order_header_paid CHECK (
        payment_actual_paid IS NULL
        OR payment_actual_paid >= 0
    )
);

-- Only unpaid, unrestored checkouts stay in this index for fast expiry sweeps
CREATE NONCLUSTERED
INDEX NCI_order_header_pending ON dbo.order_header (payment_expiry)
WHERE
    invoice_no IS NULL
    AND stock_restore_at IS NULL;

-- Enforces unique invoice numbers while permitting multiple NULL pending rows
CREATE UNIQUE NONCLUSTERED
INDEX UNCI_order_invoice_no ON dbo.order_header (invoice_no)
WHERE
    invoice_no IS NOT NULL;

-- Prevents duplicate checkouts on post-commit network retries per user
CREATE UNIQUE NONCLUSTERED
INDEX UNCI_order_header_idempotency ON dbo.order_header (user_uid, idempotency_key)
WHERE
    idempotency_key IS NOT NULL;