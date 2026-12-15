CREATE
OR REPLACE FUNCTION pg_temp.seed_swap_guid_bytes(p_bytes bytea) RETURNS bytea LANGUAGE sql IMMUTABLE AS $f$
SELECT decode(string_agg(lpad(to_hex(get_byte(p_bytes, o.i)), 2, '0'), '' ORDER BY o.n), 'hex')
FROM unnest(ARRAY[3, 2, 1, 0, 5, 4, 7, 6, 8, 9, 10, 11, 12, 13, 14, 15]) WITH ORDINALITY AS o(i, n)
    $f$;

CREATE
OR REPLACE FUNCTION pg_temp.seed_member_guid(p_owner uuid, p_member text) RETURNS uuid LANGUAGE sql IMMUTABLE AS $f$
SELECT encode(pg_temp.seed_swap_guid_bytes(sha256(pg_temp.seed_swap_guid_bytes(uuid_send(p_owner)) ||
                                                  convert_to(p_member, 'UTF8'))), 'hex') ::uuid
$f$;

DO
$demo$
DECLARE
v_workflow_id integer;
    v_role
uuid;
    v_graph
uuid;
BEGIN
    IF
pg_temp.seed_skip('jube-seed:Seed:SeedDerivedCaseWorkflowXPath') THEN
        RETURN;
END IF;

    v_workflow_id
:= pg_temp.seed_workflow_id();
    v_role
:= pg_temp.seed_role_guid();

    IF
v_workflow_id IS NULL THEN
        PERFORM pg_temp.seed_not_applied('jube-seed:Seed:SeedDerivedCaseWorkflowXPath', 'v_workflow_id could not be resolved.');
        RETURN;
END IF;

SELECT g."Guid"
INTO v_graph
FROM "EntityAnalysisModelGraphRecall" g
WHERE g."EntityAnalysisModelId" = pg_temp.seed_model_id()
  AND g."Name" = 'AccountId'
  AND coalesce(g."Deleted", 0) = 0
ORDER BY g."Id" LIMIT 1;

INSERT INTO "CaseWorkflowXPath" ("CaseWorkflowId", "Name", "Description", "CompositionKindId", "Composition", "Active",
                                 "CreatedDate", "CreatedUser", "Version", "Guid",
                                 "BoldLineFormatForeColor", "BoldLineFormatBackColor", "ConditionalFormatForeColor",
                                 "ConditionalFormatBackColor", "Drill", "RoleId")
SELECT v_workflow_id,
       n."Name",
       n."Description",
       n."Kind",
       n."Composition"::jsonb, 1,
       now() at time zone 'utc',
       'Administrator',
       1,
       pg_temp.seed_model_key('CaseWorkflowXPath', n."Name"),
       '#000000',
       '#ffffff',
       '#000000',
       '#ffffff',
       0,
       1
FROM (VALUES ('AmountEURRounded', 'The amount in euros rounded to a whole number, calculated when the case is read.', 3,
              '{"inputs":[{"id":"Payload.AmountEUR"}],"steps":[{"operator":"round","value":0}]}'),
             ('AmountBand', 'Large when the amount in euros is over 500, otherwise Standard.', 4,
              '{"cases":[{"when":{"condition":"AND","rules":[{"id":"Payload.AmountEUR","operator":"greater","value":500}]},"label":"Large"}],"otherwise":"Standard"}'),
             ('RaisedRules', 'Which of the structuring, velocity and travel rules were raised by the transaction.', 6,
              '{"inputs":[{"id":"Activation.StructuringBroad"},{"id":"Activation.RapidVelocity"},{"id":"Activation.ImpossibleTravel"},{"id":"Activation.MuleRingFanOut"}]}')) AS n("Name", "Description", "Kind", "Composition")
WHERE NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowXPath" x
                  WHERE x."CaseWorkflowId" = v_workflow_id
                    AND x."Name" = n."Name"
                    AND coalesce(x."Deleted", 0) = 0);

IF
v_graph IS NOT NULL THEN
        INSERT INTO "CaseWorkflowXPath" ("CaseWorkflowId", "Name", "Description", "SourceKindId", "SourceGuid", "SourceMemberId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid",
               "BoldLineFormatForeColor", "BoldLineFormatBackColor", "ConditionalFormatForeColor", "ConditionalFormatBackColor", "Drill", "RoleId")
SELECT v_workflow_id,
       'AccountDistanceToConfirmed',
       'How many steps the account is from a confirmed case in the payments network.',
       20,
       pg_temp.seed_member_guid(v_graph, 'DistanceToConfirmed'),
       0,
       1,
       now() at time zone 'utc',
       'Administrator',
       1,
       pg_temp.seed_model_key('CaseWorkflowXPath', 'AccountDistanceToConfirmed'),
       '#000000',
       '#ffffff',
       '#000000',
       '#ffffff',
       0,
       1 WHERE NOT EXISTS (SELECT 1 FROM "CaseWorkflowXPath" x WHERE x."CaseWorkflowId" = v_workflow_id AND x."Name" = 'AccountDistanceToConfirmed' AND coalesce(x."Deleted", 0) = 0);
END IF;

INSERT INTO "CaseWorkflowXPathRole" ("RoleRegistryGuid", "CaseWorkflowXPathGuid", "Guid", "CreatedDate", "CreatedUser",
                                     "Version")
SELECT v_role,
       x."Guid",
       pg_temp.seed_guid('CaseWorkflowXPathRole', x."Guid"::text || '/Administrator'),
       now() at time zone 'utc',
       'Administrator',
       1
FROM "CaseWorkflowXPath" x
WHERE x."CaseWorkflowId" = v_workflow_id
  AND x."Name" IN ('AmountEURRounded', 'AmountBand', 'RaisedRules', 'AccountDistanceToConfirmed')
  AND v_role IS NOT NULL
  AND NOT EXISTS (SELECT 1
                  FROM "CaseWorkflowXPathRole" r
                  WHERE r."CaseWorkflowXPathGuid" = x."Guid"
                    AND r."RoleRegistryGuid" = v_role
                    AND coalesce(r."Deleted", 0) = 0);
END
$demo$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDerivedCaseWorkflowXPath');
