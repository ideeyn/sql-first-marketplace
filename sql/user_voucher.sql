CREATE TABLE dbo.user_voucher (
    claim_id   VARCHAR(40) NOT NULL
        CONSTRAINT DF_user_voucher_id DEFAULT ('claim-' + LOWER(REPLACE(NEWID(), '-', ''))),
    voucher_id VARCHAR(40) NOT NULL,
    user_uid   VARCHAR(37) NOT NULL,
    -- other claim data: claimed_at, checkout_id (nullable, released on expiry), used_at (nullable).

    CONSTRAINT PK_user_voucher PRIMARY KEY CLUSTERED (claim_id)
);

CREATE NONCLUSTERED INDEX NCI_user_voucher_user
    ON dbo.user_voucher (user_uid, voucher_id);
