DO
$seed$
DECLARE
v_tenant integer;
    v_role
uuid;
    v_now
timestamp := now() at time zone 'utc';
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:ProvisionDefaultVisualisations') THEN
        RETURN;
END IF;

    v_tenant
:= pg_temp.seed_tenant();
    v_role
:= pg_temp.seed_role_guid();

    IF
v_tenant IS NULL OR v_role IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:ProvisionDefaultVisualisations', 'v_tenant or v_role could not be resolved.');
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "DefaultProvision" l WHERE l."TenantRegistryId" = v_tenant AND l."DefaultAreaId" = 1 AND l."Deleted" = 0) THEN
        RETURN;
END IF;

INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser",
                                "Generation", "Version",
                                "CreatedDate", "CreatedUser", "Deleted")
VALUES (pg_temp.seed_guid('DefaultProvision', v_tenant::text || '/1'), v_tenant, 1, v_now, 'Administrator', 0, 1, v_now,
        'Administrator', 0);

PERFORM
pg_temp.default_visualisation_provision(v_tenant, 'Administrator', v_role, '{}'::jsonb, 0);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:ProvisionDefaultVisualisations');
