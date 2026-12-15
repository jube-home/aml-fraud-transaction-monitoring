DO
$seed$
DECLARE
v_now timestamp := date_trunc('second', now() at time zone 'utc');
    v_tenant
integer := pg_temp.seed_tenant();
    v_start
timestamp := date_trunc('second', now() at time zone 'utc') - interval '2700 seconds';
    v_root
integer;
    v_a
integer;
    v_b
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyDriftDemonstration') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                  AND "Task" = 'Which fraud rules changed this week and who changed them') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyRun" ("TenantRegistryId", "ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result",
                           "StatusId", "DurationMs", "CreatedDate", "CreatedUser", "StopReasonId", "SettingsStamp",
                           "LastActivityDate")
VALUES (v_tenant, NULL, 'general', 0, 'Which fraud rules changed this week and who changed them',
        'The two newest rules are the only ones that changed this week. I stopped before checking who changed them, because the turn had moved away from the question.',
        2, 96000, v_start, 'Analyst', 16, 'a41f09c2', v_start) RETURNING "Id"
INTO v_root;

INSERT INTO "AskJoobyRun" ("TenantRegistryId", "ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result",
                           "StatusId", "DurationMs", "CreatedDate", "CreatedUser", "SettingsStamp", "PlanAlignmentId",
                           "PlanStepNumber")
VALUES (v_tenant, v_root, 'web-researcher', 1, 'Look up general guidance on rule governance.',
        'Rule governance guidance generally asks for an owner for every rule.', 2, 22000,
        v_start + interval '34 seconds', 'Analyst', NULL, 2, NULL) RETURNING "Id"
INTO v_a;

INSERT INTO "AskJoobyRun" ("TenantRegistryId", "ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result",
                           "StatusId", "DurationMs", "CreatedDate", "CreatedUser", "SettingsStamp", "PlanAlignmentId",
                           "PlanStepNumber")
VALUES (v_tenant, v_root, 'case-analyst', 1, 'Describe how cases are normally closed.',
        'Cases are closed by an analyst once the outcome is recorded.', 2, 19000, v_start + interval '60 seconds',
        'Analyst', NULL, 2, NULL) RETURNING "Id"
INTO v_b;

INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId", "AskJoobyRunId", "KindId", "DetailJson", "CreatedDate",
                                 "CreatedUser", "Deleted")
VALUES (v_tenant, v_root, 1,
        '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"List the rules that changed this week","status":"pending","specialist":"model-admin","stable":"model-admin","check":"The changed rules are listed"},{"number":2,"step":"Find who changed each of them","status":"pending","specialist":"model-admin","stable":"model-admin","check":"Each change has a named author"}],"changes":null}',
        v_start + interval '2 seconds', 'Analyst', 0),
       (v_tenant, v_root, 5,
        '{"signals":["OffPlanSpawns","PlanStalled"],"action":"Steer","mode":"Enforce","modelCalls":"4","step":1}',
        v_start + interval '64 seconds', 'Analyst', 0),
       (v_tenant, v_root, 6, '{"signals":["OffPlanSpawns","PlanStalled"],"window":4,"modelCalls":"4","step":1}',
        v_start + interval '64 seconds', 'Analyst', 0),
       (v_tenant, v_root, 5,
        '{"signals":["OffPlanSpawns","PlanStalled","NoNewEvidence"],"action":"Stop","mode":"Enforce","modelCalls":"8","step":1}',
        v_start + interval '88 seconds', 'Analyst', 0),
       (v_tenant, v_root, 7, '{"reason":"Drift","digest":false}', v_start + interval '90 seconds', 'Analyst', 0);

INSERT INTO "AskJoobyToolCall" ("AskJoobyRunId", "ToolName", "Arguments", "Result", "StatusId", "DurationMs",
                                "CreatedDate")
VALUES (v_root, 'WritePlan', '{"steps": []}'::jsonb, 'Plan recorded for this turn.', 1, 12,
        v_start + interval '2 seconds'),
       (v_root, 'SpawnAgent', '{"agentType": "web-researcher"}'::jsonb,
        'Rule governance guidance generally asks for an owner for every rule.', 1, 22000,
        v_start + interval '34 seconds'),
       (v_root, 'SpawnAgent', '{"agentType": "case-analyst"}'::jsonb,
        'Cases are closed by an analyst once the outcome is recorded.', 1, 19000, v_start + interval '60 seconds');

INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId", "ModelTypeId", "InputTokens", "OutputTokens", "CachedInputTokens",
                                 "FinishReasonId", "DurationMs", "FirstChunkMs", "CreatedDate")
VALUES (v_root, 1, 2300, 330, 0, 3, 4100, 600, v_start + interval '1 seconds'),
       (v_root, 1, 4100, 120, 2300, 3, 2000, 410, v_start + interval '33 seconds'),
       (v_root, 1, 5400, 140, 4100, 3, 2200, 420, v_start + interval '59 seconds'),
       (v_root, 1, 6600, 150, 5400, 3, 2300, 430, v_start + interval '65 seconds'),
       (v_root, 1, 7000, 210, 6600, 1, 2500, 440, v_start + interval '89 seconds'),
       (v_a, 1, 2500, 260, 0, 1, 2900, 450, v_start + interval '35 seconds'),
       (v_b, 1, 2600, 240, 0, 1, 2800, 430, v_start + interval '61 seconds');

INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId", "InputTokens", "CachedInputTokens", "OutputTokens", "ChatCost",
                                "TotalCost", "CreatedDate")
VALUES (v_root, 30500, 18400, 1450, 0.0349, 0.0349, v_now);
PERFORM
pg_temp.seed_turns_conversation('Fraud rules changed this week', ARRAY[v_root]);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedAskJoobyDriftDemonstration');
