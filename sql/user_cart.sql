CREATE TABLE dbo.user_cart (
    cart_id    VARCHAR(40) NOT NULL
        CONSTRAINT DF_user_cart_id DEFAULT ('cart-' + LOWER(REPLACE(NEWID(), '-', ''))),
    product_id VARCHAR(40) NOT NULL,
    user_uid   VARCHAR(37) NOT NULL,
    -- other cart data: qty (CHECK > 0), created_at, updated_at

    CONSTRAINT PK_user_cart PRIMARY KEY CLUSTERED (cart_id)
);

CREATE UNIQUE NONCLUSTERED INDEX UNCI_user_cart_user_product
    ON dbo.user_cart (user_uid, product_id);
