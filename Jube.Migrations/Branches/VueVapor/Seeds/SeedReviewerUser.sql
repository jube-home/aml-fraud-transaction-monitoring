DO $seed$
DECLARE
    v_admin_role_id integer := pg_temp.seed_role_id();
    v_role uuid;
    v_tenant integer := pg_temp.seed_tenant();
    v_now timestamp := now() at time zone 'utc';
BEGIN
    IF pg_temp.seed_skip_work('jube-seed:Seed:SeedReviewerUser') THEN
        RETURN;
    END IF;

    IF EXISTS (SELECT 1 FROM "UserRegistry" WHERE lower("Name") = lower('Reviewer') AND coalesce("Deleted", 0) = 0) THEN
        RETURN;
    END IF;

    IF v_admin_role_id IS NULL OR v_tenant IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedReviewerUser', 'The Administrator role of the resolved tenant could not be resolved.');
        RETURN;
    END IF;

    SELECT r."Guid" INTO v_role FROM "RoleRegistry" r
    JOIN "DefaultRoleRegistry" d ON d."Guid" = r."DefaultTemplateGuid" AND d."Key" = 'ProcessReviewer'
    WHERE r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

    IF v_role IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedReviewerUser', 'The default role Process Reviewer could not be resolved.');
        RETURN;
    END IF;

    INSERT INTO "UserRegistry" ("Name", "Email", "Password", "PasswordExpiryDate", "PasswordCreatedDate", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "RoleRegistryGuid")
    VALUES ('Reviewer', 'sink@jube.io', '{PasswordHash}', v_now, v_now, 1, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('UserRegistry', 'Reviewer'), v_role);

    IF NOT EXISTS (SELECT 1 FROM "UserInTenant" WHERE "User" = 'Reviewer' AND "TenantRegistryId" = v_tenant) THEN
        INSERT INTO "UserInTenant" ("User", "TenantRegistryId", "SwitchedUser", "SwitchedDate")
        VALUES ('Reviewer', v_tenant, 'Reviewer', v_now);
    END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedReviewerUser');
