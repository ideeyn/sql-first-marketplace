CREATE TABLE dbo.product_master (
    product_id      VARCHAR(40)   NOT NULL
        CONSTRAINT DF_product_master_id DEFAULT ('product-' + LOWER(REPLACE(NEWID(), '-', ''))),
    sku             VARCHAR(50)   NOT NULL,
    company_code    VARCHAR(10)   NOT NULL,
    stock_available INT           NOT NULL CONSTRAINT DF_product_master_stock DEFAULT 0,
    unit_price      DECIMAL(19,4) NOT NULL,
    -- other product data: name, description, category, type, brand, warehouse, weight/dimensions, photos, hide/delete & audit timestamps

    CONSTRAINT PK_product_master PRIMARY KEY CLUSTERED (product_id),
    CONSTRAINT CK_product_master_stock CHECK (stock_available >= 0),
    CONSTRAINT CK_product_master_price CHECK (unit_price >= 0)
);

-- Filtered unique SKU so soft-deleted products don't block re-creation
CREATE UNIQUE NONCLUSTERED INDEX UNCI_product_master_sku
    ON dbo.product_master (sku)
    WHERE deleted_at IS NULL;
