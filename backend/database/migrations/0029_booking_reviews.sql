-- 0029: two-way reviews on a booking (decision 2026-12-09).
-- After a booking is completed the customer rates the professional and the professional rates the customer:
-- 1 (not happy) to 5 (very happy), with an optional comment. One review from each side per booking, written once.
--   * Reviews are published immediately (D11); an admin can hide an abusive one (reason kept) and restore it.
--   * The customer's ratings of a professional give providers.rating_avg / rating_count (search order and cards).
--   * The professional's ratings of a customer give users.customer_rating_avg / customer_rating_count, which
--     professionals see on a booking.
--   * Both averages count published reviews only and are recalculated in the same transaction as the change.
--   * Reviews can be written for booking.review_window_days after completion (admin setting).
-- The reviews table was empty when this ran (nothing wrote to it before).

ALTER TABLE reviews
  ADD COLUMN author text NOT NULL DEFAULT 'customer' CHECK (author IN ('customer', 'provider')),
  ADD COLUMN hidden_by uuid REFERENCES users (id),
  ADD COLUMN hidden_at timestamptz,
  DROP CONSTRAINT reviews_booking_id_key,
  ADD CONSTRAINT ux_reviews_booking_author UNIQUE (booking_id, author),
  ADD CONSTRAINT ck_reviews_hidden CHECK (status <> 'hidden' OR (hidden_by IS NOT NULL AND hidden_at IS NOT NULL));

ALTER TABLE reviews ALTER COLUMN author DROP DEFAULT;

-- Reviews of a professional (by customers) and of a customer (by professionals), newest first.
DROP INDEX ix_reviews_provider;
CREATE INDEX ix_reviews_provider ON reviews (provider_id, created_at DESC) WHERE status = 'published' AND author = 'customer';
CREATE INDEX ix_reviews_customer_published ON reviews (customer_id, created_at DESC) WHERE status = 'published' AND author = 'provider';
-- admin list, newest first
CREATE INDEX ix_reviews_created ON reviews (created_at DESC);
CREATE INDEX ix_reviews_hidden_by ON reviews (hidden_by) WHERE hidden_by IS NOT NULL;

ALTER TABLE users
  ADD COLUMN customer_rating_avg numeric(3, 2) NOT NULL DEFAULT 0 CHECK (customer_rating_avg BETWEEN 0 AND 5),
  ADD COLUMN customer_rating_count integer NOT NULL DEFAULT 0 CHECK (customer_rating_count >= 0);

UPDATE permissions SET description = 'Review the other side of a completed booking (customer or professional)'
WHERE code = 'marketplace.review.create';

WITH inserted AS (
  INSERT INTO app_settings (key, group_code, value_type, value, default_value, min_value, max_value, is_public, sort_order)
  VALUES ('booking.review_window_days', 'booking', 'integer', '30', '30', 1, 365, true, 10)
  ON CONFLICT (key) DO NOTHING
  RETURNING id
)
INSERT INTO app_setting_translations (setting_id, locale, label, description, is_reviewed)
SELECT id, 'en', 'Days to write a review',
       'After a booking is completed, the customer and the professional can rate each other for this many days.', true
FROM inserted
UNION ALL
SELECT id, 'hi', 'समीक्षा लिखने के दिन',
       'बुकिंग पूरी होने के बाद, ग्राहक और पेशेवर इतने दिनों तक एक-दूसरे को रेटिंग दे सकते हैं।', false
FROM inserted;
