DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_adopted
integer;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:ProvisionDefaultRoles') THEN
        RETURN;
END IF;

    IF
v_tenant IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:ProvisionDefaultRoles', 'The demonstration tenant could not be resolved.');
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "DefaultProvision" p WHERE p."TenantRegistryId" = v_tenant AND p."DefaultAreaId" = 3 AND p."Deleted" = 0) THEN
        RETURN;
END IF;

INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser",
                                "Generation", "Version", "CreatedDate", "CreatedUser", "Deleted")
VALUES (pg_temp.seed_guid('DefaultProvision', v_tenant || '/3'), v_tenant, 3, now() at time zone 'utc', 'Administrator',
        0, 1, now() at time zone 'utc', 'Administrator', 0);

PERFORM
pg_temp.default_role_provision(v_tenant, 'Administrator', '{}'::jsonb, 0);

FOR v_adopted IN
SELECT r."Id"
FROM "RoleRegistry" r
WHERE r."TenantRegistryId" = v_tenant
  AND r."DefaultTemplateGuid" IS NOT NULL
  AND coalesce(r."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "SeedProvenance" p
                  WHERE p."TableName" = 'RoleRegistry'
                    AND p."RowGuid" = r."Guid"
                    AND p."Deleted" = 0)
ORDER BY r."Id" LOOP
        PERFORM pg_temp.seed_record('jube-seed:Seed:ProvisionDefaultRoles', 'RoleRegistry', v_adopted);
END LOOP;
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:ProvisionDefaultRoles');
