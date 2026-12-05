-- DEVELOPMENT ONLY. Activates every region locally so search and address screens have data to work with.
-- In real environments, regions stay inactive until launch cities are decided.

UPDATE regions SET is_active = true WHERE NOT is_active;
