DO $seed$
DECLARE
    v_admin_role_id integer := pg_temp.seed_role_id();
    v_role uuid;
    v_tenant integer := pg_temp.seed_tenant();
    v_now timestamp := now() at time zone 'utc';
BEGIN
    IF pg_temp.seed_skip_work('jube-seed:Seed:SeedSupervisorAndAnalystUsers') THEN
        RETURN;
    END IF;

    IF EXISTS (SELECT 1 FROM "UserRegistry" WHERE lower("Name") = lower('Supervisor') AND coalesce("Deleted", 0) = 0) THEN
        RETURN;
    END IF;

    IF v_admin_role_id IS NULL OR v_tenant IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSupervisorAndAnalystUsers', 'The Administrator role of the resolved tenant could not be resolved.');
        RETURN;
    END IF;

    SELECT r."Guid" INTO v_role FROM "RoleRegistry" r
    JOIN "DefaultRoleRegistry" d ON d."Guid" = r."DefaultTemplateGuid" AND d."Key" = 'ProcessSupervisor'
    WHERE r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

    IF v_role IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSupervisorAndAnalystUsers', 'The default role Process Supervisor could not be resolved.');
        RETURN;
    END IF;

    INSERT INTO "UserRegistry" ("Name", "Email", "Password", "PasswordExpiryDate", "PasswordCreatedDate", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "RoleRegistryGuid")
    VALUES ('Supervisor', 'sink@jube.io', '{PasswordHash}', v_now, v_now, 1, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('UserRegistry', 'Supervisor'), v_role);

    IF NOT EXISTS (SELECT 1 FROM "UserInTenant" WHERE "User" = 'Supervisor' AND "TenantRegistryId" = v_tenant) THEN
        INSERT INTO "UserInTenant" ("User", "TenantRegistryId", "SwitchedUser", "SwitchedDate")
        VALUES ('Supervisor', v_tenant, 'Supervisor', v_now);
    END IF;
END
$seed$;

DO $seed$
DECLARE
    v_admin_role_id integer := pg_temp.seed_role_id();
    v_role uuid;
    v_tenant integer := pg_temp.seed_tenant();
    v_now timestamp := now() at time zone 'utc';
BEGIN
    IF pg_temp.seed_skip_work('jube-seed:Seed:SeedSupervisorAndAnalystUsers') THEN
        RETURN;
    END IF;

    IF EXISTS (SELECT 1 FROM "UserRegistry" WHERE lower("Name") = lower('Analyst') AND coalesce("Deleted", 0) = 0) THEN
        RETURN;
    END IF;

    IF v_admin_role_id IS NULL OR v_tenant IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSupervisorAndAnalystUsers', 'The Administrator role of the resolved tenant could not be resolved.');
        RETURN;
    END IF;

    SELECT r."Guid" INTO v_role FROM "RoleRegistry" r
    JOIN "DefaultRoleRegistry" d ON d."Guid" = r."DefaultTemplateGuid" AND d."Key" = 'ProcessAnalyst'
    WHERE r."TenantRegistryId" = v_tenant AND coalesce(r."Deleted", 0) = 0 ORDER BY r."Id" LIMIT 1;

    IF v_role IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedSupervisorAndAnalystUsers', 'The default role Process Analyst could not be resolved.');
        RETURN;
    END IF;

    INSERT INTO "UserRegistry" ("Name", "Email", "Password", "PasswordExpiryDate", "PasswordCreatedDate", "Active", "CreatedDate", "CreatedUser", "Deleted", "Version", "Guid", "RoleRegistryGuid")
    VALUES ('Analyst', 'sink@jube.io', '{PasswordHash}', v_now, v_now, 1, v_now, 'Administrator', 0, 1, pg_temp.seed_guid('UserRegistry', 'Analyst'), v_role);

    IF NOT EXISTS (SELECT 1 FROM "UserInTenant" WHERE "User" = 'Analyst' AND "TenantRegistryId" = v_tenant) THEN
        INSERT INTO "UserInTenant" ("User", "TenantRegistryId", "SwitchedUser", "SwitchedDate")
        VALUES ('Analyst', v_tenant, 'Analyst', v_now);
    END IF;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedSupervisorAndAnalystUsers');
