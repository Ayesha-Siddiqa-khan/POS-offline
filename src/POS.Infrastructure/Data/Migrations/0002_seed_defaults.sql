-- -----------------------------------------------------------------------------
-- File: Data/Migrations/0002_seed_defaults.sql
-- Purpose: Seeds minimal default data for first-run offline usability.
-- Scope: Step 14 baseline seed data.
-- -----------------------------------------------------------------------------

INSERT OR IGNORE INTO branches (id, code, name, is_active, created_at_utc, updated_at_utc)
VALUES ('branch-default', 'DEF', 'Default Branch', 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO registers (id, branch_id, name, device_identifier, is_active, created_at_utc, updated_at_utc)
VALUES ('register-default', 'branch-default', 'Register 1', NULL, 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO users (id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc)
VALUES ('user-demo-manager', 'demo_manager', 'Demo Manager', 'sha256:03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 2, 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO users (id, username, display_name, password_hash, role, is_active, created_at_utc, updated_at_utc)
VALUES ('user-demo-cashier', 'demo_cashier', 'Demo Cashier', 'sha256:03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 1, 1, '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-currency-code', 'global', NULL, 'currency.code', 'USD', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-tax-code', 'global', NULL, 'tax.default.code', 'VAT', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-tax-rate-bps', 'global', NULL, 'tax.default.rate_bps', '500', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-tax-inclusive', 'global', NULL, 'tax.default.inclusive', 'false', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-assignment-branch', 'global', NULL, 'assignment.branch_id', 'branch-default', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');

INSERT OR IGNORE INTO app_settings (id, scope, scope_id, key, value, created_at_utc, updated_at_utc)
VALUES ('setting-assignment-register', 'global', NULL, 'assignment.register_id', 'register-default', '2026-01-01T00:00:00.0000000Z', '2026-01-01T00:00:00.0000000Z');
