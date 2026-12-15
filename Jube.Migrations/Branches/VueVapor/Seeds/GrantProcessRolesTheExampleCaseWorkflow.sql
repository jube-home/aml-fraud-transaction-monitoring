INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted",
                                "Version")
SELECT pg_temp.seed_model_key('CaseWorkflowRole', w."Name" || '/Process Supervisor'),
       w."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowRole" e
                  WHERE e."CaseWorkflowGuid" = w."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowRole" ("Guid", "CaseWorkflowGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser", "Deleted",
                                "Version")
SELECT pg_temp.seed_model_key('CaseWorkflowRole', w."Name" || '/Process Analyst'),
       w."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowRole" e
                  WHERE e."CaseWorkflowGuid" = w."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowStatusRole',
                         pg_temp.seed_natural('CaseWorkflowStatus', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowStatus" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowStatusRole" g
              ON g."CaseWorkflowStatusGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowStatusRole" e
                  WHERE e."CaseWorkflowStatusGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowStatusRole" ("Guid", "CaseWorkflowStatusGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowStatusRole',
                         pg_temp.seed_natural('CaseWorkflowStatus', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowStatus" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowStatusRole" g
              ON g."CaseWorkflowStatusGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowStatusRole" e
                  WHERE e."CaseWorkflowStatusGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowDisplayRole" ("Guid", "CaseWorkflowDisplayGuid", "RoleRegistryGuid", "CreatedDate",
                                       "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowDisplayRole',
                         pg_temp.seed_natural('CaseWorkflowDisplay', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowDisplay" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowDisplayRole" g
              ON g."CaseWorkflowDisplayGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowDisplayRole" e
                  WHERE e."CaseWorkflowDisplayGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowDisplayRole" ("Guid", "CaseWorkflowDisplayGuid", "RoleRegistryGuid", "CreatedDate",
                                       "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowDisplayRole',
                         pg_temp.seed_natural('CaseWorkflowDisplay', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowDisplay" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowDisplayRole" g
              ON g."CaseWorkflowDisplayGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowDisplayRole" e
                  WHERE e."CaseWorkflowDisplayGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowActionRole" ("Guid", "CaseWorkflowActionGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowActionRole',
                         pg_temp.seed_natural('CaseWorkflowAction', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowAction" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowActionRole" g
              ON g."CaseWorkflowActionGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowActionRole" e
                  WHERE e."CaseWorkflowActionGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowActionRole" ("Guid", "CaseWorkflowActionGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowActionRole',
                         pg_temp.seed_natural('CaseWorkflowAction', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowAction" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowActionRole" g
              ON g."CaseWorkflowActionGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowActionRole" e
                  WHERE e."CaseWorkflowActionGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                    "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowFormRole',
                         pg_temp.seed_natural('CaseWorkflowForm', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowForm" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowFormRole" g ON g."CaseWorkflowFormGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                          coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowFormRole" e
                  WHERE e."CaseWorkflowFormGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowFormRole" ("Guid", "CaseWorkflowFormGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                    "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowFormRole',
                         pg_temp.seed_natural('CaseWorkflowForm', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowForm" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowFormRole" g ON g."CaseWorkflowFormGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                          coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowFormRole" e
                  WHERE e."CaseWorkflowFormGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowMacroRole" ("Guid", "CaseWorkflowMacroGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                     "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowMacroRole',
                         pg_temp.seed_natural('CaseWorkflowMacro', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowMacro" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowMacroRole" g ON g."CaseWorkflowMacroGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                           coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowMacroRole" e
                  WHERE e."CaseWorkflowMacroGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowMacroRole" ("Guid", "CaseWorkflowMacroGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                     "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowMacroRole',
                         pg_temp.seed_natural('CaseWorkflowMacro', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowMacro" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowMacroRole" g ON g."CaseWorkflowMacroGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                           coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowMacroRole" e
                  WHERE e."CaseWorkflowMacroGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowXPathRole" ("Guid", "CaseWorkflowXPathGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                     "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowXPathRole',
                         pg_temp.seed_natural('CaseWorkflowXPath', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowXPath" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowXPathRole" g ON g."CaseWorkflowXPathGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                           coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowXPathRole" e
                  WHERE e."CaseWorkflowXPathGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowXPathRole" ("Guid", "CaseWorkflowXPathGuid", "RoleRegistryGuid", "CreatedDate", "CreatedUser",
                                     "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowXPathRole',
                         pg_temp.seed_natural('CaseWorkflowXPath', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowXPath" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowXPathRole" g ON g."CaseWorkflowXPathGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                                           coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowXPathRole" e
                  WHERE e."CaseWorkflowXPathGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowFilterRole" ("Guid", "CaseWorkflowFilterGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowFilterRole',
                         pg_temp.seed_natural('CaseWorkflowFilter', p."Guid") || '/Process Supervisor'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Supervisor' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowFilter" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowFilterRole" g
              ON g."CaseWorkflowFilterGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowFilterRole" e
                  WHERE e."CaseWorkflowFilterGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

INSERT INTO "CaseWorkflowFilterRole" ("Guid", "CaseWorkflowFilterGuid", "RoleRegistryGuid", "CreatedDate",
                                      "CreatedUser", "Deleted", "Version")
SELECT pg_temp.seed_guid('CaseWorkflowFilterRole',
                         pg_temp.seed_natural('CaseWorkflowFilter', p."Guid") || '/Process Analyst'),
       p."Guid",
       r."Guid",
       now() at time zone 'utc',
       'Administrator',
       0,
       1
FROM "CaseWorkflow" w
         JOIN "EntityAnalysisModel" m ON m."Id" = w."EntityAnalysisModelId"
         JOIN "RoleRegistry" r ON r."TenantRegistryId" = m."TenantRegistryId" AND r."Name" = 'Process Analyst' AND
                                  coalesce(r."Deleted", 0) = 0
         JOIN "CaseWorkflowFilter" p ON p."CaseWorkflowId" = w."Id" AND coalesce(p."Deleted", 0) = 0
         JOIN "RoleRegistry" a ON a."TenantRegistryId" = m."TenantRegistryId" AND a."Name" = 'Administrator' AND
                                  coalesce(a."Deleted", 0) = 0
         JOIN "CaseWorkflowFilterRole" g
              ON g."CaseWorkflowFilterGuid" = p."Guid" AND g."RoleRegistryGuid" = a."Guid" AND
                 coalesce(g."Deleted", 0) = 0
WHERE w."Id" = pg_temp.seed_workflow_id()
  AND coalesce(w."Deleted", 0) = 0
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowFilterRole" e
                  WHERE e."CaseWorkflowFilterGuid" = p."Guid"
                    AND e."RoleRegistryGuid" = r."Guid"
                    AND coalesce(e."Deleted", 0) = 0);

SELECT pg_temp.seed_done('jube-seed:Seed:GrantProcessRolesTheExampleCaseWorkflow');
