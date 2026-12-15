-- State: seeded by hand. Rows that branch seeds also insert are already present, put there by a person, with no provenance:
-- a dashboard with a seeded name and no content, a list a seed looks up by name, and a status a seed adds to the example workflow.
INSERT INTO "VisualisationRegistry" ("Name", "CreatedUser", "Active", "Locked", "CreatedDate", "TenantRegistryId",
                                     "Columns", "ColumnWidth", "RowHeight", "Version", "Guid", "Deleted")
VALUES ('Rules: Gateway and Sampling', 'Customer', 1, 0, now() at time zone 'utc', 1, 12, 120, 120, 1,
        '0c0ffee0-0000-4000-8000-000000000011', 0);

INSERT INTO "EntityAnalysisModelList" ("Name", "Active", "CreatedDate", "CreatedUser", "Version", "Guid",
                                       "EntityAnalysisModelGuid")
VALUES ('HighRiskCountries', 1, now() at time zone 'utc', 'Customer', 1, '0c0ffee0-0000-4000-8000-000000000012',
        '90c425fd-101a-420b-91d1-cb7a24a969cc');

INSERT INTO "EntityAnalysisModelListValue" ("EntityAnalysisModelListId", "ListValue", "CreatedDate", "CreatedUser",
                                            "Version", "Guid")
SELECT l."Id", 'ZZ', now() at time zone 'utc', 'Customer', 1, '0c0ffee0-0000-4000-8000-000000000013'
FROM "EntityAnalysisModelList" l
WHERE l."Guid" = '0c0ffee0-0000-4000-8000-000000000012';

INSERT INTO "CaseWorkflowStatus" ("CaseWorkflowId", "Priority", "Name", "Active", "Locked", "CreatedDate",
                                  "CreatedUser", "Deleted", "Version", "Guid")
SELECT w."Id",
       6,
       'Smoke: Admin Only',
       1,
       0,
       now() at time zone 'utc',
       'Customer',
       0,
       1,
       '0c0ffee0-0000-4000-8000-000000000014'
FROM "CaseWorkflow" w
WHERE w."Name" = 'Detailed Account Financial Transactions Cases';
