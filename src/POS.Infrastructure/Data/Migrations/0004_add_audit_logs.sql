-- -----------------------------------------------------------------------------
-- File: Data/Migrations/0004_add_audit_logs.sql
-- Purpose: Adds append-only audit log storage for privileged actions.
-- Scope: Step 17 security baseline enhancements.
-- -----------------------------------------------------------------------------

CREATE TABLE IF NOT EXISTS audit_logs (
    id TEXT NOT NULL PRIMARY KEY,
    action TEXT NOT NULL,
    actor_user_id TEXT NULL,
    actor_role INTEGER NULL,
    entity_type TEXT NULL,
    entity_id TEXT NULL,
    details TEXT NULL,
    occurred_at_utc TEXT NOT NULL,
    created_at_utc TEXT NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_audit_logs_occurred_at ON audit_logs(occurred_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_audit_logs_action_occurred_at ON audit_logs(action, occurred_at_utc DESC);
CREATE INDEX IF NOT EXISTS ix_audit_logs_actor_occurred_at ON audit_logs(actor_user_id, occurred_at_utc DESC);

