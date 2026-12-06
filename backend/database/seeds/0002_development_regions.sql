-- DEVELOPMENT ONLY. Opens every city once on a fresh database so search and onboarding have data to work with.
-- Runs on every start, so it does nothing once any city has a status (admins' changes are kept).
-- In real environments every city stays hidden until an admin opens it.

UPDATE regions SET operating_status = 'live'
WHERE kind = 'city' AND center IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM regions WHERE kind = 'city' AND operating_status <> 'hidden');
