-- 0033: welcome offers applied to bookings (decision 2026-12-13).
--   * When a customer books, the best welcome offer they can use for that service and city is kept on the booking
--     (offer_id). It stays even if the offer is switched off later: the customer booked with it.
--   * "First N bookings": an offer can be on at most offers.first_bookings of the customer's bookings; cancelled,
--     declined and expired bookings, and completed ones that got no discount, do not count.
--   * At completion the discount is worked out from the final total (percent with an optional cap, or a flat amount;
--     nothing below the minimum booking amount) and kept in offer_discount_paise. The customer pays the professional
--     total_paise - offer_discount_paise; the platform owes the professional the discount.

ALTER TABLE bookings
  ADD COLUMN offer_id             uuid REFERENCES offers (id),
  ADD COLUMN offer_discount_paise bigint CHECK (offer_discount_paise >= 0),
  ADD CONSTRAINT ck_bookings_offer_discount CHECK (
    offer_discount_paise IS NULL OR (offer_id IS NOT NULL AND total_paise IS NOT NULL AND offer_discount_paise <= total_paise));

-- How many of a customer's bookings use an offer (the first-N-bookings limit).
CREATE INDEX ix_bookings_offer_customer ON bookings (offer_id, customer_id) WHERE offer_id IS NOT NULL;
