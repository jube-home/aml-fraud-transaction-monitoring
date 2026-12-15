DO
$seed$
DECLARE
v_now timestamp := date_trunc('second', now() at time zone 'utc');
    v_tenant
integer := pg_temp.seed_tenant();
    v_start
timestamp := date_trunc('second', now() at time zone 'utc') - interval '10800 seconds';
    v_routing_a
integer;
    v_routing_b
integer;
    v_a
integer;
    v_b
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyRoutingAndContextDemonstration') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyRun" WHERE "TenantRegistryId" = v_tenant AND "CreatedUser" = 'Analyst'
                  AND "Task" = 'Yes do the same for the card model') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyRouting" ("TenantRegistryId", "Task", "Stage", "AgentType", "Score", "EmbeddingRequests",
                               "EmbeddingValues", "DurationMs", "CreatedDate", "CreatedUser")
VALUES (v_tenant, 'Why did the fraud classifier score the large card payment so highly?', 2, 'model-risk', 0.91, 1, 1,
        38, v_start, 'Analyst') RETURNING "Id"
INTO v_routing_a;

INSERT INTO "AskJoobyRun" ("TenantRegistryId", "ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result",
                           "StatusId", "DurationMs", "CreatedDate", "CreatedUser", "StopReasonId", "AskJoobyRoutingId",
                           "SettingsStamp", "LastActivityDate")
VALUES (v_tenant, NULL, 'model-risk', 0, 'Why did the fraud classifier score the large card payment so highly?',
        'The classifier leans mostly on payment velocity and device age.', 2, 21000, v_start, 'Analyst', 1, v_routing_a,
        'a41f09c2', v_start) RETURNING "Id"
INTO v_a;

INSERT INTO "AskJoobyRouting" ("TenantRegistryId", "Task", "Stage", "AgentType", "Score", "EmbeddingRequests",
                               "EmbeddingValues", "DurationMs", "CreatedDate", "CreatedUser")
VALUES (v_tenant, 'Yes do the same for the card model', 7, 'model-risk', 0.21, 1, 1, 36,
        v_start + interval '600 seconds', 'Analyst') RETURNING "Id"
INTO v_routing_b;

INSERT INTO "AskJoobyRun" ("TenantRegistryId", "ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result",
                           "StatusId", "DurationMs", "CreatedDate", "CreatedUser", "StopReasonId", "AskJoobyRoutingId",
                           "SettingsStamp", "LastActivityDate")
VALUES (v_tenant, NULL, 'model-risk', 0, 'Yes do the same for the card model',
        'For the card model the same two variables lead, in the other order.', 2, 17000,
        v_start + interval '600 seconds', 'Analyst', 1, v_routing_b, 'a41f09c2',
        v_start + interval '600 seconds') RETURNING "Id"
INTO v_b;

INSERT INTO "AskJoobyTurnEvent" ("TenantRegistryId", "AskJoobyRunId", "KindId", "DetailJson", "CreatedDate",
                                 "CreatedUser", "Deleted")
VALUES (v_tenant, v_a, 14, '{"reason":"Timeout","messages":58,"timeoutSeconds":60}', v_start + interval '82 seconds',
        'Analyst', 0),
       (v_tenant, v_b, 15, '{"messages":64,"kept":6,"beforeCharacters":71200,"afterCharacters":2300,"structured":true}',
        v_start + interval '640 seconds', 'Analyst', 0);

INSERT INTO "AskJoobyModelCall" ("AskJoobyRunId", "ModelTypeId", "InputTokens", "OutputTokens", "CachedInputTokens",
                                 "FinishReasonId", "DurationMs", "FirstChunkMs", "CreatedDate")
VALUES (v_a, 1, 3100, 260, 0, 1, 4200, 500, v_start + interval '2 seconds'),
       (v_b, 1, 3400, 180, 2900, 1, 3300, 420, v_start + interval '602 seconds');

INSERT INTO "AskJoobyTurnCost" ("AskJoobyRunId", "InputTokens", "CachedInputTokens", "OutputTokens", "ChatCost",
                                "TotalCost", "CreatedDate")
VALUES (v_a, 3100, 0, 260, 0.0021, 0.0021, v_now),
       (v_b, 3400, 2900, 180, 0.0011, 0.0011, v_now);
PERFORM
pg_temp.seed_turns_conversation('Why the classifier scored a card payment highly', ARRAY[v_a, v_b]);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedAskJoobyRoutingAndContextDemonstration');
