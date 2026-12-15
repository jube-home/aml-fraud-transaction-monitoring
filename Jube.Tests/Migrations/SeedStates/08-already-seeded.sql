-- State: already seeded. Applied to a copy of the migrated `intact` database: the seed migration is marked as not run, so the
-- next boot runs it again over a database it has already seeded. Nothing may change.
DELETE
FROM "VersionInfo"
WHERE "Version" = 2026120212000100;
