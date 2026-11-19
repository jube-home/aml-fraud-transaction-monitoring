-- Applies the grants of the real application role (Jube.Cluster/database.sh) to a test database, so the tests of the
-- Process, Preservation and import code can run their system under test as that role and fail, as production would,
-- on any statement the role may not run. Run as a superuser against the migrated test database, and again after any
-- migration (tables are owned by the superuser in a test database, so the default privileges of database.sh do not apply).
--
-- Roles are cluster wide: create them once with
--   CREATE USER jube_app WITH PASSWORD '...';
-- then point JubeTestApplicationConnectionString at the test database as jube_app. JubeTestConnectionString stays the
-- superuser, which seeds data and cleans up.
GRANT USAGE ON SCHEMA public TO jube_app;
GRANT SELECT, INSERT, UPDATE ON ALL TABLES IN SCHEMA public TO jube_app;
GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA public TO jube_app;
GRANT DELETE ON "TransactionInboundQueue" TO jube_app;

-- Known gaps outside the process feature: a Preservation import physically deletes these tables, which the real role
-- may not do. Each line lets the import run far enough for the rest of it to be tested as the restricted role, and is
-- a finding to be fixed (logical deletion), not an entitlement. Remove a line when its table is fixed.
GRANT DELETE ON "EntityApproval" TO jube_app;
GRANT DELETE ON "ExhaustiveInstanceCsv", "ExhaustiveInstanceJson", "ExhaustiveInstanceCsvRow", "ExhaustiveInstanceJsonRow" TO jube_app;
