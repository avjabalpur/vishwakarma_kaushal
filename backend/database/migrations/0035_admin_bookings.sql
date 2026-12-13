-- 0035: admins see every booking and can cancel one when needed (decision 2026-12-13).
-- An admin cancellation needs a reason, tells both sides and is audited; payments stay between customer and
-- professional (no refunds through the platform).

INSERT INTO permissions (code, description) VALUES
  ('marketplace.booking.manage', 'See every booking with contacts and history; cancel an open booking')
ON CONFLICT (code) DO NOTHING;
INSERT INTO role_permissions (role_code, permission_code) VALUES
  ('admin', 'marketplace.booking.manage')
ON CONFLICT DO NOTHING;

-- The admin list: newest first, optionally one status.
CREATE INDEX ix_bookings_created ON bookings (created_at DESC);
CREATE INDEX ix_bookings_status_created ON bookings (status, created_at DESC);
