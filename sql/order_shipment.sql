CREATE TABLE dbo.order_shipment (
    shipment_id      VARCHAR(40)   NOT NULL
        CONSTRAINT DF_order_shipment_id DEFAULT ('ship-' + LOWER(REPLACE(NEWID(), '-', ''))),
    expedition_name  VARCHAR(50)   NULL,
    expedition_type  VARCHAR(50)   NULL,
    expedition_price DECIMAL(19,4) NOT NULL CONSTRAINT DF_order_shipment_price DEFAULT 0,
    -- other shipment data: tracking_no, receiver snapshot, address snapshot (append-only from user_shipment), delivery status, audit timestamps

    CONSTRAINT PK_order_shipment PRIMARY KEY CLUSTERED (shipment_id),
    CONSTRAINT CK_order_shipment_price CHECK (expedition_price >= 0)
);
