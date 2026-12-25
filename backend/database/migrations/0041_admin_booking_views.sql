-- 0041: the admin booking list by view (decision 2026-12-25): current (in progress, or open and due today or overdue)
-- and upcoming (open, after today) sort by schedule; past (closed) sorts by schedule, newest first.

CREATE INDEX ix_bookings_open_schedule ON bookings (scheduled_date, time_slot)
  WHERE status IN ('requested', 'confirmed', 'in_progress');
CREATE INDEX ix_bookings_closed_schedule ON bookings (scheduled_date DESC)
  WHERE status IN ('completed', 'declined', 'cancelled', 'expired');
