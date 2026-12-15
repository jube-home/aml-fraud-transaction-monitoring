DO
$seed$
DECLARE
v_tenant integer;
    v_now
timestamp := now() at time zone 'utc';
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:ProvisionDefaultProcesses') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();

    IF
EXISTS (SELECT 1 FROM "DefaultProvision" l WHERE l."TenantRegistryId" = v_tenant AND l."DefaultAreaId" = 2 AND l."Deleted" = 0) THEN
        RETURN;
END IF;

INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser",
                                "Generation", "Version",
                                "CreatedDate", "CreatedUser", "Deleted")
VALUES (md5('jube-default:DefaultProvision:' || v_tenant::text || ':2')::uuid, v_tenant, 2, v_now, 'Administrator', 0,
        1,
        v_now, 'Administrator', 0);

PERFORM
pg_temp.default_process_provision(v_tenant, 'Administrator', '{}'::jsonb, 0);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:ProvisionDefaultProcesses');
