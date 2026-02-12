-- -----------------------------------------------------------------------------
-- File: Data/Migrations/0001_initial_schema.sql
-- Purpose: Creates the initial offline POS schema for v1 domains.
-- Scope: Step 6 baseline tables and indexes only.
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS branches (
    id TEXT NOT NULL PRIMARY KEY,
    code TEXT NOT NULL,
    name TEXT NOT NULL,
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_branches_code ON branches(code);
CREATE INDEX IF NOT EXISTS ix_branches_name ON branches(name COLLATE NOCASE);

CREATE TABLE IF NOT EXISTS registers (
    id TEXT NOT NULL PRIMARY KEY,
    branch_id TEXT NOT NULL,
    name TEXT NOT NULL,
    device_identifier TEXT NULL,
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (branch_id) REFERENCES branches(id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_registers_branch_name ON registers(branch_id, name);
CREATE UNIQUE INDEX IF NOT EXISTS ux_registers_device_identifier ON registers(device_identifier) WHERE device_identifier IS NOT NULL;
CREATE INDEX IF NOT EXISTS ix_registers_branch_id ON registers(branch_id);

CREATE TABLE IF NOT EXISTS categories (
    id TEXT NOT NULL PRIMARY KEY,
    name TEXT NOT NULL,
    description TEXT NULL,
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_categories_name ON categories(name COLLATE NOCASE);

CREATE TABLE IF NOT EXISTS products (
    id TEXT NOT NULL PRIMARY KEY,
    sku TEXT NOT NULL,
    name TEXT NOT NULL,
    category_id TEXT NOT NULL,
    base_price_minor INTEGER NOT NULL CHECK (base_price_minor >= 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    tax_code TEXT NULL,
    low_stock_threshold INTEGER NULL CHECK (low_stock_threshold IS NULL OR low_stock_threshold >= 0),
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (category_id) REFERENCES categories(id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_products_sku ON products(sku);
CREATE INDEX IF NOT EXISTS ix_products_name ON products(name COLLATE NOCASE);
CREATE INDEX IF NOT EXISTS ix_products_category_id ON products(category_id);
CREATE INDEX IF NOT EXISTS ix_products_is_active ON products(is_active);

CREATE TABLE IF NOT EXISTS product_variants (
    id TEXT NOT NULL PRIMARY KEY,
    product_id TEXT NOT NULL,
    sku TEXT NOT NULL,
    attribute1_name TEXT NULL,
    attribute1_value TEXT NULL,
    attribute2_name TEXT NULL,
    attribute2_value TEXT NULL,
    price_override_minor INTEGER NULL CHECK (price_override_minor IS NULL OR price_override_minor >= 0),
    currency_code TEXT NULL CHECK (currency_code IS NULL OR length(currency_code) = 3),
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_product_variants_sku ON product_variants(sku);
CREATE INDEX IF NOT EXISTS ix_product_variants_product_id ON product_variants(product_id);
CREATE INDEX IF NOT EXISTS ix_product_variants_is_active ON product_variants(is_active);

CREATE TABLE IF NOT EXISTS product_barcodes (
    id TEXT NOT NULL PRIMARY KEY,
    product_id TEXT NOT NULL,
    product_variant_id TEXT NULL,
    barcode TEXT NOT NULL,
    is_primary INTEGER NOT NULL DEFAULT 0 CHECK (is_primary IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE CASCADE,
    FOREIGN KEY (product_variant_id) REFERENCES product_variants(id) ON DELETE CASCADE
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_product_barcodes_barcode ON product_barcodes(barcode);
CREATE INDEX IF NOT EXISTS ix_product_barcodes_product_id ON product_barcodes(product_id);
CREATE INDEX IF NOT EXISTS ix_product_barcodes_product_variant_id ON product_barcodes(product_variant_id);

CREATE TABLE IF NOT EXISTS customers (
    id TEXT NOT NULL PRIMARY KEY,
    display_name TEXT NOT NULL,
    phone TEXT NULL,
    email TEXT NULL,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_customers_display_name ON customers(display_name COLLATE NOCASE);
CREATE INDEX IF NOT EXISTS ix_customers_phone ON customers(phone);
CREATE INDEX IF NOT EXISTS ix_customers_email ON customers(email);

CREATE TABLE IF NOT EXISTS users (
    id TEXT NOT NULL PRIMARY KEY,
    username TEXT NOT NULL,
    display_name TEXT NOT NULL,
    password_hash TEXT NOT NULL,
    role INTEGER NOT NULL CHECK (role IN (1, 2)),
    is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0, 1)),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_users_username ON users(username);
CREATE INDEX IF NOT EXISTS ix_users_is_active ON users(is_active);

CREATE TABLE IF NOT EXISTS app_settings (
    id TEXT NOT NULL PRIMARY KEY,
    scope TEXT NOT NULL CHECK (scope IN ('global', 'branch', 'register')),
    scope_id TEXT NULL,
    key TEXT NOT NULL,
    value TEXT NOT NULL,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_app_settings_scope_key ON app_settings(scope, ifnull(scope_id, ''), key);

CREATE TABLE IF NOT EXISTS sales (
    id TEXT NOT NULL PRIMARY KEY,
    branch_id TEXT NOT NULL,
    register_id TEXT NOT NULL,
    cashier_user_id TEXT NOT NULL,
    customer_id TEXT NULL,
    source_sale_id TEXT NULL,
    manager_approval_user_id TEXT NULL,
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    status INTEGER NOT NULL CHECK (status IN (1, 2, 3, 4, 5)),
    subtotal_minor INTEGER NOT NULL CHECK (subtotal_minor >= 0),
    tax_total_minor INTEGER NOT NULL CHECK (tax_total_minor >= 0),
    total_minor INTEGER NOT NULL CHECK (total_minor >= 0),
    paid_total_minor INTEGER NOT NULL CHECK (paid_total_minor >= 0),
    completed_at_utc TEXT NULL,
    voided_at_utc TEXT NULL,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (branch_id) REFERENCES branches(id) ON DELETE RESTRICT,
    FOREIGN KEY (register_id) REFERENCES registers(id) ON DELETE RESTRICT,
    FOREIGN KEY (cashier_user_id) REFERENCES users(id) ON DELETE RESTRICT,
    FOREIGN KEY (customer_id) REFERENCES customers(id) ON DELETE SET NULL,
    FOREIGN KEY (source_sale_id) REFERENCES sales(id) ON DELETE SET NULL,
    FOREIGN KEY (manager_approval_user_id) REFERENCES users(id) ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS ix_sales_branch_id_created_at ON sales(branch_id, created_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_sales_register_id_created_at ON sales(register_id, created_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_sales_status_created_at ON sales(status, created_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_sales_customer_id ON sales(customer_id);
CREATE INDEX IF NOT EXISTS ix_sales_completed_at ON sales(completed_at_utc);

CREATE TABLE IF NOT EXISTS sale_lines (
    id TEXT NOT NULL PRIMARY KEY,
    sale_id TEXT NOT NULL,
    line_number INTEGER NOT NULL CHECK (line_number > 0),
    product_id TEXT NOT NULL,
    product_variant_id TEXT NULL,
    quantity INTEGER NOT NULL CHECK (quantity > 0),
    unit_price_minor INTEGER NOT NULL CHECK (unit_price_minor >= 0),
    tax_code TEXT NOT NULL,
    tax_rate_basis_points INTEGER NOT NULL CHECK (tax_rate_basis_points >= 0),
    is_tax_inclusive INTEGER NOT NULL CHECK (is_tax_inclusive IN (0, 1)),
    line_subtotal_minor INTEGER NOT NULL CHECK (line_subtotal_minor >= 0),
    tax_amount_minor INTEGER NOT NULL CHECK (tax_amount_minor >= 0),
    line_total_minor INTEGER NOT NULL CHECK (line_total_minor >= 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (sale_id) REFERENCES sales(id) ON DELETE CASCADE,
    FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE RESTRICT,
    FOREIGN KEY (product_variant_id) REFERENCES product_variants(id) ON DELETE RESTRICT
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_sale_lines_sale_line_number ON sale_lines(sale_id, line_number);
CREATE INDEX IF NOT EXISTS ix_sale_lines_sale_id ON sale_lines(sale_id);
CREATE INDEX IF NOT EXISTS ix_sale_lines_product_id ON sale_lines(product_id);

CREATE TABLE IF NOT EXISTS payments (
    id TEXT NOT NULL PRIMARY KEY,
    sale_id TEXT NOT NULL,
    method INTEGER NOT NULL CHECK (method IN (1, 2)),
    amount_minor INTEGER NOT NULL CHECK (amount_minor > 0),
    currency_code TEXT NOT NULL CHECK (length(currency_code) = 3),
    reference TEXT NULL,
    paid_at_utc TEXT NOT NULL,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (sale_id) REFERENCES sales(id) ON DELETE CASCADE,
    CHECK (method <> 2 OR reference IS NOT NULL)
);

CREATE INDEX IF NOT EXISTS ix_payments_sale_id ON payments(sale_id);
CREATE INDEX IF NOT EXISTS ix_payments_method_paid_at ON payments(method, paid_at_utc DESC);

CREATE TABLE IF NOT EXISTS inventory_movements (
    id TEXT NOT NULL PRIMARY KEY,
    branch_id TEXT NOT NULL,
    product_id TEXT NOT NULL,
    product_variant_id TEXT NULL,
    movement_type INTEGER NOT NULL CHECK (movement_type IN (1, 2, 3, 4, 5, 6)),
    quantity_delta INTEGER NOT NULL CHECK (quantity_delta <> 0),
    reason_code TEXT NULL,
    source_document_type TEXT NULL,
    source_document_id TEXT NULL,
    occurred_at_utc TEXT NOT NULL,
    created_at_utc TEXT NOT NULL,
    updated_at_utc TEXT NOT NULL,
    FOREIGN KEY (branch_id) REFERENCES branches(id) ON DELETE RESTRICT,
    FOREIGN KEY (product_id) REFERENCES products(id) ON DELETE RESTRICT,
    FOREIGN KEY (product_variant_id) REFERENCES product_variants(id) ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS ix_inventory_movements_branch_product_occurred ON inventory_movements(branch_id, product_id, occurred_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_inventory_movements_type_occurred ON inventory_movements(movement_type, occurred_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_inventory_movements_source ON inventory_movements(source_document_type, source_document_id);
