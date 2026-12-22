# SQL-First Marketplace Backend Architecture (.NET 10 + Existing SQL Server)

A live app with about `25,000 base users` *(iOS & Android)* need to re-design its marketplace. So I document what I did during the migration here, as my architectural take.

> This is just an architecture reference snapshot (not a runnable or maintained template). My focus is on design decisions and flow patterns. I stripped all company names, credentials, and proprietary identifiers on purpose.

---

## Context & Constraints

- **Live traffic**: `~25,000 active users` on iOS and Android (Flutter) + dashboard web admin (Laravel).
- **What it was before**:
  - Stock lived in `SQL-Server`, while cart and checkout are in `Postgres`. Data drift happened, because the old API couldn't "wrap" them in one TRAN. so it might write/update only to one DB but failed to do to the other DB.
  - The old one is simply, you can only checkout a single product at a time. It is an add-on feature on the app, like, nice to have. You can see, why I need to redesign this when it becomes one of app's main direction.
- **Stacks**: from the third-party team, it is `Express with Postgres` and a connection to our SQL-Server. My job is to `bring-them-home` to `all SQL-Server with .NET10` due to team's Microsoft-centric habit. ~75% of our team know SQL-Server and C# (mainly VB) already, but no one used Postgres or Express before. Worth to note, our SQL-Server is shared with a legacy desktop ERP, so yes I lose some advantages that are only available in newer SQL-Server.
- **Team size**: the people assigned to this task are 3. `one leader` mainly to give direction (not necessarily do the code), `one FE person` that do the Flutter and Laravel side, and `me`. My scope is to redesign the table in SQL Server, create all the endpoints, test them, and document in a rest API similar to Postman.
- **Time constraints**: We were actively doing another migration for the entire authentication system from `phone-based` single session, to `multiple-session` with oauth, email, and phone mounted on top (another redesign, story is on another repo). With that on schedule, and many other minor projects, we had the marketplace targeted a 2 month deadline before re-launch.
- **Rule constraints**: I should also listen to team directions. They asked to (1) `not create too much tables` (and they actually created the "empty" stub, so I might only edit that or just request permission to add extra tables). (2) Because we have less people that know about API, and the logic might also mirror in desktop programs, so `business logic should live in procedures` and not in API. So I created self-contained procedures per-endpoint with small or no blast radius at all.

---

## Architecture & Flow
By simple shot, I think it should looks like this:

```mermaid
flowchart LR
    W["Laravel Admin"] --> AD["admin.* Controllers"]
    M["Flutter App"] --> A["app.* Controllers"]
    PG["Xendit"] --> H["hook.* Controllers"]

    subgraph API[".NET 10 Thin API"]
        AD --> Q
        A --> Q["Shared Partial Query Layer"]
        H --> Q
    end

    subgraph DB["SQL Server (Single ACID Boundary)"]
        Q --> ADM["Product & Voucher CRUD"]
        Q --> VCH["Voucher Claim"]
        Q --> CART["Cart"]
        VCH --> ORD["Checkout"]
        CART --> ORD["Checkout"]
        Q --> PAY["Payment done"]
        PAY --> INV["Invoice / Sub-Invoice / Shipment-No"]
        Q --> EXP["Payment Expired"]
        EXP --> RES["Product & Voucher Restore"]
    end

    ORD --> GTW["Xendit"]
```

---

## Key Patterns

### 1. Core Schema

For the PKs, usually I use prefix like `product-` or `voucher-` followed by `NEWID()`. Here is a simplified version of the tables:

```mermaid
erDiagram
    user_cart ||--|{ order_header : goes_to
    product_master ||--o{ order_detail : referenced_by
    order_detail ||--o{ order_discount : contains
    order_header ||--|{ order_detail : contains
    order_shipment ||--o{ order_detail : referenced_by
    product_master ||--o{ user_cart : referenced_by
    voucher_master ||--o{ user_voucher : referenced_by
    order_shipment ||--o{ order_discount : contains
    user_voucher ||--o{ order_discount : referenced_by
    voucher_master ||--o{ order_discount : referenced_by

    product_master {
        varchar product_id PK
        varchar sku UK "purely for UI / admin download report"
        varchar company_code
        int stock_available
        decimal unit_price
        other others "other product data"
    }

    user_cart {
        varchar cart_id PK
        varchar product_id FK
        varchar user_uid FK
    }

    voucher_master {
        varchar voucher_id PK
        other others "other voucher data"
    }

    user_voucher {
        varchar claim_id PK
        varchar voucher_id FK
        varchar user_uid FK
    }

    order_header {
        varchar checkout_id PK
        varchar invoice_no UK "NULL until paid"
        varchar user_uid FK
        varchar idempotency_key "UNCI paired with user_uid"
        datetime2 payment_expiry "snapshot"
        decimal payment_actual_bill "snapshot"
        decimal payment_actual_paid "NULL until paid"
        datetime2 stock_restore_at "NULL until payment_expiry < GETDATE()"
        other others "other header data"
    }

    order_detail {
        varchar detail_id PK
        varchar checkout_id FK
        varchar product_id FK
        varchar sub_invoice_no "NCI, per-company split"
        varchar shipment_id FK
        int qty
        decimal unit_price "snapshot"
        decimal tax_percent "snapshot"
        other others "other order-detail data"
    }

    order_discount {
        varchar surrogate_key PK
        varchar detail_id FK
        varchar voucher_id FK
        decimal discount_amount "snapshot"
        other others "other order-voucher data"
    }

    order_shipment {
        varchar shipment_id PK
        varchar expedition_name
        varchar expedition_type
        decimal expedition_price "snapshot"
        other others "other shipment data, including complaint and rating"
    }
```

