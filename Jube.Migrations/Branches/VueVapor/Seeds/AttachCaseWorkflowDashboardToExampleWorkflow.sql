WITH go AS (
    SELECT pg_temp.seed_workflow_id() AS workflow_id,
           (SELECT d."Guid" FROM "VisualisationRegistry" d
            WHERE d."TenantRegistryId" = pg_temp.seed_tenant() AND d."Name" = 'Case: Workflow Dashboard'
              AND coalesce(d."Deleted", 0) = 0
            ORDER BY d."Id" LIMIT 1) AS dashboard_guid
    WHERE NOT pg_temp.seed_skip('jube-seed:Seed:AttachCaseWorkflowDashboardToExampleWorkflow')
)
UPDATE "CaseWorkflow" w SET "VisualisationRegistryGuid" = go.dashboard_guid, "EnableVisualisation" = 1
FROM go
WHERE w."Id" = go.workflow_id
  AND go.dashboard_guid IS NOT NULL
  AND pg_temp.seed_is_as_seeded('CaseWorkflow', w."Guid")
  AND (w."VisualisationRegistryGuid" IS NULL
       OR w."VisualisationRegistryGuid" IN (SELECT e."Guid" FROM "VisualisationRegistry" e
                                            WHERE e."Name" = 'ExampleEmbeddedVisualisation'
                                              AND e."TenantRegistryId" = pg_temp.seed_tenant()
                                              AND coalesce(e."Deleted", 0) = 0));

SELECT pg_temp.seed_done('jube-seed:Seed:AttachCaseWorkflowDashboardToExampleWorkflow');
