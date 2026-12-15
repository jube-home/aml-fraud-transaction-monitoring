-- State: tenant 1 unusable. Tenant 1 is deleted, the example model is absent, and the landlord is a tenant with a higher id and no Administrator role.
SET session_replication_role = replica;

DO $fixture$
DECLARE
    v_model integer;
    v_guid uuid := '90c425fd-101a-420b-91d1-cb7a24a969cc';
    v_workflow integer;
    v_table text;
    v_column text;
BEGIN
    SELECT "Id" INTO v_model FROM "EntityAnalysisModel" WHERE "Guid" = v_guid;
    SELECT "Id" INTO v_workflow FROM "CaseWorkflow" WHERE "EntityAnalysisModelId" = v_model;

    DELETE FROM "EntityApproval" a WHERE a."EntityApprovalKindId" BETWEEN 1 AND 17;

    FOR v_table IN SELECT c.table_name FROM information_schema.columns c JOIN information_schema.tables t
            ON t.table_schema = c.table_schema AND t.table_name = c.table_name AND t.table_type = 'BASE TABLE'
        WHERE c.table_schema = 'public' AND c.column_name = 'CaseWorkflowId' LOOP
        FOR v_column IN SELECT c.column_name FROM information_schema.columns c
            WHERE c.table_schema = 'public' AND c.table_name = v_table || 'Role' AND c.column_name = v_table || 'Guid' LOOP
            EXECUTE format('DELETE FROM %I r WHERE r.%I IN (SELECT "Guid" FROM %I WHERE "CaseWorkflowId" = $1)', v_table || 'Role', v_column, v_table)
                USING v_workflow;
        END LOOP;
        EXECUTE format('DELETE FROM %I WHERE "CaseWorkflowId" = $1', v_table) USING v_workflow;
    END LOOP;

    DELETE FROM "CaseWorkflowRole" WHERE "CaseWorkflowGuid" = (SELECT "Guid" FROM "CaseWorkflow" WHERE "Id" = v_workflow);
    DELETE FROM "EntityAnalysisModelListValue" WHERE "EntityAnalysisModelListId" IN (SELECT "Id" FROM "EntityAnalysisModelList" WHERE "EntityAnalysisModelGuid" = v_guid);
    DELETE FROM "EntityAnalysisModelDictionaryKvp" WHERE "EntityAnalysisModelDictionaryId" IN (SELECT "Id" FROM "EntityAnalysisModelDictionary" WHERE "EntityAnalysisModelGuid" = v_guid);

    FOR v_table IN SELECT c.table_name FROM information_schema.columns c JOIN information_schema.tables t
            ON t.table_schema = c.table_schema AND t.table_name = c.table_name AND t.table_type = 'BASE TABLE'
        WHERE c.table_schema = 'public' AND c.column_name = 'EntityAnalysisModelGuid' LOOP
        EXECUTE format('DELETE FROM %I WHERE "EntityAnalysisModelGuid" = $1', v_table) USING v_guid;
    END LOOP;

    FOR v_table IN SELECT c.table_name FROM information_schema.columns c JOIN information_schema.tables t
            ON t.table_schema = c.table_schema AND t.table_name = c.table_name AND t.table_type = 'BASE TABLE'
        WHERE c.table_schema = 'public' AND c.column_name = 'EntityAnalysisModelId' LOOP
        EXECUTE format('DELETE FROM %I WHERE "EntityAnalysisModelId" = $1', v_table) USING v_model;
    END LOOP;

    DELETE FROM "EntityAnalysisModel" WHERE "Id" = v_model;
END
$fixture$;

SET session_replication_role = DEFAULT;

UPDATE "TenantRegistry" SET "Deleted" = 1, "DeletedUser" = 'Customer', "DeletedDate" = now() at time zone 'utc', "Landlord" = 0 WHERE "Id" = 1;

INSERT INTO "TenantRegistry" ("Id", "Name", "CreatedDate", "CreatedUser", "Active", "Locked", "Deleted", "Landlord", "Version")
OVERRIDING SYSTEM VALUE
VALUES (7, 'Customer Landlord', now() at time zone 'utc', 'Customer', 1, 0, 0, 1, 1);

SELECT setval(pg_get_serial_sequence('"TenantRegistry"', 'Id'), 7);