Of course, I know there are some tradeoffs to this design. I will cover those in the last section. For now, let me explain how I handle the key flows using this design.

### 2. Checkout (unpaid) vs Invoice (paid)

Due to constraint `"create less table"` from team, I just do them in the exact same table. see in `order_header` table, it will always have `checkout_id` as PK for the checkouts (unpaid), but then have optional `invoice_no` as UK for the invoices (paid). when user paid, they will have `invoice_no` filled during xendit hook callback. else it stays null.

To compensate the query speed, I added 2 indexes:

```sql
CREATE NONCLUSTERED INDEX NCI_order_header_pending
    ON dbo.order_header (payment_expiry)
    WHERE invoice_no IS NULL AND stock_restore_at IS NULL;

CREATE UNIQUE NONCLUSTERED INDEX UNCI_order_invoice_no
    ON dbo.order_header (invoice_no)
    WHERE invoice_no IS NOT NULL;
```

### 3. Multi-Company Splitting

Because one customer checkout can contain items from multiple companies/warehouses. On payment confirmation, here what I did overall:
- fill row `order_header`.`payment_actual_paid`.
- fill row `order_header`.`invoice_no` with unique invoice id. This will be used for the user UI, when they open the purchase history.
- check all related rows in table `order_detail`, fill each `sub_invoice_no` based on `company_code`'s last invoice number. I used a TVF to get each involved-company's last invoice number, so it can be used for a tax report safely (invoice sequence matters). And to compensate speed I added this index:

```sql
CREATE NONCLUSTERED INDEX NCI_order_subinvoice_no
    ON dbo.order_detail (sub_invoice_no)
    WHERE sub_invoice_no IS NOT NULL;
```

### 4. Multi-level Voucher

As told before, the checkout is multilevel. One checkout can have more than one company, each company might have more than one warehouse (means multi-shipment), and each shipment ofcourse could contain many products. And, how do I store the vouchers then?

Due to `"create less table"` constraint, then I just do one single table with 4 extra bit columns. `per_transaction`, `per_company`, `per_shipment`, and `per_product`. I also added some nullable columns like `company_code` and `product_id` in case the voucher only applies to a specific company or product. Also some other extra optional columns like, minimum quantity, discount up to, and minimum purchase.

They might collide, like, what if the bits has more than one true, like `per_company` and `per_product` somewhat true at once? So to compensate this, I added some constraints:

```sql
CONSTRAINT CK_voucher_types CHECK (
    CAST(per_product AS INT) + CAST(per_shipment AS INT) + CAST(per_company AS INT) + CAST(per_transaction AS INT) = 1
)
```

I also add constraints in other tables, when needed, so data drift is less a possibility in future.

### 5. Idempotency & Concurrency

API simply receive the `idempotency_key` from request headers (generated by FE callers). We can use that to fail second call if the first is not done yet in the API. While in procedures, we can add lock using the session-key and the idempotency-key:

```sql
BEGIN TRY
    BEGIN TRANSACTION;
        -- 1) do a LOCK based on session (only affect on same user), which will release by auto on commit/rollbakc
        DECLARE @lock_res INT;
        DECLARE @lock_key NVARCHAR(255) = 'checkout:' + @session_key;
        EXEC @lock_res = sp_getapplock
            @Resource    = @lock_key,
            @LockMode    = 'Exclusive',
            @LockOwner   = 'Transaction',
            @LockTimeout = 0;

        IF @lock_res < 0
            RAISERROR('Request is already in progress', 16, 1);
        -- you could just return success or silent success instead here, like to boost UX. but just for example simplicity.

        -- 2) Idempotency check (Fail user if idempotency_key already found). ofcourse this is just a mock. we should also check datetime if the idempotency_key is simply usable in future.
        IF EXISTS (
            SELECT 1 FROM dbo.order_header
            WHERE user_uid = @user_uid AND idempotency_key = @idempotency_key
        )
            RAISERROR('Duplicate checkout request', 16, 1); -- or return existing checkout_id/payment_url
        -- you could just return success or silent success instead here, like to boost UX. but just for example simplicity.

        -- 3) Concurrency handling. So if stock = 1 and 2 users request it at once,
        --    First user takes the row lock and deducts to 0, while second user waits, sees 0 < 1, and then just fails.
        UPDATE p
        SET p.stock_available = p.stock_available - c.qty
        FROM dbo.product_master p WITH (UPDLOCK, ROWLOCK)
        INNER JOIN @checkout_items c ON c.product_id = p.product_id
        WHERE p.stock_available >= c.qty;

        IF @@ROWCOUNT <> (SELECT COUNT(*) FROM @checkout_items)
            RAISERROR('Insufficient stock', 16, 1);

        -- 4) Insert order_header (storing idempotency_key), order_detail, order_discount, and all the data/metadata, then commit
    COMMIT TRANSACTION;
    SELECT CAST(1 AS BIT) AS is_success, 'OK' AS message;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    SELECT CAST(0 AS BIT) AS is_success, ERROR_MESSAGE() AS message;
END CATCH
```

