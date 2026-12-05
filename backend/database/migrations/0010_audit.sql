-- 0010: audit log (append-only; the application role gets INSERT and SELECT only).

CREATE TABLE audit_log (
  id             uuid PRIMARY KEY DEFAULT uuidv7(),
  occurred_at    timestamptz NOT NULL DEFAULT now(),
  actor_user_id  uuid REFERENCES users (id),
  actor_role     text NOT NULL,
  action         text NOT NULL CHECK (action ~ '^[a-z_]+(\.[a-z_]+)+$'),   -- e.g. 'document.viewed'
  entity_type    text NOT NULL,
  entity_id      uuid NOT NULL,
  changes        jsonb NOT NULL DEFAULT '{}' CHECK (jsonb_typeof(changes) = 'object'),
  request_id     text
);
CREATE INDEX ix_audit_entity ON audit_log (entity_type, entity_id, occurred_at DESC);
CREATE INDEX ix_audit_actor ON audit_log (actor_user_id, occurred_at DESC);
CREATE INDEX ix_audit_occurred ON audit_log (occurred_at);
