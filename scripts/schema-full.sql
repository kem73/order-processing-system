-- PostgreSQL schema for Order Processing System
CREATE EXTENSION IF NOT EXISTS "pg_trgm";

CREATE TABLE IF NOT EXISTS users (
    id uuid PRIMARY KEY,
    email varchar(256) NOT NULL UNIQUE,
    password_hash varchar(512) NOT NULL,
    first_name varchar(100) NOT NULL,
    last_name varchar(100) NOT NULL,
    role varchar(50) NOT NULL,
    is_active boolean NOT NULL DEFAULT true,
    created_at timestamp with time zone NOT NULL,
    created_by varchar(256),
    updated_at timestamp with time zone,
    updated_by varchar(256)
);

CREATE TABLE IF NOT EXISTS refresh_tokens (
    id uuid PRIMARY KEY,
    "UserId" uuid NOT NULL REFERENCES users(id) ON DELETE CASCADE,
    token varchar(512) NOT NULL UNIQUE,
    expires_at timestamp with time zone NOT NULL,
    created_at timestamp with time zone NOT NULL,
    created_by_ip varchar(45),
    revoked_at timestamp with time zone,
    revoked_by_ip varchar(45)
);

CREATE TABLE IF NOT EXISTS products (
    id uuid PRIMARY KEY,
    name varchar(200) NOT NULL,
    description varchar(2000),
    sku varchar(50) NOT NULL UNIQUE,
    price numeric(18,2) NOT NULL,
    currency varchar(3) NOT NULL DEFAULT 'USD',
    status varchar(20) NOT NULL,
    created_at timestamp with time zone NOT NULL,
    "CreatedBy" varchar(256),
    "UpdatedAt" timestamp with time zone,
    "UpdatedBy" varchar(256)
);
CREATE INDEX IF NOT EXISTS ix_products_name ON products USING gin (name gin_trgm_ops);

CREATE TABLE IF NOT EXISTS product_images (
    id uuid PRIMARY KEY,
    "ProductId" uuid NOT NULL REFERENCES products(id) ON DELETE CASCADE,
    url varchar(500) NOT NULL,
    display_order integer NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS inventory_items (
    id uuid PRIMARY KEY,
    product_id uuid NOT NULL UNIQUE REFERENCES products(id) ON DELETE CASCADE,
    quantity_on_hand integer NOT NULL DEFAULT 0,
    quantity_reserved integer NOT NULL DEFAULT 0,
    row_version integer NOT NULL DEFAULT 0,
    created_at timestamp with time zone NOT NULL,
    "CreatedBy" varchar(256),
    "UpdatedAt" timestamp with time zone,
    "UpdatedBy" varchar(256)
);

CREATE TABLE IF NOT EXISTS inventory_history (
    id uuid PRIMARY KEY,
    "InventoryItemId" uuid NOT NULL REFERENCES inventory_items(id) ON DELETE CASCADE,
    change_type varchar(50) NOT NULL,
    quantity_changed integer NOT NULL,
    previous_available integer NOT NULL,
    new_available integer NOT NULL,
    reason varchar(500) NOT NULL,
    order_id uuid,
    occurred_at timestamp with time zone NOT NULL
);
CREATE INDEX IF NOT EXISTS ix_inventory_history_item ON inventory_history("InventoryItemId");
CREATE INDEX IF NOT EXISTS ix_inventory_history_occurred ON inventory_history(occurred_at);

CREATE TABLE IF NOT EXISTS orders (
    id uuid PRIMARY KEY,
    order_number varchar(50) NOT NULL UNIQUE,
    customer_id uuid NOT NULL,
    status varchar(20) NOT NULL,
    sub_total_amount numeric(18,2) NOT NULL,
    sub_total_currency varchar(3) NOT NULL,
    tax_amount numeric(18,2) NOT NULL,
    tax_currency varchar(3) NOT NULL,
    total_amount numeric(18,2) NOT NULL,
    total_currency varchar(3) NOT NULL,
    shipping_street varchar(200),
    shipping_city varchar(100),
    shipping_state varchar(100),
    shipping_postal_code varchar(20),
    shipping_country varchar(100),
    created_at timestamp with time zone NOT NULL,
    confirmed_at timestamp with time zone,
    paid_at timestamp with time zone,
    shipped_at timestamp with time zone,
    delivered_at timestamp with time zone,
    cancelled_at timestamp with time zone,
    "CreatedBy" varchar(256),
    "UpdatedAt" timestamp with time zone,
    "UpdatedBy" varchar(256)
);
CREATE INDEX IF NOT EXISTS ix_orders_customer ON orders(customer_id);
CREATE INDEX IF NOT EXISTS ix_orders_status ON orders(status);
CREATE INDEX IF NOT EXISTS ix_orders_created ON orders(created_at);

CREATE TABLE IF NOT EXISTS order_items (
    id uuid PRIMARY KEY,
    "OrderId" uuid NOT NULL REFERENCES orders(id) ON DELETE CASCADE,
    "ProductId" uuid NOT NULL,
    product_name varchar(200) NOT NULL,
    sku varchar(50) NOT NULL,
    unit_price numeric(18,2) NOT NULL,
    currency varchar(3) NOT NULL,
    quantity integer NOT NULL,
    UNIQUE ("OrderId", "ProductId")
);

CREATE TABLE IF NOT EXISTS payments (
    id uuid PRIMARY KEY,
    order_id uuid NOT NULL,
    amount numeric(18,2) NOT NULL,
    currency varchar(3) NOT NULL,
    status varchar(50) NOT NULL,
    payment_reference varchar(100) NOT NULL UNIQUE,
    idempotency_key varchar(128) UNIQUE,
    gateway_transaction_id varchar(200),
    failure_reason varchar(500),
    created_at timestamp with time zone NOT NULL,
    processed_at timestamp with time zone,
    "CreatedBy" varchar(256),
    "UpdatedAt" timestamp with time zone,
    "UpdatedBy" varchar(256)
);
CREATE INDEX IF NOT EXISTS ix_payments_order ON payments(order_id);

CREATE TABLE IF NOT EXISTS payment_history (
    id uuid PRIMARY KEY,
    "PaymentId" uuid NOT NULL REFERENCES payments(id) ON DELETE CASCADE,
    description varchar(500) NOT NULL,
    occurred_at timestamp with time zone NOT NULL
);

CREATE TABLE IF NOT EXISTS outbox_messages (
    id uuid PRIMARY KEY,
    event_type varchar(200) NOT NULL,
    payload jsonb NOT NULL,
    occurred_on timestamp with time zone NOT NULL,
    processed_on timestamp with time zone,
    retry_count integer NOT NULL DEFAULT 0,
    error varchar(2000)
);
CREATE INDEX IF NOT EXISTS ix_outbox_pending ON outbox_messages(processed_on) WHERE processed_on IS NULL;
CREATE INDEX IF NOT EXISTS ix_outbox_payload ON outbox_messages USING gin (payload);

CREATE TABLE IF NOT EXISTS integration_event_logs (
    id uuid PRIMARY KEY,
    consumer_name varchar(100) NOT NULL,
    routing_key varchar(200) NOT NULL,
    event_type varchar(200) NOT NULL,
    payload jsonb NOT NULL,
    processed_at timestamp with time zone NOT NULL DEFAULT NOW()
);
CREATE INDEX IF NOT EXISTS ix_integration_event_logs_processed ON integration_event_logs(processed_at);
CREATE INDEX IF NOT EXISTS ix_integration_event_logs_routing ON integration_event_logs(routing_key);
