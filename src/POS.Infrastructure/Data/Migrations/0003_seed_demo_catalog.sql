-- -----------------------------------------------------------------------------
-- File: Data/Migrations/0003_seed_demo_catalog.sql
-- Purpose: Seeds a minimal demo catalog so POS scanning works on first run.
-- Scope: Step 15 demo data bootstrap.
-- -----------------------------------------------------------------------------

INSERT OR IGNORE INTO categories (id, name, description, is_active, created_at_utc, updated_at_utc)
VALUES ('category-demo', 'Demo Items', 'Starter demo products', 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO products (
    id, sku, name, category_id, base_price_minor, currency_code, tax_code, low_stock_threshold, is_active, created_at_utc, updated_at_utc
)
VALUES
    ('product-demo-cola', 'DEMO-COLA', 'Demo Cola', 'category-demo', 199, 'USD', 'VAT', 10, 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z'),
    ('product-demo-chips', 'DEMO-CHIPS', 'Demo Chips', 'category-demo', 299, 'USD', 'VAT', 10, 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO product_barcodes (id, product_id, product_variant_id, barcode, is_primary, created_at_utc)
VALUES
    ('barcode-demo-cola', 'product-demo-cola', NULL, '8901000000010', 1, '2026-01-01T00:00:00.0000000Z'),
    ('barcode-demo-chips', 'product-demo-chips', NULL, '8901000000027', 1, '2026-01-01T00:00:00.0000000Z');