---

## Verification

All business rules are living in SQL-Server `stored procedure`s. So I'm able to create 2 separate automated test flows. One by pure procedures, and other by pure API calls. Did that in dev environment, which I set it as exact mirror as the production structures.

Here all what my test covered:

### Admin Side:
- able to do CRUD + hide `vouchers with multiple scopes`: per-product per-shipment per-company per-transaction. able to `limit` it to specific thing, like only to specific product, specific company, only during specific dates, only inside specific hours, only when purchase reaches specific nominal, and limit discount up to specific nominal (like, discount 50% up to IDR 10k --means when you buy 30k it will result only 10k instead of 15k), voucher claim limit, and other marketplace-standard voucher mechanism.
- able to do CRUD + hide `products` with standard marketplace components, such as: multi-catalogue with reorder capability and set default, common filterings, and ratings.
- able to `inspect paid orders`, including monitoring rating or complaints.

### App Side:
- able to view claimable `vouchers` and claim them.
- able to view non hidden `products`, add to `cart`, multi-level selection during `checkout`, apply `vouchers` (claimed vouchers plus agnostic vouchers) and `address`, preview the `final bill`, and then do the confirm-checkout.
- when payment expired, `restore` the voucher and product stocks.
- when payment succeed, able to view the progress in `history page`. able to give `rating` after the transaction got marked as finished.

---

## Tradeoffs & Known Limits

- **App layer is living in Stored Procedures instead of API**: Some services like xendit, push notification, and maybe OTP need `third-party` integrations, which is easy to do in API but never an SQL job. How I solve this? For non-critical things that are okay to miss, or replay-able (let's say OTP), I will call the services in API using data returns from the stored-procedure call. When it's critical like inbox or xendit payment creation, I either do them at first before calling stored procedure on success, or just create a pool in database, which a bgtask from API will regularly check and execute them by batch (with retries). 
- **Logic duplication accross procedures**: as self-contained procedures, means some checks repeat in every procedure, and one day if something need to change, might forgot to update one of them. To compensate this, I created some small functions for shared logics, with the cost of having more total objects to maintain in SQL-Server.
- **Horizontal scalability is dead. Only vertical possible**: I know the better/scalable event-driven approach like Kafka exists, but it just doesn't fit our current team capability and resources at the time. So for our scale and resources, this current architecture bring us a pragmatic win to deliver it faster, with lower maintenance cost, because almost all are centralized in self-sufficent stored-procedure, in one single TRAN declaration / ACID. so, drift are unlikely, and tracing things are much easier compared to more mature and scalable approach (which need a bit more abstractions).
- **Some things mixed up in tables**: Like the `invoice_no`, it could be cleaner if becomes a PK in a separate table, with `checkout_id` as FK and some column like actual paid nominal placed inside as NOT NULL. This means, as the table grows, we will have some dead rows stacking up. To compensate, I just added some necessary indexes as demonstrated in previous section. But then, we can see the voucher one. now, because it handles multilevel, we have so many nullable columns, and the check is now more verbose. To compensate this, I created some tvfs or views bakced by indexes, so calculations happen in one single source of truth as much as possible --while still considering speed and performance.
- **NEWID() takes at least varchar(36), and shared accross tables**: While I know that the most simplest thing is BIGINT IDENTITY (it also prevent the random page split problem), but teams consider to use readable thing instead (they don't like `surrogate key` for some reasons) --and I should follow then, even I reminded them. To make it readable, ofcourse you need varchar. to make it unique, the easiest thing is to use NEWID() and strip all the `-` so you get only 32 characters. I cap them as varchar(40) then, after adding the prefixes.
- **The restoration job is done by background task**: the restoration process when a payment is expired or abandoned should be done by something. it can be using a bgtask, or could also use user get endpoints to trigger a hit-forget procedure that relies on an index to update the leftovers. I know I can use something like worker queue, or just implement the whole Redis. But it's not currently viable for our team.


---

## Repository Layout

- [sql/](sql/) — Table mocks, ofcourse not run-able. Just for example.
- [net/](net/) — Representative 5-file `purchase` slice (`controller` → `input` → `query` → `model` → `DTO`), plus 2 xendit mock files.
