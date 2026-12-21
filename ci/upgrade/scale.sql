-- Grows a restored version 1 client dump to a scale state for timing the upgrade.
-- psql -v archive=200000 -v cases=20000 -v files=2000 -f scale.sql <database>
-- Archive rows copy the replayed rows with a varied entry key; three ArchiveKey rows per Archive row; ten CaseEvent rows per case,
-- a tenth of them status changes (type 9); files of 10 KB.
\set ON_ERROR_STOP 1

INSERT INTO "Archive" ("Json", "EntityAnalysisModelInstanceEntryGuid", "EntryKeyValue", "ResponseElevation",
                       "EntityAnalysisModelActivationRuleId", "EntityAnalysisModelId", "ActivationRuleCount", "CreatedDate",
                       "ReferenceDate", "Version", "EntityAnalysisModelsReprocessingRuleInstanceId")
SELECT jsonb_set(s."Json", '{payload,AccountId}', to_jsonb('ACC-S' || (g % 5000)::text)),
       gen_random_uuid(), 'S' || g::text, s."ResponseElevation", s."EntityAnalysisModelActivationRuleId", s."EntityAnalysisModelId",
       s."ActivationRuleCount", s."CreatedDate" - make_interval(secs => g), s."ReferenceDate" - make_interval(secs => g), s."Version",
       s."EntityAnalysisModelsReprocessingRuleInstanceId"
FROM generate_series(1, :archive) g
JOIN LATERAL (SELECT a.* FROM "Archive" a WHERE a."Id" = 1 + (g % 25)) s ON true;

INSERT INTO "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat", "KeyValueBoolean",
                          "KeyValueDate", "EntityAnalysisModelInstanceEntryGuid", "KeyValueLong", "Version",
                          "EntityAnalysisModelsReprocessingRuleInstanceId")
SELECT 1, k.key, CASE WHEN k.key = 'Amount' THEN NULL ELSE a."Json" -> 'payload' ->> k.key END,
       NULL, CASE WHEN k.key = 'Amount' THEN (a."Json" -> 'payload' ->> 'Amount')::double precision END, NULL, NULL,
       a."EntityAnalysisModelInstanceEntryGuid", NULL, 1, NULL
FROM "Archive" a CROSS JOIN (VALUES ('AccountId'), ('DeviceId'), ('Amount')) k(key)
WHERE a."EntryKeyValue" LIKE 'S%';

INSERT INTO "Case" ("EntityAnalysisModelInstanceEntryGuid", "DiaryDate", "CreatedDate", "Locked", "ClosedStatusId", "CaseKey",
                    "Diary", "Json", "Rating", "CaseKeyValue", "CaseWorkflowGuid", "CaseWorkflowStatusGuid")
SELECT gen_random_uuid(), now() at time zone 'utc', now() at time zone 'utc' - make_interval(mins => g), 0, 0, c."CaseKey",
       0, c."Json", 0, 'ACC-S' || g::text, c."CaseWorkflowGuid", c."CaseWorkflowStatusGuid"
FROM generate_series(1, :cases) g
JOIN LATERAL (SELECT x.* FROM "Case" x ORDER BY x."Id" LIMIT 1) c ON true;

INSERT INTO "CaseEvent" ("CaseEventTypeId", "Before", "CreatedUser", "CreatedDate", "CaseKey", "After", "CaseKeyValue", "CaseId")
SELECT CASE WHEN e = 1 THEN 9 ELSE 4 END, 'Open', 'zzclient.analyst', c."CreatedDate" + make_interval(mins => e), c."CaseKey",
       'Review', c."CaseKeyValue", c."Id"
FROM "Case" c CROSS JOIN generate_series(1, 10) e
WHERE c."CaseKeyValue" LIKE 'ACC-S%';

INSERT INTO "CaseFile" ("CaseId", "CaseKey", "CaseKeyValue", "Name", "ContentType", "Extension", "Size", "Object", "CreatedDate",
                        "CreatedUser", "Deleted")
SELECT c."Id", c."CaseKey", c."CaseKeyValue", 'evidence-' || c."Id" || '.txt', 'text/plain', 'txt', 10240,
       convert_to(repeat('x', 10240), 'UTF8'), c."CreatedDate", 'zzclient.analyst', 0
FROM "Case" c
WHERE c."CaseKeyValue" LIKE 'ACC-S%'
ORDER BY c."Id"
LIMIT :files;

ANALYZE;
