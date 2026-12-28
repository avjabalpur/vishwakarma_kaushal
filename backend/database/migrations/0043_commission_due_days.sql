-- 0043: professionals have 3 days (was 30) to pay each booking's commission, with the reminder 1 day (was 7) before
-- (decision 2026-12-29, docs/architecture/commission.md C6), so they can't keep taking bookings for a month unpaid.
--   * A value an admin has already changed in Settings is kept; only its default moves.
--   * Commission already charged keeps its due date; the new time applies to bookings completed from now on.

UPDATE app_settings s
SET default_value = n.value,
    value         = CASE WHEN s.value = s.default_value THEN n.value ELSE s.value END,
    version       = CASE WHEN s.value = s.default_value THEN s.version + 1 ELSE s.version END,
    updated_at    = CASE WHEN s.value = s.default_value THEN now() ELSE s.updated_at END
FROM (VALUES
  ('commission.due_days',     '3'::jsonb),
  ('commission.warning_days', '1'::jsonb)
) AS n (key, value)
WHERE s.key = n.key;
