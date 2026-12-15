DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_104
integer;
    v_run_169
integer;
    v_message_1080
integer;
    v_message_1081
integer;
    v_message_1082
integer;
    v_message_1083
integer;
    v_message_1084
integer;
    v_message_1085
integer;
    v_message_1086
integer;
    v_message_1087
integer;
    v_message_1088
integer;
    v_message_1089
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'administration.permissions.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = 'aaa15bc5-2434-5c7e-b916-1cc5479220a1') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Who can do what', NULL, NULL, v_tenant, 'aaa15bc5-2434-5c7e-b916-1cc5479220a1', E 'Administrator', v_base,
        v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Which roles can approve a model change, and who holds them?', 4, E 'general', NULL, 0, 0, 2, NULL,
        v_base + interval '0.240 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_104;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Which roles can approve a model change, and who holds them?',
        E 'Permissions held per role: 5 row(s), 2 column(s). Columns: Name, Permissions. First 3: Name=Administrator, Permissions=82 | Name=Process Supervisor, Permissions=75 | Name=Smoke: Case Supervisor, Permissions=12. A permission is granted to a role and a role to a user, so to find who can do a thing find the roles that hold its permission and then the users in those roles.',
        2, 193, v_base + interval '0.254 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.261 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_104, NULL,
        NULL) RETURNING "Id"
INTO v_run_169;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Which roles can approve a model change, and who holds them?', v_base + interval '0.041 seconds', 1, NULL,
        NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1080;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.283 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1081;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.297 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1082;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.313 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the permissions each role holds","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1083;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.325 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the permissions each role holds -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1084;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.338 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1085;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.364 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT r."Name", count(p."Id") AS "Permissions" FROM "RoleRegistry" r LEFT JOIN "RoleRegistryPermission" p ON p."RoleRegistryId" = r."Id" AND...\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1086;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.375 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1087;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.474 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT r."Name", count(p."Id") AS "Permissions" FROM "RoleRegistry" r LEFT JOIN "RoleRegistryPermission" p ON p."RoleRegistryId" = r."Id" AND..., label: scripted\nReturned: 5 row(s), 2 column(s). data_pointer: "tbl_efcbb13e11bc4ae5a621c1e6fd97437a". Columns: Name, Permissions. First 3: Name=Administrator, Permissions=82 | Name=Process Supervisor, Permissions=75 | Name=Smoke: Case Supervisor, Permissions=12. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1088;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'Permissions held per role: 5 row(s), 2 column(s). Columns: Name, Permissions. First 3: Name=Administrator, Permissions=82 | Name=Process Supervisor, Permissions=75 | Name=Smoke: Case Supervisor, Permissions=12. A permission is granted to a role and a role to a user, so to find who can do a thing find the roles that hold its permission and then the users in those roles.',
        v_base + interval '0.495 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_169) RETURNING "Id"
INTO v_message_1089;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Count the permissions each role holds", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the permissions each role holds -> answered by you. Check: The result comes back',
        1, 15, v_base + interval '0.297 seconds', v_run_169);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT r.\\"Name\\", count(p.\\"Id\\") AS \\"Permissions\\" FROM \\"RoleRegistry\\" r LEFT JOIN \\"RoleRegistryPermission\\" p ON p.\\"RoleRegistryId\\" = r.\\"Id\\" AND coalesce(p.\\"Deleted\\", 0) = 0 WHERE coalesce(r.\\"Deleted\\", 0) = 0 GROUP BY r.\\"Name\\" ORDER BY 2 DESC"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 12, v_base + interval '0.337 seconds', v_run_169);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT r.\\"Name\\", count(p.\\"Id\\") AS \\"Permissions\\" FROM \\"RoleRegistry\\" r LEFT JOIN \\"RoleRegistryPermission\\" p ON p.\\"RoleRegistryId\\" = r.\\"Id\\" AND coalesce(p.\\"Deleted\\", 0) = 0 WHERE coalesce(r.\\"Deleted\\", 0) = 0 GROUP BY r.\\"Name\\" ORDER BY 2 DESC", "label": "scripted"}',
        E '5 row(s), 2 column(s). data_pointer: "tbl_efcbb13e11bc4ae5a621c1e6fd97437a". Columns: Name, Permissions. First 3: Name=Administrator, Permissions=82 | Name=Process Supervisor, Permissions=75 | Name=Smoke: Case Supervisor, Permissions=12. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 88, v_base + interval '0.372 seconds', v_run_169);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.290 seconds', NULL, NULL, NULL, NULL, v_run_169);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.331 seconds', NULL, NULL, NULL, NULL, v_run_169);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.358 seconds', NULL, NULL, NULL, NULL, v_run_169);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 1, 0, v_base + interval '0.475 seconds', NULL, NULL, NULL, NULL, v_run_169);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.501 seconds', v_run_169);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the permissions each role holds","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.307 seconds', 0, NULL, NULL, v_run_169, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":412}', v_base + interval '0.320 seconds', 0, NULL, NULL,
        v_run_169, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'administration.permissions.r1', v_conversation, E 'administration', 3, E 'rag-117683:43c9b917d739',
        E 'GA-040',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_106
integer;
    v_run_171
integer;
    v_message_1098
integer;
    v_message_1099
integer;
    v_message_1100
integer;
    v_message_1101
integer;
    v_message_1102
integer;
    v_message_1103
integer;
    v_message_1104
integer;
    v_message_1105
integer;
    v_message_1106
integer;
    v_message_1107
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'ask-jooby.review-turn.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '8544b49f-ed0a-5688-a44c-4b325aa2fd1f') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'How did my turns go', NULL, NULL, v_tenant, '8544b49f-ed0a-5688-a44c-4b325aa2fd1f', E 'Administrator',
        v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'How did my last turn go, and was it proportionate?', 4, E 'general', NULL, 0, 0, 4, NULL,
        v_base + interval '0.282 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_106;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'How did my last turn go, and was it proportionate?',
        E 'Recent root turns by effort grade (1 proportionate, 2 heavy, 3 extreme, empty not graded): 1 row(s), 2 column(s). Columns: HealthEffortId, Turns. First 1: HealthEffortId=null, Turns=1. A heavy or extreme turn is one that used far more retrieval, tools or specialists than the answer needed; open it on the runs monitor to see which.',
        2, 110, v_base + interval '0.302 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.305 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_106, NULL,
        NULL) RETURNING "Id"
INTO v_run_171;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'How did my last turn go, and was it proportionate?', v_base + interval '0.097 seconds', 1, NULL, NULL,
        NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1098;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.320 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1099;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.339 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1100;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.343 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the recent turns by effort","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1101;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.364 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the recent turns by effort -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1102;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.373 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1103;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.383 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "HealthEffortId", count(*) AS "Turns" FROM "AskJoobyRun" WHERE "ParentAskJoobyRunId" IS NULL GROUP BY "HealthEffortId" ORDER BY 1\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1104;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.403 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1105;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.438 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "HealthEffortId", count(*) AS "Turns" FROM "AskJoobyRun" WHERE "ParentAskJoobyRunId" IS NULL GROUP BY "HealthEffortId" ORDER BY 1, label: scripted\nReturned: 1 row(s), 2 column(s). data_pointer: "tbl_ad97d20e7ac94dc3b3aee828ab793eca". Columns: HealthEffortId, Turns. First 1: HealthEffortId=null, Turns=1. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1106;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'Recent root turns by effort grade (1 proportionate, 2 heavy, 3 extreme, empty not graded): 1 row(s), 2 column(s). Columns: HealthEffortId, Turns. First 1: HealthEffortId=null, Turns=1. A heavy or extreme turn is one that used far more retrieval, tools or specialists than the answer needed; open it on the runs monitor to see which.',
        v_base + interval '0.450 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_171) RETURNING "Id"
INTO v_message_1107;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Count the recent turns by effort", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the recent turns by effort -> answered by you. Check: The result comes back',
        1, 5, v_base + interval '0.338 seconds', v_run_171);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"HealthEffortId\\", count(*) AS \\"Turns\\" FROM \\"AskJoobyRun\\" WHERE \\"ParentAskJoobyRunId\\" IS NULL GROUP BY \\"HealthEffortId\\" ORDER BY 1"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 8, v_base + interval '0.368 seconds', v_run_171);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"HealthEffortId\\", count(*) AS \\"Turns\\" FROM \\"AskJoobyRun\\" WHERE \\"ParentAskJoobyRunId\\" IS NULL GROUP BY \\"HealthEffortId\\" ORDER BY 1", "label": "scripted"}',
        E '1 row(s), 2 column(s). data_pointer: "tbl_ad97d20e7ac94dc3b3aee828ab793eca". Columns: HealthEffortId, Turns. First 1: HealthEffortId=null, Turns=1. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 37, v_base + interval '0.394 seconds', v_run_171);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.331 seconds', NULL, NULL, NULL, NULL, v_run_171);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.362 seconds', NULL, NULL, NULL, NULL, v_run_171);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.383 seconds', NULL, NULL, NULL, NULL, v_run_171);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.437 seconds', NULL, NULL, NULL, NULL, v_run_171);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.460 seconds', v_run_171);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the recent turns by effort","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.341 seconds', 0, NULL, NULL, v_run_171, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":398}', v_base + interval '0.348 seconds', 0, NULL, NULL,
        v_run_171, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'ask-jooby.review-turn.r1', v_conversation, E 'ask-jooby', 3, E 'rag-117683:43c9b917d739',
        E 'GA-049',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '121 seconds';
    v_conversation
integer;
    v_routing_107
integer;
    v_run_172
integer;
    v_message_1108
integer;
    v_message_1109
integer;
    v_message_1110
integer;
    v_message_1111
integer;
    v_message_1112
integer;
    v_message_1113
integer;
    v_message_1114
integer;
    v_message_1115
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'ask-jooby.tune-wandering-turn.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '937500c1-3e0e-5965-b5d2-863e31716daf') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'How do I tune a turn that wanders', NULL, NULL, v_tenant, '937500c1-3e0e-5965-b5d2-863e31716daf',
        E 'Administrator', v_base, v_base + interval '1 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'My turns keep wandering and calling the same tools. What do I change?', 4, E 'general', NULL, 0, 0, 2, NULL,
        v_base + interval '0.303 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_107;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'My turns keep wandering and calling the same tools. What do I change?',
        E 'From the documentation: Found 3 Bites. Relevant Bites, most relevant first. Where the reranker scored a Bite its relevance score is shown under its heading: higher is more relevant, and a low score means the Bite may not answer the question. [Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni3.yml) # Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) - **Category:** Infrastructure - **File:** `Jube.Cluster/patroni/patroni3.yml` - **Kind:** Infrastructure *(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-desc... Open the run on the runs monitor first to see whether the drift chip or the effort grade fired, then change one setting at a time and watch the next turns.',
        2, 1575, v_base + interval '0.314 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.317 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_107, NULL,
        NULL) RETURNING "Id"
INTO v_run_172;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'My turns keep wandering and calling the same tools. What do I change?', v_base + interval '0.090 seconds',
        1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1108;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.326 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1109;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.331 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1110;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.333 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Search the documentation for turn tuning","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1111;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.335 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Search the documentation for turn tuning -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1112;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Grazing the Pasture for "tune a turn that wanders drift mode relevance floor plan mode"...',
        v_base + interval '0.341 seconds', 2, NULL, NULL, 6, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1113;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL,
        E 'Grazed the Pasture for "tune a turn that wanders drift mode relevance floor plan mode" -- returned 3 Bites.',
        v_base + interval '1.902 seconds', 2, NULL, NULL, 6, NULL,
        E 'Passed: query: tune a turn that wanders drift mode relevance floor plan mode\nReturned: Found 3 Bites.\n\nRelevant Bites, most relevant first. Where the reranker scored a Bite its relevance score is shown under its heading: higher is more relevant, and a low score means the Bite may not answer the question.\n\n[Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni3.yml)\n# Jube.Cluster/patroni/patroni3.yml (continued 2 of 3)\n\n- **Category:** Infrastructure\n- **File:** `Jube.Cluster/patroni/patroni3.yml`\n- **Kind:** Infrastructure\n\n*(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-describing original.)*\n\n        # identical across every cluster member rather than it drifting node-by-node. On an already-bootstrapped\n        # cluster, editing this file alone does nothing -- push it live with `patronictl edit-config`, then\n        # roll the restart one node at a time (`patronictl restart postgres-cluster <member>`) so a standby is\n        # never down at the same time as the primary.\n        shared_preload_libraries: pg_stat_statements\n        pg_stat_statements.track...',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1114;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'From the documentation: Found 3 Bites. Relevant Bites, most relevant first. Where the reranker scored a Bite its relevance score is shown under its heading: higher is more relevant, and a low score means the Bite may not answer the question. [Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni3.yml) # Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) - **Category:** Infrastructure - **File:** `Jube.Cluster/patroni/patroni3.yml` - **Kind:** Infrastructure *(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-desc... Open the run on the runs monitor first to see whether the drift chip or the effort grade fired, then change one setting at a time and watch the next turns.',
        v_base + interval '1.910 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_172) RETURNING "Id"
INTO v_message_1115;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Search the documentation for turn tuning", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Search the documentation for turn tuning -> answered by you. Check: The result comes back',
        1, 2, v_base + interval '0.331 seconds', v_run_172);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'SearchRag', E '{"query": "tune a turn that wanders drift mode relevance floor plan mode"}',
        E 'Found 3 Bites.\n\nRelevant Bites, most relevant first. Where the reranker scored a Bite its relevance score is shown under its heading: higher is more relevant, and a low score means the Bite may not answer the question.\n\n[Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni3.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni3.yml)\n# Jube.Cluster/patroni/patroni3.yml (continued 2 of 3)\n\n- **Category:** Infrastructure\n- **File:** `Jube.Cluster/patroni/patroni3.yml`\n- **Kind:** Infrastructure\n\n*(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-describing original.)*\n\n        # identical across every cluster member rather than it drifting node-by-node. On an already-bootstrapped\n        # cluster, editing this file alone does nothing -- push it live with `patronictl edit-config`, then\n        # roll the restart one node at a time (`patronictl restart postgres-cluster <member>`) so a standby is\n        # never down at the same time as the primary.\n        shared_preload_libraries: pg_stat_statements\n        pg_stat_statements.track: all\n        pg_stat_statements.max: 10000\n        wal_level: replica\n        max_wal_senders: 10\n        wal_sender_timeout: 60s\n        wal_receiver_timeout: 60s\n        wal_keep_size: 1GB\n        max_slot_wal_keep_size: 4GB\n        max_replication_slots: 10\n        max_wal_size: 2GB\n        min_wal_size: 512MB\n        # Spreads checkpoint I/O smoothly across most of the interval rather than bursting it.\n        checkpoint_timeout: 15min\n        checkpoint_completion_target: 0.9\n        shared_buffers: 1GB\n        maintenance_work_mem: 256MB\n        effective_cache_size: 3GB\n        work_mem: 16MB\n        # A client''s COMMIT returns as soon as the local WAL write completes, without waiting for the\n        # synchronous standby''s acknowledgement over the network - see synchronous_mode above for how\n        # failover safety is still guaranteed separately from this.\n        synchronous_commit: "off"\n        wal_buffers: 64MB\n        # Trades a small amount of CPU for meaningfully less WAL volume to write and ship.\n        wal_compression: lz4\n        wal_writer_delay: 200ms\n        # Briefly batches concurrent commits (microseconds) so their WAL flushes can be amortised together\n        # under load - a classic high-throughput OLTP tuning, appropriate for a continuous stream of\n        # transaction-monitoring writes rather than occasional writes.\n        commit_delay: 1000\n        commit_siblings: 10\n        autovacuum_max_workers: 3\n        autovacuum_naptime: 15s\n        autovacuum_vacuum_cost_delay: 2ms\n        # Tuned meaningfully more aggressive than Postgres''s defaults (an order of magnitude larger) - a\n        # high-insert-rate workload accumulates dead tuples and stale statistics faster than the defaults\n        # assume, and letting either lag invites both bloat and poor query plans.\n        autovacuum_vacuum_scale_factor: 0.01\n        autovacuum_analyze_scale_factor: 0.005\n        # Continuously ships WAL to pgBackRest for point-in-time recovery; archive_timeout below bounds the\n        # maximum window of committed-but-not-yet-archived data if archiving somehow stalled.\n        archive_mode: "on"\n        archive_command: ''pgbackrest --lock-path=/var/lib/postgresql/tmp/pgbackrest-lock --stanza=postgres-cluster archive-push %p''\n        archive_timeout: 60s\n  initdb:\n    - encoding: UTF8\n    - data-checksums\n\n  pg_hba:\n    # Patroni inter-node replication — overlay subnet only\n    - host replication replicator 10.0.1.0/24 scram-sha-256\n    # Patroni rewind — needs superuser access between nodes\n    - host all postgres 10.0.1.0/24 scram-sha-256\n\n[Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni2.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni2.yml)\n# Jube.Cluster/patroni/patroni2.yml (continued 2 of 3)\n\n- **Category:** Infrastructure\n- **File:** `Jube.Cluster/patroni/patroni2.yml`\n- **Kind:** Infrastructure\n\n*(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-describing original.)*\n\n        # identical across every cluster member rather than it drifting node-by-node. On an already-bootstrapped\n        # cluster, editing this file alone does nothing -- push it live with `patronictl edit-config`, then\n        # roll the restart one node at a time (`patronictl restart postgres-cluster <member>`) so a standby is\n        # never down at the same time as the primary.\n        shared_preload_libraries: pg_stat_statements\n        pg_stat_statements.track: all\n        pg_stat_statements.max: 10000\n        wal_level: replica\n        max_wal_senders: 10\n        wal_sender_timeout: 60s\n        wal_receiver_timeout: 60s\n        wal_keep_size: 1GB\n        max_slot_wal_keep_size: 4GB\n        max_replication_slots: 10\n        max_wal_size: 2GB\n        min_wal_size: 512MB\n        # Spreads checkpoint I/O smoothly across most of the interval rather than bursting it.\n        checkpoint_timeout: 15min\n        checkpoint_completion_target: 0.9\n        shared_buffers: 1GB\n        maintenance_work_mem: 256MB\n        effective_cache_size: 3GB\n        work_mem: 16MB\n        # A client''s COMMIT returns as soon as the local WAL write completes, without waiting for the\n        # synchronous standby''s acknowledgement over the network - see synchronous_mode above for how\n        # failover safety is still guaranteed separately from this.\n        synchronous_commit: "off"\n        wal_buffers: 64MB\n        # Trades a small amount of CPU for meaningfully less WAL volume to write and ship.\n        wal_compression: lz4\n        wal_writer_delay: 200ms\n        # Briefly batches concurrent commits (microseconds) so their WAL flushes can be amortised together\n        # under load - a classic high-throughput OLTP tuning, appropriate for a continuous stream of\n        # transaction-monitoring writes rather than occasional writes.\n        commit_delay: 1000\n        commit_siblings: 10\n        autovacuum_max_workers: 3\n        autovacuum_naptime: 15s\n        autovacuum_vacuum_cost_delay: 2ms\n        # Tuned meaningfully more aggressive than Postgres''s defaults (an order of magnitude larger) - a\n        # high-insert-rate workload accumulates dead tuples and stale statistics faster than the defaults\n        # assume, and letting either lag invites both bloat and poor query plans.\n        autovacuum_vacuum_scale_factor: 0.01\n        autovacuum_analyze_scale_factor: 0.005\n        # Continuously ships WAL to pgBackRest for point-in-time recovery; archive_timeout below bounds the\n        # maximum window of committed-but-not-yet-archived data if archiving somehow stalled.\n        archive_mode: "on"\n        archive_command: ''pgbackrest --lock-path=/var/lib/postgresql/tmp/pgbackrest-lock --stanza=postgres-cluster archive-push %p''\n        archive_timeout: 60s\n  initdb:\n    - encoding: UTF8\n    - data-checksums\n\n  pg_hba:\n    # Patroni inter-node replication — overlay subnet only\n    - host replication replicator 10.0.1.0/24 scram-sha-256\n    # Patroni rewind — needs superuser access between nodes\n    - host all postgres 10.0.1.0/24 scram-sha-256\n\n[Infrastructure/Infrastructure] Jube.Cluster/patroni/patroni4.yml (continued 2 of 3) (Jube.Cluster/patroni/patroni4.yml)\n# Jube.Cluster/patroni/patroni4.yml (continued 2 of 3)\n\n- **Category:** Infrastructure\n- **File:** `Jube.Cluster/patroni/patroni4.yml`\n- **Kind:** Infrastructure\n\n*(Mechanical, line-packed continuation of an oversized Infrastructure chunk — too large to match or embed whole. The sibling pieces share this one''s ParentHash; promote one hop for the full, self-describing original.)*\n\n        # identical across every cluster member rather than it drifting node-by-node. On an already-bootstrapped\n        # cluster, editing this file alone does nothing -- push it live with `patronictl edit-config`, then\n        # roll the restart one node at a time (`patronictl restart postgres-cluster <member>`) so a standby is\n        # never down at the same time as the primary.\n        shared_preload_libraries: pg_stat_statements\n        pg_stat_statements.track: all\n        pg_stat_statements.max: 10000\n        wal_level: replica\n        max_wal_senders: 10\n        wal_sender_timeout: 60s\n        wal_receiver_timeout: 60s\n        wal_keep_size: 1GB\n        max_slot_wal_keep_size: 4GB\n        max_replication_slots: 10\n        max_wal_size: 2GB\n        min_wal_size: 512MB\n        # Spreads checkpoint I/O smoothly across most of the interval rather than bursting it.\n        checkpoint_timeout: 15min\n        checkpoint_completion_target: 0.9\n        shared_buffers: 1GB\n        maintenance_work_mem: 256MB\n        effective_cache_size: 3GB\n        work_mem: 16MB\n        # A client''s COMMIT returns as soon as the local WAL write completes, without waiting for the\n        # synchronous standby''s acknowledgement over the network - see synchronous_mode above for how\n        # failover safety is still guaranteed separately from this.\n        synchronous_commit: "off"\n        wal_buffers: 64MB\n        # Trades a small amount of CPU for meaningfully less WAL volume to write and ship.\n        wal_compression: lz4\n        wal_writer_delay: 200ms\n        # Briefly batches concurrent commits (microseconds) so their WAL flushes can be amortised together\n        # under load - a classic high-throughput OLTP tuning, appropriate for a continuous stream of\n        # transaction-monitoring writes rather than occasional writes.\n        commit_delay: 1000\n        commit_siblings: 10\n        autovacuum_max_workers: 3\n        autovacuum_naptime: 15s\n        autovacuum_vacuum_cost_delay: 2ms\n        # Tuned meaningfully more aggressive than Postgres''s defaults (an order of magnitude larger) - a\n        # high-insert-rate workload accumulates dead tuples and stale statistics faster than the defaults\n        # assume, and letting either lag invites both bloat and poor query plans.\n        autovacuum_vacuum_scale_factor: 0.01\n        autovacuum_analyze_scale_factor: 0.005\n        # Continuously ships WAL to pgBackRest for point-in-time recovery; archive_timeout below bounds the\n        # maximum window of committed-but-not-yet-archived data if archiving somehow stalled.\n        archive_mode: "on"\n        archive_command: ''pgbackrest --lock-path=/var/lib/postgresql/tmp/pgbackrest-lock --stanza=postgres-cluster archive-push %p''\n        archive_timeout: 60s\n  initdb:\n    - encoding: UTF8\n    - data-checksums\n\n  pg_hba:\n    # Patroni inter-node replication — overlay subnet only\n    - host replication replicator 10.0.1.0/24 scram-sha-256\n    # Patroni rewind — needs superuser access between nodes\n    - host all postgres 10.0.1.0/24 scram-sha-256\n\n',
        1, 1549, v_base + interval '0.341 seconds', v_run_172);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.329 seconds', NULL, NULL, NULL, NULL, v_run_172);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.339 seconds', NULL, NULL, NULL, NULL, v_run_172);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '1.903 seconds', NULL, NULL, NULL, NULL, v_run_172);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '1.913 seconds', v_run_172);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Search the documentation for turn tuning","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.332 seconds', 0, NULL, NULL, v_run_172, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":425}', v_base + interval '0.337 seconds', 0, NULL, NULL,
        v_run_172, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'ask-jooby.tune-wandering-turn.r1', v_conversation, E 'ask-jooby', 3, E 'rag-117683:43c9b917d739',
        E 'GA-050',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_96
integer;
    v_run_158
integer;
    v_run_159
integer;
    v_run_160
integer;
    v_run_161
integer;
    v_message_985
integer;
    v_message_986
integer;
    v_message_987
integer;
    v_message_988
integer;
    v_message_989
integer;
    v_message_990
integer;
    v_message_991
integer;
    v_message_992
integer;
    v_message_993
integer;
    v_message_994
integer;
    v_message_995
integer;
    v_message_996
integer;
    v_message_997
integer;
    v_message_998
integer;
    v_message_999
integer;
    v_message_1000
integer;
    v_message_1001
integer;
    v_message_1002
integer;
    v_message_1003
integer;
    v_message_1004
integer;
    v_message_1005
integer;
    v_message_1006
integer;
    v_message_1007
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'cases.explain-held-decision.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '2107a3ab-74e6-5db3-a3e3-632cf12535d4') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Why has my close not taken effect', NULL, NULL, v_tenant, '2107a3ab-74e6-5db3-a3e3-632cf12535d4',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?', 4, E 'general',
        NULL, 0, 0, 1, NULL, v_base + interval '0.228 seconds', v_conversation, v_tenant,
        E 'Administrator') RETURNING "Id"
INTO v_routing_96;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0,
        E 'Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?',
        E 'A close that needs review is held as a decision request until a person with the approving role acts on it. What the specialist found: From the definition supervisor: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] Until it is approved, rejected or expires the case keeps its current status, and the case page names the step it waits at and who can approve.',
        2, 421, v_base + interval '0.229 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.231 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 2, 2, 2, 2, v_conversation, v_tenant, E 'Administrator', v_routing_96, NULL,
        NULL) RETURNING "Id"
INTO v_run_158;
INSERT INTO "AskJoobyRun" ("AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs", "CreatedDate",
                           "AskJoobyRoutingId", "StopReasonId", "SettingsStamp", "LastActivityDate",
                           "StopRequestedDate", "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber",
                           "ResumePlanJson", "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId",
                           "PeakHealthEffortId", "AskJoobyConversationId", "TenantRegistryId", "CreatedUser",
                           "ParentAskJoobyRunId", "ResumeFromRunId", "ProcessInstanceId")
VALUES (E 'case-workflow-admin', 1,
        E 'The caller''s original request, verbatim (cut at 800 characters):\nWhy has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?\n\nYour slice of it is:\nFind the case decision requests and what each waits for\n\nReport: what you found, the evidence, and what you could not establish.',
        E 'From the definition supervisor: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        2, 211, v_base + interval '0.409 seconds', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 1, 2, NULL, NULL, NULL,
        NULL, NULL, NULL, v_conversation, v_tenant, E 'Administrator', v_run_158, NULL, NULL) RETURNING "Id"
INTO v_run_159;
INSERT INTO "AskJoobyRun" ("AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs", "CreatedDate",
                           "AskJoobyRoutingId", "StopReasonId", "SettingsStamp", "LastActivityDate",
                           "StopRequestedDate", "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber",
                           "ResumePlanJson", "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId",
                           "PeakHealthEffortId", "AskJoobyConversationId", "TenantRegistryId", "CreatedUser",
                           "ParentAskJoobyRunId", "ResumeFromRunId", "ProcessInstanceId")
VALUES (E 'case-workflow-admin.definition', 2,
        E 'The caller''s original request, verbatim (cut at 800 characters):\nWhy has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?\n\nYour slice of it is:\nList the case decision requests and their states\n\nReport: what you found, the evidence, and what you could not establish.',
        E 'From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        2, 143, v_base + interval '0.458 seconds', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL,
        NULL, NULL, NULL, v_conversation, v_tenant, E 'Administrator', v_run_159, NULL, NULL) RETURNING "Id"
INTO v_run_160;
INSERT INTO "AskJoobyRun" ("AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs", "CreatedDate",
                           "AskJoobyRoutingId", "StopReasonId", "SettingsStamp", "LastActivityDate",
                           "StopRequestedDate", "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber",
                           "ResumePlanJson", "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId",
                           "PeakHealthEffortId", "AskJoobyConversationId", "TenantRegistryId", "CreatedUser",
                           "ParentAskJoobyRunId", "ResumeFromRunId", "ProcessInstanceId")
VALUES (E 'process-operations', 3,
        E 'The caller''s original request, verbatim (cut at 800 characters):\nWhy has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?\n\nYour slice of it is:\nList the case decision requests and their states using its own tools\n\nReport: what you found, the evidence, and what you could not establish.',
        E 'The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way.',
        2, 74, v_base + interval '0.492 seconds', NULL, NULL, NULL, NULL, NULL, NULL, NULL, 0, NULL, NULL, NULL, NULL,
        NULL, NULL, NULL, v_conversation, v_tenant, E 'Administrator', v_run_160, NULL, NULL) RETURNING "Id"
INTO v_run_161;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Why has the close on case SMK-CL-ALL-OPEN-01 not taken effect, and who has to approve it?',
        v_base + interval '0.095 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_985;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.235 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_986;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.238 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_987;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.241 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"pending","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_988;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.242 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Find the case -> answered by you. Check: The result comes back\n2. [ ] Ask the workflow desk which decisions are waiting on it -> case-workflow-admin. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_989;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.248 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_990;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.305 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "Id", "CaseKeyValue" FROM "Case" WHERE "CaseKeyValue" = ''SMK-CL-ALL-OPEN-01''\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_991;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.319 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_992;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.380 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "Id", "CaseKeyValue" FROM "Case" WHERE "CaseKeyValue" = ''SMK-CL-ALL-OPEN-01'', label: scripted\nReturned: 1 row(s), 2 column(s). data_pointer: "tbl_ea4bc1a7bbad4060bd4e5aeac58581db". Columns: Id, CaseKeyValue. First 1: Id=2273, CaseKeyValue=SMK-CL-ALL-OPEN-01. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_993;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling in Miroslava from Case Workflow Admin...', v_base + interval '0.387 seconds', 5, NULL, NULL,
        NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_994;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.409 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":2,"replan":false,"auto":true,"current":2,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"in_progress","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[{"number":2,"from":"pending","to":"in_progress"}]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_995;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Miroslava] Miroslava picking up the yoke...', v_base + interval '0.418 seconds', 5, NULL, NULL, NULL,
        NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_996;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Miroslava] Calling in Stefania from Case Workflow Admin Definition...',
        v_base + interval '0.445 seconds', 5, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_997;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Stefania] Stefania picking up the yoke...', v_base + interval '0.460 seconds', 5, NULL, NULL, NULL,
        NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_998;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Stefania] Calling in Ludwik from Process Operations...', v_base + interval '0.478 seconds', 5, NULL,
        NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_999;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Ludwik] Ludwik picking up the yoke...', v_base + interval '0.494 seconds', 5, NULL, NULL, NULL, NULL,
        NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1000;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Ludwik] Listing case decision request...', v_base + interval '0.525 seconds', 2, NULL, NULL, 13, NULL,
        NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1001;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL,
        E '[Ludwik] Listing case decision request hit an error. (The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments''))',
        v_base + interval '0.580 seconds', 2, NULL, NULL, 13, NULL,
        E 'Passed: caseId: \nFailed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'')',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1002;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Stefania] Ludwik from Process Operations has completed: Zrobyone.', v_base + interval '0.601 seconds',
        5, NULL, NULL, NULL, NULL,
        E 'Passed: agentType: process-operations, task: List the case decision requests and their states using its own tools\nReturned: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way.\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1003;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E '[Miroslava] Stefania from Case Workflow Admin Definition has completed: Yoosh.',
        v_base + interval '0.638 seconds', 5, NULL, NULL, NULL, NULL,
        E 'Passed: agentType: case-workflow-admin.definition, task: List the case decision requests and their states\nReturned: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1004;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.649 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":3,"replan":false,"auto":true,"current":2,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"returned","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[{"number":2,"from":"in_progress","to":"returned"}]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1005;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Miroslava from Case Workflow Admin has completed: Yest.', v_base + interval '0.656 seconds', 5, NULL,
        NULL, NULL, NULL,
        E 'Passed: agentType: case-workflow-admin, task: Find the case decision requests and what each waits for\nReturned: From the definition supervisor: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1006;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'A close that needs review is held as a decision request until a person with the approving role acts on it. What the specialist found: From the definition supervisor: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] Until it is approved, rejected or expires the case keeps its current status, and the case page names the step it waits at and who can approve.',
        v_base + interval '0.673 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_158) RETURNING "Id"
INTO v_message_1007;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Find the case", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Ask the workflow desk which decisions are waiting on it", "check": "The result comes back", "status": "pending", "specialist": "case-workflow-admin"}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Find the case -> answered by you. Check: The result comes back\n2. [ ] Ask the workflow desk which decisions are waiting on it -> case-workflow-admin. Check: The result comes back',
        1, 2, v_base + interval '0.238 seconds', v_run_158);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"Id\\", \\"CaseKeyValue\\" FROM \\"Case\\" WHERE \\"CaseKeyValue\\" = ''SMK-CL-ALL-OPEN-01''"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 43, v_base + interval '0.248 seconds', v_run_158);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"Id\\", \\"CaseKeyValue\\" FROM \\"Case\\" WHERE \\"CaseKeyValue\\" = ''SMK-CL-ALL-OPEN-01''", "label": "scripted"}',
        E '1 row(s), 2 column(s). data_pointer: "tbl_ea4bc1a7bbad4060bd4e5aeac58581db". Columns: Id, CaseKeyValue. First 1: Id=2273, CaseKeyValue=SMK-CL-ALL-OPEN-01. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 63, v_base + interval '0.306 seconds', v_run_158);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'SpawnAgent',
        E '{"task": "Find the case decision requests and what each waits for", "agentType": "case-workflow-admin"}',
        E 'From the definition supervisor: From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).] [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        1, 267, v_base + interval '0.381 seconds', v_run_158);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'SpawnAgent',
        E '{"task": "List the case decision requests and their states", "agentType": "case-workflow-admin.definition"}',
        E 'From the leaf: The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way. [Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        1, 188, v_base + interval '0.442 seconds', v_run_159);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'SpawnAgent',
        E '{"task": "List the case decision requests and their states using its own tools", "agentType": "process-operations"}',
        E 'The decision requests are: CaseDecisionRequestList failed: The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'') Read what that says before trying anything else -- calling the same tool again with the same arguments will fail the same way.\n\n[Turn so far: 3 Joobrik(s) sent out, 7 tool call(s).]',
        1, 118, v_base + interval '0.477 seconds', v_run_160);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'CaseDecisionRequestList', E '{"caseId": ""}',
        E 'The arguments dictionary is missing a value for the required parameter ''state''. (Parameter ''arguments'')',
        2, 55, v_base + interval '0.516 seconds', v_run_161);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.237 seconds', NULL, NULL, NULL, NULL, v_run_158);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.245 seconds', NULL, NULL, NULL, NULL, v_run_158);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.300 seconds', NULL, NULL, NULL, NULL, v_run_158);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.377 seconds', NULL, NULL, NULL, NULL, v_run_158);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.434 seconds', NULL, NULL, NULL, NULL, v_run_159);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.472 seconds', NULL, NULL, NULL, NULL, v_run_160);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.512 seconds', NULL, NULL, NULL, NULL, v_run_161);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.580 seconds', NULL, NULL, NULL, NULL, v_run_161);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 1, 1, v_base + interval '0.601 seconds', NULL, NULL, NULL, NULL, v_run_160);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.638 seconds', NULL, NULL, NULL, NULL, v_run_159);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.654 seconds', NULL, NULL, NULL, NULL, v_run_158);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 4, 4, 0.0, NULL, NULL, 0.0, v_base + interval '0.678 seconds', v_run_158);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"pending","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.240 seconds', 0, NULL, NULL, v_run_158, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":481}', v_base + interval '0.244 seconds', 0, NULL, NULL,
        v_run_158, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (2,
        E '{"revision":2,"replan":false,"auto":true,"current":2,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"in_progress","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[{"number":2,"from":"pending","to":"in_progress"}]}',
        v_base + interval '0.393 seconds', 0, NULL, NULL, v_run_158, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (2,
        E '{"revision":3,"replan":false,"auto":true,"current":2,"reason":null,"steps":[{"number":1,"step":"Find the case","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Ask the workflow desk which decisions are waiting on it","status":"returned","specialist":"case-workflow-admin","stable":null,"check":"The result comes back"}],"changes":[{"number":2,"from":"in_progress","to":"returned"}]}',
        v_base + interval '0.647 seconds', 0, NULL, NULL, v_run_158, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":5,"reason":"delegation","characters":482}', v_base + interval '0.652 seconds', 0, NULL, NULL,
        v_run_158, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'cases.explain-held-decision.r1', v_conversation, E 'cases', 3, E 'rag-117683:43c9b917d739',
        E 'GA-006',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_94
integer;
    v_run_156
integer;
    v_message_965
integer;
    v_message_966
integer;
    v_message_967
integer;
    v_message_968
integer;
    v_message_969
integer;
    v_message_970
integer;
    v_message_971
integer;
    v_message_972
integer;
    v_message_973
integer;
    v_message_974
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'cases.find-by-key.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = 'c7654061-2482-51e0-bbda-7f5f5167d56b') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Find a case by its key', NULL, NULL, v_tenant, 'c7654061-2482-51e0-bbda-7f5f5167d56b', E 'Administrator',
        v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Find case SMK-CL-ALL-DONE-01 and tell me where it stands.', 4, E 'general', NULL, 0, 0, 1, NULL,
        v_base + interval '0.229 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_94;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Find case SMK-CL-ALL-DONE-01 and tell me where it stands.',
        E 'I looked the case up by its key. The record says: 1 row(s), 5 column(s). Columns: CaseKeyValue, ClosedStatusId, RiskPriority, RiskValue, CreatedDate. First 1: CaseKeyValue=SMK-CL-ALL-DONE-01, ClosedStatusId=0, RiskPriority=30, RiskValue=500, CreatedDate=20/11/2026 01:39:00. A closed status of 0 means the case is open; a risk priority closer to 100 is looked at sooner.',
        2, 117, v_base + interval '0.230 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.231 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_94, NULL,
        NULL) RETURNING "Id"
INTO v_run_156;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Find case SMK-CL-ALL-DONE-01 and tell me where it stands.', v_base + interval '0.066 seconds', 1, NULL,
        NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_965;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.235 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_966;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.239 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_967;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.241 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Look the case up by its key","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Report its status and risk","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_968;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.243 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Look the case up by its key -> answered by you. Check: The result comes back\n2. [ ] Report its status and risk -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_969;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.248 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_970;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.263 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "CaseKeyValue", "ClosedStatusId", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "CaseKeyValue" = ''SMK-CL-ALL-DONE-01''\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_971;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.265 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_972;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.353 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "CaseKeyValue", "ClosedStatusId", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "CaseKeyValue" = ''SMK-CL-ALL-DONE-01'', label: scripted\nReturned: 1 row(s), 5 column(s). data_pointer: "tbl_af83d5360ac940eb9448c5a5b315a6b0". Columns: CaseKeyValue, ClosedStatusId, RiskPriority, RiskValue, CreatedDate. First 1: CaseKeyValue=SMK-CL-ALL-DONE-01, ClosedStatusId=0, RiskPriority=30, RiskValue=500, CreatedDate=20/11/2026 01:39:00. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_973;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'I looked the case up by its key. The record says: 1 row(s), 5 column(s). Columns: CaseKeyValue, ClosedStatusId, RiskPriority, RiskValue, CreatedDate. First 1: CaseKeyValue=SMK-CL-ALL-DONE-01, ClosedStatusId=0, RiskPriority=30, RiskValue=500, CreatedDate=20/11/2026 01:39:00. A closed status of 0 means the case is open; a risk priority closer to 100 is looked at sooner.',
        v_base + interval '0.409 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_156) RETURNING "Id"
INTO v_message_974;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Look the case up by its key", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Report its status and risk", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Look the case up by its key -> answered by you. Check: The result comes back\n2. [ ] Report its status and risk -> answered by you. Check: The result comes back',
        1, 2, v_base + interval '0.239 seconds', v_run_156);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"CaseKeyValue\\", \\"ClosedStatusId\\", \\"RiskPriority\\", \\"RiskValue\\", \\"CreatedDate\\" FROM \\"Case\\" WHERE \\"CaseKeyValue\\" = ''SMK-CL-ALL-DONE-01''"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 12, v_base + interval '0.248 seconds', v_run_156);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"CaseKeyValue\\", \\"ClosedStatusId\\", \\"RiskPriority\\", \\"RiskValue\\", \\"CreatedDate\\" FROM \\"Case\\" WHERE \\"CaseKeyValue\\" = ''SMK-CL-ALL-DONE-01''", "label": "scripted"}',
        E '1 row(s), 5 column(s). data_pointer: "tbl_af83d5360ac940eb9448c5a5b315a6b0". Columns: CaseKeyValue, ClosedStatusId, RiskPriority, RiskValue, CreatedDate. First 1: CaseKeyValue=SMK-CL-ALL-DONE-01, ClosedStatusId=0, RiskPriority=30, RiskValue=500, CreatedDate=20/11/2026 01:39:00. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 75, v_base + interval '0.265 seconds', v_run_156);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.237 seconds', NULL, NULL, NULL, NULL, v_run_156);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.246 seconds', NULL, NULL, NULL, NULL, v_run_156);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.263 seconds', NULL, NULL, NULL, NULL, v_run_156);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.351 seconds', NULL, NULL, NULL, NULL, v_run_156);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.427 seconds', v_run_156);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Look the case up by its key","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Report its status and risk","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.240 seconds', 0, NULL, NULL, v_run_156, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":434}', v_base + interval '0.245 seconds', 0, NULL, NULL,
        v_run_156, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'cases.find-by-key.r1', v_conversation, E 'cases', 3, E 'rag-117683:43c9b917d739', E 'GA-001',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_95
integer;
    v_run_157
integer;
    v_message_975
integer;
    v_message_976
integer;
    v_message_977
integer;
    v_message_978
integer;
    v_message_979
integer;
    v_message_980
integer;
    v_message_981
integer;
    v_message_982
integer;
    v_message_983
integer;
    v_message_984
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'cases.prioritise-open.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '4d55331a-dcd2-52e6-a845-f61d2aed9687') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Which open cases need attention first', NULL, NULL, v_tenant, '4d55331a-dcd2-52e6-a845-f61d2aed9687',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Which open cases should I look at first this week, and why?', 4, E 'general', NULL, 0, 0, 2, NULL,
        v_base + interval '0.265 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_95;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Which open cases should I look at first this week, and why?',
        E 'These are the five open cases with the highest risk priority, then value: 5 row(s), 4 column(s). Columns: CaseKeyValue, RiskPriority, RiskValue, CreatedDate. First 3: CaseKeyValue=SMK-VOL-0319, RiskPriority=94, RiskValue=7673, CreatedDate=30/10/2026 01:39:00 | CaseKeyValue=SMK-VOL-0124, RiskPriority=94, RiskValue=7657, CreatedDate=14/11/2026 01:09:00 | CaseKeyValue=SMK-VOL-0467, RiskPriority=94, RiskValue=7032, CreatedDate=04/11/2026 01:09:00. Start at the top. Priority is the workflow''s own ranking and value is the money at stake, so a high priority with a high value is the strongest reason to open a case first.',
        2, 221, v_base + interval '0.268 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.273 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_95, NULL,
        NULL) RETURNING "Id"
INTO v_run_157;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Which open cases should I look at first this week, and why?', v_base + interval '0.045 seconds', 1, NULL,
        NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_975;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.290 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_976;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.318 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_977;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 3 steps done', v_base + interval '0.327 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the open cases","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Order them by risk priority and value","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":3,"step":"Say why the first ones come first","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_978;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.344 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the open cases -> answered by you. Check: The result comes back\n2. [ ] Order them by risk priority and value -> answered by you. Check: The result comes back\n3. [ ] Say why the first ones come first -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_979;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.359 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_980;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.403 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "CaseKeyValue", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "ClosedStatusId" = 0 AND "RiskPriority" IS NOT NULL ORDER BY "RiskPriority"...\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_981;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.415 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_982;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.524 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "CaseKeyValue", "RiskPriority", "RiskValue", "CreatedDate" FROM "Case" WHERE "ClosedStatusId" = 0 AND "RiskPriority" IS NOT NULL ORDER BY "RiskPriority"..., label: scripted\nReturned: 5 row(s), 4 column(s). data_pointer: "tbl_a38cacab1ee849d98ef858b80a158236". Columns: CaseKeyValue, RiskPriority, RiskValue, CreatedDate. First 3: CaseKeyValue=SMK-VOL-0319, RiskPriority=94, RiskValue=7673, CreatedDate=30/10/2026 01:39:00 | CaseKeyValue=SMK-VOL-0124, RiskPriority=94, RiskValue=7657, CreatedDate=14/11/2026 01:09:00 | CaseKeyValue=SMK-VOL-0467, RiskPriority=94, RiskValue=7032, CreatedDate=04/11/2026 01:09:00. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_983;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'These are the five open cases with the highest risk priority, then value: 5 row(s), 4 column(s). Columns: CaseKeyValue, RiskPriority, RiskValue, CreatedDate. First 3: CaseKeyValue=SMK-VOL-0319, RiskPriority=94, RiskValue=7673, CreatedDate=30/10/2026 01:39:00 | CaseKeyValue=SMK-VOL-0124, RiskPriority=94, RiskValue=7657, CreatedDate=14/11/2026 01:09:00 | CaseKeyValue=SMK-VOL-0467, RiskPriority=94, RiskValue=7032, CreatedDate=04/11/2026 01:09:00. Start at the top. Priority is the workflow''s own ranking and value is the money at stake, so a high priority with a high value is the strongest reason to open a case first.',
        v_base + interval '0.556 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_157) RETURNING "Id"
INTO v_message_984;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Read the open cases", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Order them by risk priority and value", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Say why the first ones come first", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the open cases -> answered by you. Check: The result comes back\n2. [ ] Order them by risk priority and value -> answered by you. Check: The result comes back\n3. [ ] Say why the first ones come first -> answered by you. Check: The result comes back',
        1, 8, v_base + interval '0.317 seconds', v_run_157);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"CaseKeyValue\\", \\"RiskPriority\\", \\"RiskValue\\", \\"CreatedDate\\" FROM \\"Case\\" WHERE \\"ClosedStatusId\\" = 0 AND \\"RiskPriority\\" IS NOT NULL ORDER BY \\"RiskPriority\\" DESC, \\"RiskValue\\" DESC LIMIT 5"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 40, v_base + interval '0.354 seconds', v_run_157);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"CaseKeyValue\\", \\"RiskPriority\\", \\"RiskValue\\", \\"CreatedDate\\" FROM \\"Case\\" WHERE \\"ClosedStatusId\\" = 0 AND \\"RiskPriority\\" IS NOT NULL ORDER BY \\"RiskPriority\\" DESC, \\"RiskValue\\" DESC LIMIT 5", "label": "scripted"}',
        E '5 row(s), 4 column(s). data_pointer: "tbl_a38cacab1ee849d98ef858b80a158236". Columns: CaseKeyValue, RiskPriority, RiskValue, CreatedDate. First 3: CaseKeyValue=SMK-VOL-0319, RiskPriority=94, RiskValue=7673, CreatedDate=30/10/2026 01:39:00 | CaseKeyValue=SMK-VOL-0124, RiskPriority=94, RiskValue=7657, CreatedDate=14/11/2026 01:09:00 | CaseKeyValue=SMK-VOL-0467, RiskPriority=94, RiskValue=7032, CreatedDate=04/11/2026 01:09:00. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 104, v_base + interval '0.411 seconds', v_run_157);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.308 seconds', NULL, NULL, NULL, NULL, v_run_157);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.345 seconds', NULL, NULL, NULL, NULL, v_run_157);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.402 seconds', NULL, NULL, NULL, NULL, v_run_157);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.524 seconds', NULL, NULL, NULL, NULL, v_run_157);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.597 seconds', v_run_157);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the open cases","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Order them by risk priority and value","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":3,"step":"Say why the first ones come first","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.322 seconds', 0, NULL, NULL, v_run_157, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":480}', v_base + interval '0.339 seconds', 0, NULL, NULL,
        v_run_157, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'cases.prioritise-open.r1', v_conversation, E 'cases', 3, E 'rag-117683:43c9b917d739', E 'GA-002',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_103
integer;
    v_run_168
integer;
    v_message_1070
integer;
    v_message_1071
integer;
    v_message_1072
integer;
    v_message_1073
integer;
    v_message_1074
integer;
    v_message_1075
integer;
    v_message_1076
integer;
    v_message_1077
integer;
    v_message_1078
integer;
    v_message_1079
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'graph.neighbourhood.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '57a4bd8b-f35f-5138-9997-dd23dfb89e25') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Who looks like a hub in the network', NULL, NULL, v_tenant, '57a4bd8b-f35f-5138-9997-dd23dfb89e25',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub.', 4, E 'general', NULL,
        0, 0, 1, NULL, v_base + interval '0.271 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_103;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub.',
        E 'The most connected nodes are: 5 row(s), 5 column(s). Columns: Key, Value, Degree, Hub, ComponentSize. First 3: Key=AccountId, Value=ACC-S0046, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0020, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0002, Degree=35, Hub=0, ComponentSize=36. A hub is a node with many neighbours; a shared device or card is the usual reason, so the next step is to open the neighbourhood of the top one.',
        2, 139, v_base + interval '0.285 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.291 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_103, NULL,
        NULL) RETURNING "Id"
INTO v_run_168;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Show me the network around account SMK-CL-ALL-OPEN-01 and say who looks like a hub.',
        v_base + interval '0.099 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1070;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.312 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1071;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.331 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1072;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.345 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Find the biggest hubs in the graph","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Say what makes them hubs","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1073;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.356 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Find the biggest hubs in the graph -> answered by you. Check: The result comes back\n2. [ ] Say what makes them hubs -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1074;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.369 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1075;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.386 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "Key", "Value", "Degree", "Hub", "ComponentSize" FROM "GraphNode" ORDER BY "Degree" DESC NULLS LAST LIMIT 5\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1076;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.396 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1077;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.457 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "Key", "Value", "Degree", "Hub", "ComponentSize" FROM "GraphNode" ORDER BY "Degree" DESC NULLS LAST LIMIT 5, label: scripted\nReturned: 5 row(s), 5 column(s). data_pointer: "tbl_6feea1e711d64851a3e52ee8dc5b982d". Columns: Key, Value, Degree, Hub, ComponentSize. First 3: Key=AccountId, Value=ACC-S0046, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0020, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0002, Degree=35, Hub=0, ComponentSize=36. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1078;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'The most connected nodes are: 5 row(s), 5 column(s). Columns: Key, Value, Degree, Hub, ComponentSize. First 3: Key=AccountId, Value=ACC-S0046, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0020, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0002, Degree=35, Hub=0, ComponentSize=36. A hub is a node with many neighbours; a shared device or card is the usual reason, so the next step is to open the neighbourhood of the top one.',
        v_base + interval '0.507 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_168) RETURNING "Id"
INTO v_message_1079;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Find the biggest hubs in the graph", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Say what makes them hubs", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Find the biggest hubs in the graph -> answered by you. Check: The result comes back\n2. [ ] Say what makes them hubs -> answered by you. Check: The result comes back',
        1, 18, v_base + interval '0.327 seconds', v_run_168);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"Key\\", \\"Value\\", \\"Degree\\", \\"Hub\\", \\"ComponentSize\\" FROM \\"GraphNode\\" ORDER BY \\"Degree\\" DESC NULLS LAST LIMIT 5"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 16, v_base + interval '0.364 seconds', v_run_168);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"Key\\", \\"Value\\", \\"Degree\\", \\"Hub\\", \\"ComponentSize\\" FROM \\"GraphNode\\" ORDER BY \\"Degree\\" DESC NULLS LAST LIMIT 5", "label": "scripted"}',
        E '5 row(s), 5 column(s). data_pointer: "tbl_6feea1e711d64851a3e52ee8dc5b982d". Columns: Key, Value, Degree, Hub, ComponentSize. First 3: Key=AccountId, Value=ACC-S0046, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0020, Degree=36, Hub=0, ComponentSize=37 | Key=AccountId, Value=ACC-S0002, Degree=35, Hub=0, ComponentSize=36. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 55, v_base + interval '0.390 seconds', v_run_168);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.321 seconds', NULL, NULL, NULL, NULL, v_run_168);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.360 seconds', NULL, NULL, NULL, NULL, v_run_168);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.385 seconds', NULL, NULL, NULL, NULL, v_run_168);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.455 seconds', NULL, NULL, NULL, NULL, v_run_168);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.545 seconds', v_run_168);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Find the biggest hubs in the graph","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Say what makes them hubs","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.335 seconds', 0, NULL, NULL, v_run_168, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":465}', v_base + interval '0.351 seconds', 0, NULL, NULL,
        v_run_168, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'graph.neighbourhood.r1', v_conversation, E 'graph', 3, E 'rag-117683:43c9b917d739', E 'GA-034',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_98
integer;
    v_run_163
integer;
    v_message_1018
integer;
    v_message_1019
integer;
    v_message_1020
integer;
    v_message_1021
integer;
    v_message_1022
integer;
    v_message_1023
integer;
    v_message_1024
integer;
    v_message_1025
integer;
    v_message_1026
integer;
    v_message_1027
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'models.change-approval.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '3090e301-352f-59a5-ad80-8db8632cfe15') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Where do model changes waiting for approval stand', NULL, NULL, v_tenant,
        '3090e301-352f-59a5-ad80-8db8632cfe15', E 'Administrator', v_base, v_base + interval '0 seconds',
        E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Where do the model changes waiting for approval stand, and who has to approve them?', 4, E 'general', NULL,
        0, 0, 1, NULL, v_base + interval '0.282 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_98;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Where do the model changes waiting for approval stand, and who has to approve them?',
        E 'Approvals by state: 2 row(s), 2 column(s). Columns: StateId, Approvals. First 2: StateId=1, Approvals=162 | StateId=2, Approvals=2. A change is made by one person and approved by another, so the author can resubmit or retract it but cannot approve it. I can show where each change stands; the approval itself is made on the approvals page by someone holding the approving role.',
        2, 116, v_base + interval '0.293 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.295 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_98, NULL,
        NULL) RETURNING "Id"
INTO v_run_163;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Where do the model changes waiting for approval stand, and who has to approve them?',
        v_base + interval '0.083 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1018;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.299 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1019;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.304 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1020;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.309 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the model change approvals by state","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1021;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.312 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the model change approvals by state -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1022;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.317 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1023;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.344 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "StateId", count(*) AS "Approvals" FROM "EntityApproval" WHERE coalesce("Deleted", 0) = 0 GROUP BY "StateId" ORDER BY 1\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1024;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.353 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1025;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.418 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "StateId", count(*) AS "Approvals" FROM "EntityApproval" WHERE coalesce("Deleted", 0) = 0 GROUP BY "StateId" ORDER BY 1, label: scripted\nReturned: 2 row(s), 2 column(s). data_pointer: "tbl_4d65b8639b2643ef9ddcada9a8fa1788". Columns: StateId, Approvals. First 2: StateId=1, Approvals=162 | StateId=2, Approvals=2. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1026;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'Approvals by state: 2 row(s), 2 column(s). Columns: StateId, Approvals. First 2: StateId=1, Approvals=162 | StateId=2, Approvals=2. A change is made by one person and approved by another, so the author can resubmit or retract it but cannot approve it. I can show where each change stands; the approval itself is made on the approvals page by someone holding the approving role.',
        v_base + interval '0.452 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_163) RETURNING "Id"
INTO v_message_1027;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Count the model change approvals by state", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the model change approvals by state -> answered by you. Check: The result comes back',
        1, 4, v_base + interval '0.303 seconds', v_run_163);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"StateId\\", count(*) AS \\"Approvals\\" FROM \\"EntityApproval\\" WHERE coalesce(\\"Deleted\\", 0) = 0 GROUP BY \\"StateId\\" ORDER BY 1"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 20, v_base + interval '0.317 seconds', v_run_163);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"StateId\\", count(*) AS \\"Approvals\\" FROM \\"EntityApproval\\" WHERE coalesce(\\"Deleted\\", 0) = 0 GROUP BY \\"StateId\\" ORDER BY 1", "label": "scripted"}',
        E '2 row(s), 2 column(s). data_pointer: "tbl_4d65b8639b2643ef9ddcada9a8fa1788". Columns: StateId, Approvals. First 2: StateId=1, Approvals=162 | StateId=2, Approvals=2. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 53, v_base + interval '0.351 seconds', v_run_163);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.302 seconds', NULL, NULL, NULL, NULL, v_run_163);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.315 seconds', NULL, NULL, NULL, NULL, v_run_163);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.345 seconds', NULL, NULL, NULL, NULL, v_run_163);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.415 seconds', NULL, NULL, NULL, NULL, v_run_163);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.481 seconds', v_run_163);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the model change approvals by state","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.305 seconds', 0, NULL, NULL, v_run_163, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":440}', v_base + interval '0.312 seconds', 0, NULL, NULL,
        v_run_163, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'models.change-approval.r1', v_conversation, E 'models', 3, E 'rag-117683:43c9b917d739', E 'GA-014',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_97
integer;
    v_run_162
integer;
    v_message_1008
integer;
    v_message_1009
integer;
    v_message_1010
integer;
    v_message_1011
integer;
    v_message_1012
integer;
    v_message_1013
integer;
    v_message_1014
integer;
    v_message_1015
integer;
    v_message_1016
integer;
    v_message_1017
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'models.inspect-risk.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '455ad124-8415-55df-825d-8fd2e4ef80af') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Which model carries the most risk', NULL, NULL, v_tenant, '455ad124-8415-55df-825d-8fd2e4ef80af',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Which of our models carries the most risk right now, and which rules drive it?', 4, E 'general', NULL, 0, 0,
        1, NULL, v_base + interval '0.267 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_97;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Which of our models carries the most risk right now, and which rules drive it?',
        E 'Counting activation rules per model gives: 1 row(s), 2 column(s). Columns: Name, Rules. First 1: Name=Detailed Account Financial Transactions, Rules=19. The model with the most rules is the one with the most ways to alert, which is a measure of how much there is to keep correct, not of fraud itself. Open its rules to see which ones fire most.',
        2, 127, v_base + interval '0.280 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.287 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_97, NULL,
        NULL) RETURNING "Id"
INTO v_run_162;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Which of our models carries the most risk right now, and which rules drive it?',
        v_base + interval '0.106 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1008;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.308 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1009;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.331 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1010;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.340 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"List the models","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Count the activation rules each has","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1011;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.355 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] List the models -> answered by you. Check: The result comes back\n2. [ ] Count the activation rules each has -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1012;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.371 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1013;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.392 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT m."Name", count(r."Id") AS "Rules" FROM "EntityAnalysisModel" m LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id"...\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1014;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.394 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1015;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.441 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT m."Name", count(r."Id") AS "Rules" FROM "EntityAnalysisModel" m LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."EntityAnalysisModelId" = m."Id"..., label: scripted\nReturned: 1 row(s), 2 column(s). data_pointer: "tbl_6ea4df7387cf46d58c8ee901ba9ad426". Columns: Name, Rules. First 1: Name=Detailed Account Financial Transactions, Rules=19. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1016;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'Counting activation rules per model gives: 1 row(s), 2 column(s). Columns: Name, Rules. First 1: Name=Detailed Account Financial Transactions, Rules=19. The model with the most rules is the one with the most ways to alert, which is a measure of how much there is to keep correct, not of fraud itself. Open its rules to see which ones fire most.',
        v_base + interval '0.469 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_162) RETURNING "Id"
INTO v_message_1017;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "List the models", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Count the activation rules each has", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] List the models -> answered by you. Check: The result comes back\n2. [ ] Count the activation rules each has -> answered by you. Check: The result comes back',
        1, 9, v_base + interval '0.330 seconds', v_run_162);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT m.\\"Name\\", count(r.\\"Id\\") AS \\"Rules\\" FROM \\"EntityAnalysisModel\\" m LEFT JOIN \\"EntityAnalysisModelActivationRule\\" r ON r.\\"EntityAnalysisModelId\\" = m.\\"Id\\" WHERE coalesce(m.\\"Deleted\\", 0) = 0 GROUP BY m.\\"Name\\" ORDER BY 2 DESC"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 23, v_base + interval '0.367 seconds', v_run_162);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT m.\\"Name\\", count(r.\\"Id\\") AS \\"Rules\\" FROM \\"EntityAnalysisModel\\" m LEFT JOIN \\"EntityAnalysisModelActivationRule\\" r ON r.\\"EntityAnalysisModelId\\" = m.\\"Id\\" WHERE coalesce(m.\\"Deleted\\", 0) = 0 GROUP BY m.\\"Name\\" ORDER BY 2 DESC", "label": "scripted"}',
        E '1 row(s), 2 column(s). data_pointer: "tbl_6ea4df7387cf46d58c8ee901ba9ad426". Columns: Name, Rules. First 1: Name=Detailed Account Financial Transactions, Rules=19. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 37, v_base + interval '0.394 seconds', v_run_162);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.319 seconds', NULL, NULL, NULL, NULL, v_run_162);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.355 seconds', NULL, NULL, NULL, NULL, v_run_162);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.392 seconds', NULL, NULL, NULL, NULL, v_run_162);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.443 seconds', NULL, NULL, NULL, NULL, v_run_162);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.501 seconds', v_run_162);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"List the models","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Count the activation rules each has","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.335 seconds', 0, NULL, NULL, v_run_162, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":452}', v_base + interval '0.352 seconds', 0, NULL, NULL,
        v_run_162, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'models.inspect-risk.r1', v_conversation, E 'models', 3, E 'rag-117683:43c9b917d739', E 'GA-013',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_100
integer;
    v_run_165
integer;
    v_message_1038
integer;
    v_message_1039
integer;
    v_message_1040
integer;
    v_message_1041
integer;
    v_message_1042
integer;
    v_message_1043
integer;
    v_message_1044
integer;
    v_message_1045
integer;
    v_message_1046
integer;
    v_message_1047
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'process.platform-health-review.completed.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = 'ae496be2-0abb-555c-a3ed-94de85f9ae9b') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Platform health review: OK, process ended', NULL, NULL, v_tenant, 'ae496be2-0abb-555c-a3ed-94de85f9ae9b',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        4, E 'general', NULL, 0, 0, 1, NULL, v_base + interval '0.175 seconds', v_conversation, v_tenant,
        E 'Administrator') RETURNING "Id"
INTO v_routing_100;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0,
        E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        E 'VERDICT: OK\nNothing has been raised against case creation, so the process can end without a review. Evidence: 1 row(s), 1 column(s). Columns: CaseCreationWarnings. First 1: CaseCreationWarnings=0.',
        2, 73, v_base + interval '0.188 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.192 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_100, NULL,
        NULL) RETURNING "Id"
INTO v_run_165;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1,
        E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        v_base + interval '0.028 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1038;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.207 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1039;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.226 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1040;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.237 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the case creation warnings","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Give one verdict line and a short summary","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1041;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.246 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the case creation warnings -> answered by you. Check: The result comes back\n2. [ ] Give one verdict line and a short summary -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1042;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.250 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1043;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.255 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT count(*) AS "CaseCreationWarnings" FROM "CaseCreationWarning"\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1044;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.257 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1045;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.285 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT count(*) AS "CaseCreationWarnings" FROM "CaseCreationWarning", label: scripted\nReturned: 1 row(s), 1 column(s). data_pointer: "tbl_4213bb7ea3484dcf9c4426e3b6265dc0". Columns: CaseCreationWarnings. First 1: CaseCreationWarnings=0. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1046;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'VERDICT: OK\nNothing has been raised against case creation, so the process can end without a review. Evidence: 1 row(s), 1 column(s). Columns: CaseCreationWarnings. First 1: CaseCreationWarnings=0.',
        v_base + interval '0.293 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_165) RETURNING "Id"
INTO v_message_1047;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Read the case creation warnings", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Give one verdict line and a short summary", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the case creation warnings -> answered by you. Check: The result comes back\n2. [ ] Give one verdict line and a short summary -> answered by you. Check: The result comes back',
        1, 10, v_base + interval '0.223 seconds', v_run_165);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT count(*) AS \\"CaseCreationWarnings\\" FROM \\"CaseCreationWarning\\""}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 3, v_base + interval '0.250 seconds', v_run_165);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT count(*) AS \\"CaseCreationWarnings\\" FROM \\"CaseCreationWarning\\"", "label": "scripted"}',
        E '1 row(s), 1 column(s). data_pointer: "tbl_4213bb7ea3484dcf9c4426e3b6265dc0". Columns: CaseCreationWarnings. First 1: CaseCreationWarnings=0. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 18, v_base + interval '0.257 seconds', v_run_165);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.215 seconds', NULL, NULL, NULL, NULL, v_run_165);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.247 seconds', NULL, NULL, NULL, NULL, v_run_165);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.256 seconds', NULL, NULL, NULL, NULL, v_run_165);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.286 seconds', NULL, NULL, NULL, NULL, v_run_165);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.297 seconds', v_run_165);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the case creation warnings","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Give one verdict line and a short summary","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.226 seconds', 0, NULL, NULL, v_run_165, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":784}', v_base + interval '0.241 seconds', 0, NULL, NULL,
        v_run_165, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'process.platform-health-review.completed.r1', v_conversation, E 'processes', 3,
        E 'rag-117683:43c9b917d739', E 'GA-025',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_99
integer;
    v_run_164
integer;
    v_message_1028
integer;
    v_message_1029
integer;
    v_message_1030
integer;
    v_message_1031
integer;
    v_message_1032
integer;
    v_message_1033
integer;
    v_message_1034
integer;
    v_message_1035
integer;
    v_message_1036
integer;
    v_message_1037
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'process.platform-health-review.waiting.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '8970883c-a543-58f1-acc0-052ffe038972') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Platform health review: degraded, waiting for a person', NULL, NULL, v_tenant,
        '8970883c-a543-58f1-acc0-052ffe038972', E 'Administrator', v_base, v_base + interval '0 seconds',
        E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        4, E 'general', NULL, 0, 0, 1, NULL, v_base + interval '0.249 seconds', v_conversation, v_tenant,
        E 'Administrator') RETURNING "Id"
INTO v_routing_99;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0,
        E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        E 'VERDICT: DEGRADED\nThe warnings the archiver has raised are not clear, so a person should look at them before this is closed. Evidence: 1 row(s), 1 column(s). Columns: ArchiverWarnings. First 1: ArchiverWarnings=0.',
        2, 109, v_base + interval '0.256 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.262 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_99, NULL,
        NULL) RETURNING "Id"
INTO v_run_164;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1,
        E 'You are running as the step of a business process, acting as the platform-ops agent. Answer once and concisely; nobody can reply to you.\n\nReview the health of the platform now: the engine and its backlog, the database, the cache, the logs and the containers. Reply with one first line of exactly VERDICT: OK, VERDICT: DEGRADED or VERDICT: CRITICAL, then a short summary with the evidence.',
        v_base + interval '0.097 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1028;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.274 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1029;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.285 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1030;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.300 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the warnings the engine and archiver have raised","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Give one verdict line and a short summary","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1031;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.307 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the warnings the engine and archiver have raised -> answered by you. Check: The result comes back\n2. [ ] Give one verdict line and a short summary -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1032;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.323 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1033;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.348 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT count(*) AS "ArchiverWarnings" FROM "ArchiverWarning"\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1034;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.350 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1035;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.384 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT count(*) AS "ArchiverWarnings" FROM "ArchiverWarning", label: scripted\nReturned: 1 row(s), 1 column(s). data_pointer: "tbl_255dbfdadd5b46b085fd97811578fd9b". Columns: ArchiverWarnings. First 1: ArchiverWarnings=0. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1036;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'VERDICT: DEGRADED\nThe warnings the archiver has raised are not clear, so a person should look at them before this is closed. Evidence: 1 row(s), 1 column(s). Columns: ArchiverWarnings. First 1: ArchiverWarnings=0.',
        v_base + interval '0.397 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_164) RETURNING "Id"
INTO v_message_1037;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Read the warnings the engine and archiver have raised", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Give one verdict line and a short summary", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Read the warnings the engine and archiver have raised -> answered by you. Check: The result comes back\n2. [ ] Give one verdict line and a short summary -> answered by you. Check: The result comes back',
        1, 13, v_base + interval '0.285 seconds', v_run_164);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery', E '{"sql": "SELECT count(*) AS \\"ArchiverWarnings\\" FROM \\"ArchiverWarning\\""}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 22, v_base + interval '0.323 seconds', v_run_164);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT count(*) AS \\"ArchiverWarnings\\" FROM \\"ArchiverWarning\\"", "label": "scripted"}',
        E '1 row(s), 1 column(s). data_pointer: "tbl_255dbfdadd5b46b085fd97811578fd9b". Columns: ArchiverWarnings. First 1: ArchiverWarnings=0. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 31, v_base + interval '0.350 seconds', v_run_164);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.280 seconds', NULL, NULL, NULL, NULL, v_run_164);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.317 seconds', NULL, NULL, NULL, NULL, v_run_164);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.348 seconds', NULL, NULL, NULL, NULL, v_run_164);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.386 seconds', NULL, NULL, NULL, NULL, v_run_164);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.400 seconds', v_run_164);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Read the warnings the engine and archiver have raised","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Give one verdict line and a short summary","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.292 seconds', 0, NULL, NULL, v_run_164, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":806}', v_base + interval '0.307 seconds', 0, NULL, NULL,
        v_run_164, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'process.platform-health-review.waiting.r1', v_conversation, E 'processes', 3,
        E 'rag-117683:43c9b917d739', E 'GA-024',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_101
integer;
    v_run_166
integer;
    v_message_1048
integer;
    v_message_1049
integer;
    v_message_1050
integer;
    v_message_1051
integer;
    v_message_1052
integer;
    v_message_1053
integer;
    v_message_1054
integer;
    v_message_1055
integer;
    v_message_1056
integer;
    v_message_1057
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'sanctions.lists.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '6957f456-3807-5207-a32e-2384dd44767a') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Which sanctions lists do we screen against', NULL, NULL, v_tenant, '6957f456-3807-5207-a32e-2384dd44767a',
        E 'Administrator', v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Which sanctions lists do we screen against and how many entries does each have?', 4, E 'general', NULL, 0, 0,
        1, NULL, v_base + interval '0.256 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_101;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Which sanctions lists do we screen against and how many entries does each have?',
        E 'The loaded sources and their entry counts: 4 row(s), 2 column(s). Columns: Name, Entries. First 3: Name=SDN, Entries=41 | Name=BOE, Entries=40 | Name=EU, Entries=40. A model screens against the lists its sanction rules name; a source with no entries has not imported yet.',
        2, 102, v_base + interval '0.270 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.273 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_101, NULL,
        NULL) RETURNING "Id"
INTO v_run_166;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Which sanctions lists do we screen against and how many entries does each have?',
        v_base + interval '0.061 seconds', 1, NULL, NULL, NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1048;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.282 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1049;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.301 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1050;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.311 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the entries per source","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1051;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.317 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the entries per source -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1052;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.325 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1053;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.332 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT s."Name", count(e."Id") AS "Entries" FROM "SanctionEntrySource" s LEFT JOIN "SanctionEntry" e ON e."SanctionEntrySourceId" = s."Id" AND...\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1054;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.335 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1055;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.391 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT s."Name", count(e."Id") AS "Entries" FROM "SanctionEntrySource" s LEFT JOIN "SanctionEntry" e ON e."SanctionEntrySourceId" = s."Id" AND..., label: scripted\nReturned: 4 row(s), 2 column(s). data_pointer: "tbl_c4c5252d83a24b8c94deb3eda7c7264b". Columns: Name, Entries. First 3: Name=SDN, Entries=41 | Name=BOE, Entries=40 | Name=EU, Entries=40. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1056;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'The loaded sources and their entry counts: 4 row(s), 2 column(s). Columns: Name, Entries. First 3: Name=SDN, Entries=41 | Name=BOE, Entries=40 | Name=EU, Entries=40. A model screens against the lists its sanction rules name; a source with no entries has not imported yet.',
        v_base + interval '0.401 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_166) RETURNING "Id"
INTO v_message_1057;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Count the entries per source", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the entries per source -> answered by you. Check: The result comes back',
        1, 10, v_base + interval '0.299 seconds', v_run_166);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT s.\\"Name\\", count(e.\\"Id\\") AS \\"Entries\\" FROM \\"SanctionEntrySource\\" s LEFT JOIN \\"SanctionEntry\\" e ON e.\\"SanctionEntrySourceId\\" = s.\\"Id\\" AND coalesce(e.\\"Deleted\\", 0) = 0 GROUP BY s.\\"Name\\" ORDER BY 2 DESC"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 6, v_base + interval '0.324 seconds', v_run_166);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT s.\\"Name\\", count(e.\\"Id\\") AS \\"Entries\\" FROM \\"SanctionEntrySource\\" s LEFT JOIN \\"SanctionEntry\\" e ON e.\\"SanctionEntrySourceId\\" = s.\\"Id\\" AND coalesce(e.\\"Deleted\\", 0) = 0 GROUP BY s.\\"Name\\" ORDER BY 2 DESC", "label": "scripted"}',
        E '4 row(s), 2 column(s). data_pointer: "tbl_c4c5252d83a24b8c94deb3eda7c7264b". Columns: Name, Entries. First 3: Name=SDN, Entries=41 | Name=BOE, Entries=40 | Name=EU, Entries=40. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 50, v_base + interval '0.335 seconds', v_run_166);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.292 seconds', NULL, NULL, NULL, NULL, v_run_166);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.321 seconds', NULL, NULL, NULL, NULL, v_run_166);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.333 seconds', NULL, NULL, NULL, NULL, v_run_166);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.391 seconds', NULL, NULL, NULL, NULL, v_run_166);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.404 seconds', v_run_166);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the entries per source","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.304 seconds', 0, NULL, NULL, v_run_166, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":423}', v_base + interval '0.319 seconds', 0, NULL, NULL,
        v_run_166, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'sanctions.lists.r1', v_conversation, E 'sanctions', 3, E 'rag-117683:43c9b917d739', E 'GA-026',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '125 seconds';
    v_conversation
integer;
    v_routing_105
integer;
    v_run_170
integer;
    v_message_1090
integer;
    v_message_1091
integer;
    v_message_1092
integer;
    v_message_1093
integer;
    v_message_1094
integer;
    v_message_1095
integer;
    v_message_1096
integer;
    v_message_1097
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'settings.read.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = '654b1c7a-5066-5d86-af3b-23b19457f8d9') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'What is the drift mode set to', NULL, NULL, v_tenant, '654b1c7a-5066-5d86-af3b-23b19457f8d9',
        E 'Administrator', v_base, v_base + interval '5 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'What is the drift mode set to and who changed it last?', 4, E 'general', NULL, 0, 0, 1, NULL,
        v_base + interval '0.269 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_105;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'What is the drift mode set to and who changed it last?',
        E 'I cannot read the current value of a setting: no tool and no table I may query holds it. The documentation says: No matching Bites found. Open Administration, Ask Jooby settings to see the value and its history.',
        2, 5396, v_base + interval '0.283 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.285 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_105, NULL,
        NULL) RETURNING "Id"
INTO v_run_170;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'What is the drift mode set to and who changed it last?', v_base + interval '0.090 seconds', 1, NULL, NULL,
        NULL, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1090;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.290 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1091;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.304 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1092;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 1 steps done', v_base + interval '0.312 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Look for a way to read the setting","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1093;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.319 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Look for a way to read the setting -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1094;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Grazing the Pasture for "AskJoobyDriftMode setting default Observe Steer Enforce"...',
        v_base + interval '0.331 seconds', 2, NULL, NULL, 6, NULL, NULL, v_conversation, NULL) RETURNING "Id"
INTO v_message_1095;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Grazed the Pasture for "AskJoobyDriftMode setting default Observe Steer Enforce" -- no Bites found.',
        v_base + interval '5.691 seconds', 2, NULL, NULL, 6, NULL,
        E 'Passed: query: AskJoobyDriftMode setting default Observe Steer Enforce\nReturned: No matching Bites found.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1096;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'I cannot read the current value of a setting: no tool and no table I may query holds it. The documentation says: No matching Bites found. Open Administration, Ask Jooby settings to see the value and its history.',
        v_base + interval '5.702 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_170) RETURNING "Id"
INTO v_message_1097;
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Look for a way to read the setting", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Look for a way to read the setting -> answered by you. Check: The result comes back',
        1, 7, v_base + interval '0.303 seconds', v_run_170);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'SearchRag', E '{"query": "AskJoobyDriftMode setting default Observe Steer Enforce"}',
        E 'No matching Bites found.', 1, 5347, v_base + interval '0.328 seconds', v_run_170);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.297 seconds', NULL, NULL, NULL, NULL, v_run_170);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.321 seconds', NULL, NULL, NULL, NULL, v_run_170);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '5.691 seconds', NULL, NULL, NULL, NULL, v_run_170);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '5.739 seconds', v_run_170);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Look for a way to read the setting","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.306 seconds', 0, NULL, NULL, v_run_170, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":404}', v_base + interval '0.317 seconds', 0, NULL, NULL,
        v_run_170, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'settings.read.r1', v_conversation, E 'settings', 3, E 'rag-117683:43c9b917d739', E 'GA-043',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

DO
$seed$
DECLARE
v_tenant integer := pg_temp.seed_tenant();
    v_now
timestamp := date_trunc('second', now() at time zone 'utc');
    v_base
timestamp := date_trunc('second', now() at time zone 'utc') - interval '120 seconds';
    v_conversation
integer;
    v_routing_102
integer;
    v_run_167
integer;
    v_message_1058
integer;
    v_message_1059
integer;
    v_message_1060
integer;
    v_message_1061
integer;
    v_message_1062
integer;
    v_message_1063
integer;
    v_message_1064
integer;
    v_message_1065
integer;
    v_message_1066
integer;
    v_message_1067
integer;
    v_message_1068
integer;
    v_message_1069
integer;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedAskJoobyConversations') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" WHERE "TenantRegistryId" = v_tenant AND "SeedKey" = E'visualisation.build-chart.r1') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyConversation" WHERE "Guid" = 'a3b7b7ff-1cab-53ae-a0f2-47ff76b5f00d') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyConversation" ("Title", "DeletedDate", "DeletedUser", "TenantRegistryId", "Guid", "CreatedUser",
                                    "CreatedDate", "UpdatedDate", "UpdatedUser", "Deleted", "Version")
VALUES (E 'Chart the cases by status', NULL, NULL, v_tenant, 'a3b7b7ff-1cab-53ae-a0f2-47ff76b5f00d', E 'Administrator',
        v_base, v_base + interval '0 seconds', E 'Administrator', 0, 1) RETURNING "Id"
INTO v_conversation;
INSERT INTO "AskJoobyRouting" ("Task", "Stage", "AgentType", "Score", "EmbeddingRequests", "EmbeddingValues",
                               "DurationMs", "Error", "CreatedDate", "AskJoobyConversationId", "TenantRegistryId",
                               "CreatedUser")
VALUES (E 'Chart the number of cases by status.', 4, E 'general', NULL, 0, 0, 1, NULL,
        v_base + interval '0.142 seconds', v_conversation, v_tenant, E 'Administrator') RETURNING "Id"
INTO v_routing_102;
INSERT INTO "AskJoobyRun" ("ParentAskJoobyRunId", "AgentType", "Depth", "Task", "Result", "StatusId", "DurationMs",
                           "CreatedDate", "StopReasonId", "SettingsStamp", "LastActivityDate", "StopRequestedDate",
                           "StopRequestedUser", "HealthFlags", "PlanAlignmentId", "PlanStepNumber", "ResumePlanJson",
                           "ResumeDigest", "HealthLevelId", "HealthEffortId", "PeakHealthLevelId", "PeakHealthEffortId",
                           "AskJoobyConversationId", "TenantRegistryId", "CreatedUser", "AskJoobyRoutingId",
                           "ResumeFromRunId", "ProcessInstanceId")
VALUES (NULL, E 'general', 0, E 'Chart the number of cases by status.',
        E 'I counted the cases per closed status and drew them as columns. The rows behind the chart: Drew a column chart of 6 row(s) from "Status" against Cases. It is attached to this turn''s reply to the person, whichever agent drew it -- a chart drawn inside a spawned Joobrik reaches them exactly the same way, so if one reports back that it has already drawn something, do not draw it again. Describe what it shows in words; do not try to reproduce it.',
        2, 316, v_base + interval '0.144 seconds', 1, E '6881bae9cf716ef6', v_base + interval '0.145 seconds', NULL,
        NULL, 0, NULL, NULL, NULL, NULL, 1, 1, 1, 1, v_conversation, v_tenant, E 'Administrator', v_routing_102, NULL,
        NULL) RETURNING "Id"
INTO v_run_167;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (1, E 'Chart the number of cases by status.', v_base + interval '0.020 seconds', 1, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1058;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Passing the yoke to general...', v_base + interval '0.162 seconds', 6, NULL, NULL, NULL, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1059;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling WritePlan...', v_base + interval '0.188 seconds', 2, NULL, NULL, 19, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1060;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Plan: 0 of 2 steps done', v_base + interval '0.196 seconds', 9, NULL, NULL, NULL, NULL,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the cases per status","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Draw the counts as a chart","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1061;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called WritePlan.', v_base + interval '0.207 seconds', 2, NULL, NULL, 19, NULL,
        E 'Passed: steps: System.Collections.Generic.List`1[System.Collections.Generic.Dictionary`2[System.String,System.Object]]\nReturned: Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the cases per status -> answered by you. Check: The result comes back\n2. [ ] Draw the counts as a chart -> answered by you. Check: The result comes back',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1062;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validating an SQL query...', v_base + interval '0.215 seconds', 2, NULL, NULL, 59, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1063;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Validated an SQL query.', v_base + interval '0.228 seconds', 2, NULL, NULL, 59, NULL,
        E 'Passed: sql: SELECT "ClosedStatusId" AS "Status", count(*) AS "Cases" FROM "Case" GROUP BY "ClosedStatusId" ORDER BY 1\nReturned: Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1064;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Running an SQL query...', v_base + interval '0.238 seconds', 2, NULL, NULL, 24, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1065;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Ran an SQL query.', v_base + interval '0.365 seconds', 2, NULL, NULL, 24, NULL,
        E 'Passed: sql: SELECT "ClosedStatusId" AS "Status", count(*) AS "Cases" FROM "Case" GROUP BY "ClosedStatusId" ORDER BY 1, label: scripted\nReturned: 6 row(s), 2 column(s). data_pointer: "tbl_7483f1accc9441f18a7158bc0af1f112". Columns: Status, Cases. First 3: Status=0, Cases=928 | Status=1, Cases=2 | Status=2, Cases=2. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1066;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Calling RenderChart...', v_base + interval '0.377 seconds', 2, NULL, NULL, 16, NULL, NULL,
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1067;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "AskJoobyRunId", "IsCompact",
                               "IconId", "IsNudge", "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId")
VALUES (NULL, E 'Called RenderChart.', v_base + interval '0.483 seconds', 2, NULL, NULL, 16, NULL,
        E 'Passed: dataPointer: tbl_7483f1accc9441f18a7158bc0af1f112, chartType: column, categoryColumn: Status, valueColumns: Cases, title: Cases by closed status\nReturned: Drew a column chart of 6 row(s) from "Status" against Cases. It is attached to this turn''s reply to the person, whichever agent drew it -- a chart drawn inside a spawned Joobrik reaches them exactly the same way, so if one reports back that it has already drawn something, do not draw it again. Describe what it shows in words; do not try to reproduce it.',
        v_conversation, NULL) RETURNING "Id"
INTO v_message_1068;
INSERT INTO "AskJoobyMessage" ("RoleId", "Content", "CreatedDate", "EntryTypeId", "IsCompact", "IconId", "IsNudge",
                               "Detail", "AskJoobyConversationId", "CompactedToAskJoobyMessageId", "AskJoobyRunId")
VALUES (2,
        E 'I counted the cases per closed status and drew them as columns. The rows behind the chart: Drew a column chart of 6 row(s) from "Status" against Cases. It is attached to this turn''s reply to the person, whichever agent drew it -- a chart drawn inside a spawned Joobrik reaches them exactly the same way, so if one reports back that it has already drawn something, do not draw it again. Describe what it shows in words; do not try to reproduce it.',
        v_base + interval '0.515 seconds', 1, NULL, NULL, NULL, NULL, v_conversation, NULL, v_run_167) RETURNING "Id"
INTO v_message_1069;
INSERT INTO "AskJoobyFile" ("Object", "Name", "ContentType", "Extension", "Size", "CreatedDate", "DeletedDate",
                            "DeletedUser", "Deleted", "AskJoobyConversationId", "CreatedUser", "AskJoobyMessageId")
VALUES (decode(
                'PHN2ZyB4bWxucz0iaHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmciIGNsYXNzPSJqYy0yOTIyZDE4NiIgdmlld0JveD0iMCAwIDc2MCA0MjAiIHByZXNlcnZlQXNwZWN0UmF0aW89InhNaWRZTWlkIG1lZXQiIGRhdGEtdGhlbWU9ImxpZ2h0IiByb2xlPSJpbWciIGFyaWEtbGFiZWxsZWRieT0iamMtMjkyMmQxODYtdCBqYy0yOTIyZDE4Ni1kIj48dGl0bGUgaWQ9ImpjLTI5MjJkMTg2LXQiPkNhc2VzIGJ5IGNsb3NlZCBzdGF0dXM8L3RpdGxlPjxkZXNjIGlkPSJqYy0yOTIyZDE4Ni1kIj5CYXIgY2hhcnQgd2l0aCAxIHNlcmllczogQ2FzZXMuIDYgY2F0ZWdvcmllcywgdmVydGljYWwgYmFycy4gVmFsdWVzIHJhbmdlIGZyb20gMCB0byAyMjIyLjwvZGVzYz48c3R5bGU+LmpjLTI5MjJkMTg2e2Rpc3BsYXk6YmxvY2s7d2lkdGg6MTAwJTtoZWlnaHQ6YXV0bzttYXgtd2lkdGg6MTAwJTtkaXJlY3Rpb246bHRyO2NvbG9yLXNjaGVtZTpsaWdodDstLWpjLXN1cmZhY2U6I2ZjZmNmYjstLWpjLXRleHQ6IzBiMGIwYjstLWpjLXRleHQyOiM1MjUxNGU7LS1qYy1tdXRlZDojNjY2NTVmOy0tamMtZ3JpZDojZThlN2UzOy0tamMtYXhpczojYjNiMmFiOy0tamMtdGlwOiNmZmZmZmY7LS1qYy1jMDojMmE3OGQ2Oy0tamMtY3QwOiMwYjBiMGI7LS1qYy1jMTojZWI2ODM0Oy0tamMtY3QxOiMwYjBiMGI7LS1qYy1jMjojMWJhZjdhOy0tamMtY3QyOiMwYjBiMGI7LS1qYy1jMzojZWRhMTAwOy0tamMtY3QzOiMwYjBiMGI7LS1qYy1jNDojZTg3YmE0Oy0tamMtY3Q0OiMwYjBiMGI7LS1qYy1jNTojMDA4MzAwOy0tamMtY3Q1OiNmY2ZjZmI7LS1qYy1jNjojNGEzYWE3Oy0tamMtY3Q2OiNmY2ZjZmI7LS1qYy1jNzojZTM0OTQ4Oy0tamMtY3Q3OiMwYjBiMGI7LS1qYy1xMDojY2RlMmZiOy0tamMtcXQwOiMwYjBiMGI7LS1qYy1xMTojOWVjNWY0Oy0tamMtcXQxOiMwYjBiMGI7LS1qYy1xMjojODZiNmVmOy0tamMtcXQyOiMwYjBiMGI7LS1qYy1xMzojNmRhN2VjOy0tamMtcXQzOiMwYjBiMGI7LS1qYy1xNDojMzk4N2U1Oy0tamMtcXQ0OiMwYjBiMGI7LS1qYy1xNTojMmE3OGQ2Oy0tamMtcXQ1OiMwYjBiMGI7LS1qYy1xNjojMWM1Y2FiOy0tamMtcXQ2OiNmY2ZjZmI7LS1qYy1xNzojMTg0Zjk1Oy0tamMtcXQ3OiNmY2ZjZmI7LS1qYy1xODojMGQzNjZiOy0tamMtcXQ4OiNmY2ZjZmI7LS1qYy1kMDojMWM1Y2FiOy0tamMtZHQwOiNmY2ZjZmI7LS1qYy1kMTojNDY3OWI4Oy0tamMtZHQxOiMwYjBiMGI7LS1qYy1kMjojNzE5N2M1Oy0tamMtZHQyOiMwYjBiMGI7LS1qYy1kMzojOWJiNGQyOy0tamMtZHQzOiMwYjBiMGI7LS1qYy1kNDojYzZkMmRmOy0tamMtZHQ0OiMwYjBiMGI7LS1qYy1kNTojZjBlZmVjOy0tamMtZHQ1OiMwYjBiMGI7LS1qYy1kNjojZTdjYmM4Oy0tamMtZHQ2OiMwYjBiMGI7LS1qYy1kNzojZGVhN2E0Oy0tamMtZHQ3OiMwYjBiMGI7LS1qYy1kODojZDQ4MjgxOy0tamMtZHQ4OiMwYjBiMGI7LS1qYy1kOTojY2I1ZTVkOy0tamMtZHQ5OiMwYjBiMGI7LS1qYy1kMTA6I2MyM2EzOTstLWpjLWR0MTA6I2ZjZmNmYjtmb250LWZhbWlseTpzeXN0ZW0tdWksLWFwcGxlLXN5c3RlbSwnU2Vnb2UgVUknLFJvYm90bywnSGVsdmV0aWNhIE5ldWUnLEFyaWFsLCdOb3RvIFNhbnMnLCdOb3RvIFNhbnMgQXJhYmljJywnTm90byBOYXN0YWxpcSBVcmR1JywnTm90byBTYW5zIERldmFuYWdhcmknLCdOb3RvIFNhbnMgR2VvcmdpYW4nLHNhbnMtc2VyaWY7Zm9udC1zaXplOjEycHh9QG1lZGlhIChwcmVmZXJzLWNvbG9yLXNjaGVtZTpkYXJrKXs6cm9vdDpub3QoW2RhdGEtdGhlbWU9ImxpZ2h0Il0pIC5qYy0yOTIyZDE4Njpub3QoW2RhdGEtdGhlbWU9ImxpZ2h0Il0pLC5qYy0yOTIyZDE4Njpyb290Om5vdChbZGF0YS10aGVtZT0ibGlnaHQiXSl7Y29sb3Itc2NoZW1lOmRhcms7LS1qYy1zdXJmYWNlOiMxYTFhMTk7LS1qYy10ZXh0OiNmZmZmZmY7LS1qYy10ZXh0MjojYzNjMmI3Oy0tamMtbXV0ZWQ6I2EzYTI5NzstLWpjLWdyaWQ6IzJlMmUyYzstLWpjLWF4aXM6IzU3NTY0ZjstLWpjLXRpcDojMmEyYTI4Oy0tamMtYzA6IzM5ODdlNTstLWpjLWN0MDojMWExYTE5Oy0tamMtYzE6I2Q5NTkyNjstLWpjLWN0MTojMWExYTE5Oy0tamMtYzI6IzE5OWU3MDstLWpjLWN0MjojMWExYTE5Oy0tamMtYzM6I2M5ODUwMDstLWpjLWN0MzojMWExYTE5Oy0tamMtYzQ6I2Q1NTE4MTstLWpjLWN0NDojMWExYTE5Oy0tamMtYzU6IzAwODMwMDstLWpjLWN0NTojZmZmZmZmOy0tamMtYzY6IzkwODVlOTstLWpjLWN0NjojMWExYTE5Oy0tamMtYzc6I2U2Njc2NzstLWpjLWN0NzojMWExYTE5Oy0tamMtcTA6IzBkMzY2YjstLWpjLXF0MDojZmZmZmZmOy0tamMtcTE6IzE4NGY5NTstLWpjLXF0MTojZmZmZmZmOy0tamMtcTI6IzFjNWNhYjstLWpjLXF0MjojZmZmZmZmOy0tamMtcTM6IzJhNzhkNjstLWpjLXF0MzojZmZmZmZmOy0tamMtcTQ6IzM5ODdlNTstLWpjLXF0NDojMWExYTE5Oy0tamMtcTU6IzZkYTdlYzstLWpjLXF0NTojMWExYTE5Oy0tamMtcTY6Izg2YjZlZjstLWpjLXF0NjojMWExYTE5Oy0tamMtcTc6IzllYzVmNDstLWpjLXF0NzojMWExYTE5Oy0tamMtcTg6I2NkZTJmYjstLWpjLXF0ODojMWExYTE5Oy0tamMtZDA6IzM5ODdlNTstLWpjLWR0MDojMWExYTE5Oy0tamMtZDE6IzM5NzdjMjstLWpjLWR0MTojZmZmZmZmOy0tamMtZDI6IzM5Njc5ZjstLWpjLWR0MjojZmZmZmZmOy0tamMtZDM6IzM4NTg3YjstLWpjLWR0MzojZmZmZmZmOy0tamMtZDQ6IzM4NDg1ODstLWpjLWR0NDojZmZmZmZmOy0tamMtZDU6IzM4MzgzNTstLWpjLWR0NTojZmZmZmZmOy0tamMtZDY6IzViNDEzZjstLWpjLWR0NjojZmZmZmZmOy0tamMtZDc6IzdlNGI0OTstLWpjLWR0NzojZmZmZmZmOy0tamMtZDg6I2EwNTQ1MzstLWpjLWR0ODojZmZmZmZmOy0tamMtZDk6I2MzNWU1ZDstLWpjLWR0OTojMWExYTE5Oy0tamMtZDEwOiNlNjY3Njc7LS1qYy1kdDEwOiMxYTFhMTk7fX06cm9vdFtkYXRhLXRoZW1lPSJkYXJrIl0gLmpjLTI5MjJkMTg2Om5vdChbZGF0YS10aGVtZT0ibGlnaHQiXSksLmpjLTI5MjJkMTg2W2RhdGEtdGhlbWU9ImRhcmsiXXtjb2xvci1zY2hlbWU6ZGFyazstLWpjLXN1cmZhY2U6IzFhMWExOTstLWpjLXRleHQ6I2ZmZmZmZjstLWpjLXRleHQyOiNjM2MyYjc7LS1qYy1tdXRlZDojYTNhMjk3Oy0tamMtZ3JpZDojMmUyZTJjOy0tamMtYXhpczojNTc1NjRmOy0tamMtdGlwOiMyYTJhMjg7LS1qYy1jMDojMzk4N2U1Oy0tamMtY3QwOiMxYTFhMTk7LS1qYy1jMTojZDk1OTI2Oy0tamMtY3QxOiMxYTFhMTk7LS1qYy1jMjojMTk5ZTcwOy0tamMtY3QyOiMxYTFhMTk7LS1qYy1jMzojYzk4NTAwOy0tamMtY3QzOiMxYTFhMTk7LS1qYy1jNDojZDU1MTgxOy0tamMtY3Q0OiMxYTFhMTk7LS1qYy1jNTojMDA4MzAwOy0tamMtY3Q1OiNmZmZmZmY7LS1qYy1jNjojOTA4NWU5Oy0tamMtY3Q2OiMxYTFhMTk7LS1qYy1jNzojZTY2NzY3Oy0tamMtY3Q3OiMxYTFhMTk7LS1qYy1xMDojMGQzNjZiOy0tamMtcXQwOiNmZmZmZmY7LS1qYy1xMTojMTg0Zjk1Oy0tamMtcXQxOiNmZmZmZmY7LS1qYy1xMjojMWM1Y2FiOy0tamMtcXQyOiNmZmZmZmY7LS1qYy1xMzojMmE3OGQ2Oy0tamMtcXQzOiNmZmZmZmY7LS1qYy1xNDojMzk4N2U1Oy0tamMtcXQ0OiMxYTFhMTk7LS1qYy1xNTojNmRhN2VjOy0tamMtcXQ1OiMxYTFhMTk7LS1qYy1xNjojODZiNmVmOy0tamMtcXQ2OiMxYTFhMTk7LS1qYy1xNzojOWVjNWY0Oy0tamMtcXQ3OiMxYTFhMTk7LS1qYy1xODojY2RlMmZiOy0tamMtcXQ4OiMxYTFhMTk7LS1qYy1kMDojMzk4N2U1Oy0tamMtZHQwOiMxYTFhMTk7LS1qYy1kMTojMzk3N2MyOy0tamMtZHQxOiNmZmZmZmY7LS1qYy1kMjojMzk2NzlmOy0tamMtZHQyOiNmZmZmZmY7LS1qYy1kMzojMzg1ODdiOy0tamMtZHQzOiNmZmZmZmY7LS1qYy1kNDojMzg0ODU4Oy0tamMtZHQ0OiNmZmZmZmY7LS1qYy1kNTojMzgzODM1Oy0tamMtZHQ1OiNmZmZmZmY7LS1qYy1kNjojNWI0MTNmOy0tamMtZHQ2OiNmZmZmZmY7LS1qYy1kNzojN2U0YjQ5Oy0tamMtZHQ3OiNmZmZmZmY7LS1qYy1kODojYTA1NDUzOy0tamMtZHQ4OiNmZmZmZmY7LS1qYy1kOTojYzM1ZTVkOy0tamMtZHQ5OiMxYTFhMTk7LS1qYy1kMTA6I2U2Njc2NzstLWpjLWR0MTA6IzFhMWExOTt9LmpjLTI5MjJkMTg2IHRleHR7ZmlsbDp2YXIoLS1qYy10ZXh0KTtmb250LXNpemU6MTJweH0uamMtMjkyMmQxODYgLmJne2ZpbGw6dmFyKC0tamMtc3VyZmFjZSl9LmpjLTI5MjJkMTg2IC50dGx7Zm9udC1zaXplOjE2cHg7Zm9udC13ZWlnaHQ6NjAwfS5qYy0yOTIyZDE4NiAuc3Vie2ZpbGw6dmFyKC0tamMtdGV4dDIpfS5qYy0yOTIyZDE4NiAudGt7ZmlsbDp2YXIoLS1qYy1tdXRlZCk7Zm9udC1zaXplOjExcHh9LmpjLTI5MjJkMTg2IC5hdHtmaWxsOnZhcigtLWpjLXRleHQyKTtmb250LXdlaWdodDo1MDB9LmpjLTI5MjJkMTg2IC5nbHtzdHJva2U6dmFyKC0tamMtZ3JpZCk7c3Ryb2tlLXdpZHRoOjE7ZmlsbDpub25lfS5qYy0yOTIyZDE4NiAuYXh7c3Ryb2tlOnZhcigtLWpjLWF4aXMpO3N0cm9rZS13aWR0aDoxO2ZpbGw6bm9uZX0uamMtMjkyMmQxODYgLnJlZntzdHJva2U6dmFyKC0tamMtbXV0ZWQpO3N0cm9rZS13aWR0aDoxLjU7c3Ryb2tlLWRhc2hhcnJheTo1IDQ7ZmlsbDpub25lfS5qYy0yOTIyZDE4NiAucmVmLnMwLC5qYy0yOTIyZDE4NiAucmVmLnMxLC5qYy0yOTIyZDE4NiAucmVmLnMyLC5qYy0yOTIyZDE4NiAucmVmLnMzLC5qYy0yOTIyZDE4NiAucmVmLnM0LC5qYy0yOTIyZDE4NiAucmVmLnM1LC5qYy0yOTIyZDE4NiAucmVmLnM2LC5qYy0yOTIyZDE4NiAucmVmLnM3e3N0cm9rZTp2YXIoLS1zYyl9LmpjLTI5MjJkMTg2IC5iYW5ke2ZpbGw6dmFyKC0tamMtbXV0ZWQpO2ZpbGwtb3BhY2l0eTouMTI7c3Ryb2tlOm5vbmV9LmpjLTI5MjJkMTg2IC5hbmR7ZmlsbDp2YXIoLS1qYy10ZXh0KTtzdHJva2U6dmFyKC0tamMtc3VyZmFjZSk7c3Ryb2tlLXdpZHRoOjEuNX0uamMtMjkyMmQxODYgLmFudHtmb250LXNpemU6MTFweDtwYWludC1vcmRlcjpzdHJva2U7c3Ryb2tlOnZhcigtLWpjLXN1cmZhY2UpO3N0cm9rZS13aWR0aDozcHg7c3Ryb2tlLWxpbmVqb2luOnJvdW5kfS5qYy0yOTIyZDE4NiAuYm94e2ZpbGw6dmFyKC0tc2MpO2ZpbGwtb3BhY2l0eTouMztzdHJva2U6dmFyKC0tc2MpO3N0cm9rZS13aWR0aDoxLjV9LmpjLTI5MjJkMTg2IC53aCwuamMtMjkyMmQxODYgLndre3N0cm9rZTp2YXIoLS1zYyk7c3Ryb2tlLXdpZHRoOjEuNTtmaWxsOm5vbmV9LmpjLTI5MjJkMTg2IC5tZWR7c3Ryb2tlOnZhcigtLWpjLXRleHQpO3N0cm9rZS13aWR0aDoyLjV9LmpjLTI5MjJkMTg2IC5vdXR7ZmlsbDpub25lO3N0cm9rZTp2YXIoLS1zYyk7c3Ryb2tlLXdpZHRoOjEuNX0uamMtMjkyMmQxODYgLmNke2ZpbGw6dmFyKC0tc2MpO3N0cm9rZTp2YXIoLS1zYyk7c3Ryb2tlLXdpZHRoOjEuNX0uamMtMjkyMmQxODYgLmNkLmhvbGxvd3tmaWxsOnZhcigtLWpjLXN1cmZhY2UpfS5qYy0yOTIyZDE4NiAuY29ubntzdHJva2U6dmFyKC0tamMtbXV0ZWQpO3N0cm9rZS13aWR0aDoxO3N0cm9rZS1kYXNoYXJyYXk6MiAzO2ZpbGw6bm9uZX0uamMtMjkyMmQxODYgLmFyLm9mZntmaWxsLW9wYWNpdHk6MH0uamMtMjkyMmQxODYgLnJpbmd7Zm9udC1zaXplOjEwcHh9LmpjLTI5MjJkMTg2IC5ndHJhY2t7ZmlsbDp2YXIoLS1qYy1ncmlkKTtzdHJva2U6bm9uZX0uamMtMjkyMmQxODYgLm5lZWRsZXtmaWxsOnZhcigtLWpjLXRleHQpO3N0cm9rZTpub25lfS5qYy0yOTIyZDE4NiAuaHVie2ZpbGw6dmFyKC0tamMtdGV4dCk7c3Ryb2tlOnZhcigtLWpjLXN1cmZhY2UpO3N0cm9rZS13aWR0aDoyfS5qYy0yOTIyZDE4NiAudGd0e3N0cm9rZTp2YXIoLS1qYy10ZXh0KTtzdHJva2Utd2lkdGg6MztzdHJva2UtbGluZWNhcDpyb3VuZH0uamMtMjkyMmQxODYgLmJpZ3tmb250LXNpemU6MjhweDtmb250LXdlaWdodDo2MDB9LmpjLTI5MjJkMTg2IC5yZzAsLmpjLTI5MjJkMTg2IC5yZzEsLmpjLTI5MjJkMTg2IC5yZzJ7ZmlsbDp2YXIoLS1qYy1tdXRlZCk7c3Ryb2tlOm5vbmV9LmpjLTI5MjJkMTg2IC5yZzB7ZmlsbC1vcGFjaXR5Oi4xfS5qYy0yOTIyZDE4NiAucmcxe2ZpbGwtb3BhY2l0eTouMn0uamMtMjkyMmQxODYgLnJnMntmaWxsLW9wYWNpdHk6LjMyfS5qYy0yOTIyZDE4NiAudGdyb3Vwe2ZpbGw6dmFyKC0tc2MpO2ZpbGwtb3BhY2l0eTouMTI7c3Ryb2tlOnZhcigtLWpjLXN1cmZhY2UpO3N0cm9rZS13aWR0aDoyfS5qYy0yOTIyZDE4NiAuYmFyLnBhcnR7ZmlsbC1vcGFjaXR5Oi4zNX0uamMtMjkyMmQxODYgLmxndHtmaWxsOnZhcigtLWpjLXRleHQyKX0uamMtMjkyMmQxODYgLnN3e2ZpbGw6dmFyKC0tc2MpO3RyYW5zZm9ybS1ib3g6ZmlsbC1ib3g7dHJhbnNmb3JtLW9yaWdpbjpjZW50ZXJ9LmpjLTI5MjJkMTg2IC5oaXR7ZmlsbDp2YXIoLS1qYy1zdXJmYWNlKTtmaWxsLW9wYWNpdHk6MDtzdHJva2U6bm9uZX0uamMtMjkyMmQxODYgLmxue2ZpbGw6bm9uZTtzdHJva2U6dmFyKC0tc2MpO3N0cm9rZS13aWR0aDoyO3N0cm9rZS1saW5lam9pbjpyb3VuZDtzdHJva2UtbGluZWNhcDpyb3VuZH0uamMtMjkyMmQxODYgLmFye2ZpbGw6dmFyKC0tc2MpO2ZpbGwtb3BhY2l0eTouMjg7c3Ryb2tlOm5vbmV9LmpjLTI5MjJkMTg2IC5iYXJ7ZmlsbDp2YXIoLS1zYyl9LmpjLTI5MjJkMTg2IC5vdntmaWxsOnZhcigtLXNjKTtmaWxsLW9wYWNpdHk6LjU1O3N0cm9rZTp2YXIoLS1zYyk7c3Ryb2tlLXdpZHRoOjF9LmpjLTI5MjJkMTg2IC5wdHtmaWxsOnZhcigtLXNjKTtzdHJva2U6dmFyKC0tamMtc3VyZmFjZSk7c3Ryb2tlLXdpZHRoOjEuNTt0cmFuc2Zvcm0tYm94OmZpbGwtYm94O3RyYW5zZm9ybS1vcmlnaW46Y2VudGVyfS5qYy0yOTIyZDE4NiAuYnVie2ZpbGw6dmFyKC0tc2MpO2ZpbGwtb3BhY2l0eTouNjtzdHJva2U6dmFyKC0tc2MpO3N0cm9rZS13aWR0aDoxLjU7dHJhbnNmb3JtLWJveDpmaWxsLWJveDt0cmFuc2Zvcm0tb3JpZ2luOmNlbnRlcn0uamMtMjkyMmQxODYgLnNse2ZpbGw6dmFyKC0tc2MpO3N0cm9rZTp2YXIoLS1qYy1zdXJmYWNlKTtzdHJva2Utd2lkdGg6Mn0uamMtMjkyMmQxODYgLmVie3N0cm9rZTp2YXIoLS1qYy10ZXh0Mik7c3Ryb2tlLXdpZHRoOjEuNTtmaWxsOm5vbmV9LmpjLTI5MjJkMTg2IC5wdC5oe2ZpbGwtb3BhY2l0eTowO3N0cm9rZS1vcGFjaXR5OjB9LmpjLTI5MjJkMTg2IC5tazpob3ZlciAucHQuaCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLnB0Lmh7ZmlsbC1vcGFjaXR5OjE7c3Ryb2tlLW9wYWNpdHk6MX0uamMtMjkyMmQxODYgLnB0LnNte2ZpbGwtb3BhY2l0eTouNTU7c3Ryb2tlOm5vbmV9LmpjLTI5MjJkMTg2IC5uYXtmaWxsOnZhcigtLWpjLWdyaWQpfS5qYy0yOTIyZDE4NiAubWs6aG92ZXIgLnNsLC5qYy0yOTIyZDE4NiAubWs6Zm9jdXMtdmlzaWJsZSAuc2x7dHJhbnNmb3JtOnRyYW5zbGF0ZSh2YXIoLS1keCwwKSx2YXIoLS1keSwwKSl9LmpjLTI5MjJkMTg2IC5jZWxse3N0cm9rZTp2YXIoLS1qYy1zdXJmYWNlKTtzdHJva2Utd2lkdGg6Mn0uamMtMjkyMmQxODYgLnZse3N0cm9rZTp2YXIoLS1qYy10ZXh0Mik7c3Ryb2tlLXdpZHRoOjE7c3Ryb2tlLWRhc2hhcnJheTozIDM7b3BhY2l0eTowO3RyYW5zaXRpb246b3BhY2l0eSAuMTVzfS5qYy0yOTIyZDE4NiAuY3h7ZmlsbDp2YXIoLS1zYyk7c3Ryb2tlOnZhcigtLWpjLXN1cmZhY2UpO3N0cm9rZS13aWR0aDoxLjU7b3BhY2l0eTowO3RyYW5zaXRpb246b3BhY2l0eSAuMTVzfS5qYy0yOTIyZDE4NiAubWtye2ZpbGw6dmFyKC0tamMtc3VyZmFjZSk7c3Ryb2tlOnZhcigtLXNjKTtzdHJva2Utd2lkdGg6Mn0uamMtMjkyMmQxODYgLmxibHtmb250LXNpemU6MTFweDtmb250LXdlaWdodDo1MDA7cG9pbnRlci1ldmVudHM6bm9uZX0uamMtMjkyMmQxODYgLmN0cnt0ZXh0LWFuY2hvcjptaWRkbGV9LmpjLTI5MjJkMTg2IC5lbmR7dGV4dC1hbmNob3I6ZW5kfS5qYy0yOTIyZDE4NiAubWlke2RvbWluYW50LWJhc2VsaW5lOmNlbnRyYWx9LmpjLTI5MjJkMTg2IC5ta3tvdXRsaW5lOm5vbmV9LmpjLTI5MjJkMTg2IC5tLC5qYy0yOTIyZDE4NiAucHQsLmpjLTI5MjJkMTg2IC5idWIsLmpjLTI5MjJkMTg2IC5iYXIsLmpjLTI5MjJkMTg2IC5vdiwuamMtMjkyMmQxODYgLnNsLC5qYy0yOTIyZDE4NiAuY2VsbHt0cmFuc2l0aW9uOm9wYWNpdHkgLjE1cyBlYXNlLHN0cm9rZS13aWR0aCAuMTVzIGVhc2UsdHJhbnNmb3JtIC4xNXMgZWFzZSxmaWxsLW9wYWNpdHkgLjE1cyBlYXNlfS5qYy0yOTIyZDE4NiAubWs6aG92ZXIgLm0sLmpjLTI5MjJkMTg2IC5tazpmb2N1cy12aXNpYmxlIC5te3N0cm9rZTp2YXIoLS1qYy10ZXh0KTtzdHJva2Utd2lkdGg6Mn0uamMtMjkyMmQxODYgLm1rOmhvdmVyIC5wdCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLnB0e3RyYW5zZm9ybTpzY2FsZSgxLjYpfS5qYy0yOTIyZDE4NiAubWs6aG92ZXIgLmJ1YiwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLmJ1Ynt0cmFuc2Zvcm06c2NhbGUoMS4wOCk7ZmlsbC1vcGFjaXR5Oi44NX0uamMtMjkyMmQxODYgLm1rOmhvdmVyIC5iYXIsLmpjLTI5MjJkMTg2IC5tazpmb2N1cy12aXNpYmxlIC5iYXJ7ZmlsdGVyOm5vbmU7c3Ryb2tlOnZhcigtLWpjLXRleHQpO3N0cm9rZS13aWR0aDoyfS5qYy0yOTIyZDE4NiAubWs6aG92ZXIgLm92LC5qYy0yOTIyZDE4NiAubWs6Zm9jdXMtdmlzaWJsZSAub3Z7ZmlsbC1vcGFjaXR5Oi44NTtzdHJva2Utd2lkdGg6Mn0uamMtMjkyMmQxODYgLm1rOmhvdmVyIC5zbCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLnNse3N0cm9rZTp2YXIoLS1qYy10ZXh0KTtzdHJva2Utd2lkdGg6Mi41fS5qYy0yOTIyZDE4NiAubWs6aG92ZXIgLmJveCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLmJveHtmaWxsLW9wYWNpdHk6LjU1O3N0cm9rZS13aWR0aDoyLjV9LmpjLTI5MjJkMTg2IC5tazpob3ZlciAud2ssLmpjLTI5MjJkMTg2IC5tazpmb2N1cy12aXNpYmxlIC53aywuamMtMjkyMmQxODYgLm1rOmhvdmVyIC5jZCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLmNke3N0cm9rZS13aWR0aDoyLjV9LmpjLTI5MjJkMTg2IC5tazpob3ZlciAuY2VsbCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLmNlbGx7c3Ryb2tlOnZhcigtLWpjLXRleHQpO3N0cm9rZS13aWR0aDoyLjV9LmpjLTI5MjJkMTg2IC5tazpob3ZlciAudmwsLmpjLTI5MjJkMTg2IC5tazpmb2N1cy12aXNpYmxlIC52bCwuamMtMjkyMmQxODYgLm1rOmhvdmVyIC5jeCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLmN4e29wYWNpdHk6MX0uamMtMjkyMmQxODYgLm1rOmhvdmVyIC5ta3IsLmpjLTI5MjJkMTg2IC5tazpmb2N1cy12aXNpYmxlIC5ta3J7c3Ryb2tlLXdpZHRoOjN9LmpjLTI5MjJkMTg2IC50dHtvcGFjaXR5OjA7dmlzaWJpbGl0eTpoaWRkZW47cG9pbnRlci1ldmVudHM6bm9uZTt0cmFuc2l0aW9uOm9wYWNpdHkgLjE1cyBlYXNlLHZpc2liaWxpdHkgLjE1c30uamMtMjkyMmQxODYgLm1rOmhvdmVyIC50dCwuamMtMjkyMmQxODYgLm1rOmZvY3VzLXZpc2libGUgLnR0e29wYWNpdHk6MTt2aXNpYmlsaXR5OnZpc2libGV9LmpjLTI5MjJkMTg2IC50YntmaWxsOnZhcigtLWpjLXRpcCk7c3Ryb2tlOnZhcigtLWpjLWF4aXMpO3N0cm9rZS13aWR0aDoxfS5qYy0yOTIyZDE4NiAudHh7ZmlsbDp2YXIoLS1qYy10ZXh0KTtmb250LXNpemU6MTJweH0uamMtMjkyMmQxODYgLnR4LmJ7Zm9udC13ZWlnaHQ6NjAwfS5qYy0yOTIyZDE4NiAudHN3e2ZpbGw6dmFyKC0tc2MpfS5qYy0yOTIyZDE4NiAubGd7Y3Vyc29yOmRlZmF1bHQ7dHJhbnNpdGlvbjpvcGFjaXR5IC4xNXMgZWFzZX0uamMtMjkyMmQxODYgLmxnOmhvdmVyIC5sZ3R7ZmlsbDp2YXIoLS1qYy10ZXh0KX0uamMtMjkyMmQxODYgLnNye3RyYW5zaXRpb246b3BhY2l0eSAuMTVzIGVhc2V9LmpjLTI5MjJkMTg2OmhhcygubWs6aG92ZXIpIC5tazpub3QoOmhvdmVyKSAubSwuamMtMjkyMmQxODY6aGFzKC5tazpob3ZlcikgLm1rOm5vdCg6aG92ZXIpIC5wdCwuamMtMjkyMmQxODY6aGFzKC5tazpob3ZlcikgLm1rOm5vdCg6aG92ZXIpIC5idWIsLmpjLTI5MjJkMTg2OmhhcygubWs6aG92ZXIpIC5tazpub3QoOmhvdmVyKSAuYmFyLC5qYy0yOTIyZDE4NjpoYXMoLm1rOmhvdmVyKSAubWs6bm90KDpob3ZlcikgLm92LC5qYy0yOTIyZDE4NjpoYXMoLm1rOmhvdmVyKSAubWs6bm90KDpob3ZlcikgLmNlbGx7b3BhY2l0eTouNH0uamMtMjkyMmQxODY6aGFzKC5tazpmb2N1cy12aXNpYmxlKSAubWs6bm90KDpmb2N1cy12aXNpYmxlKSAubXtvcGFjaXR5Oi40fS5qYy0yOTIyZDE4NiAuczB7LS1zYzp2YXIoLS1qYy1jMCl9LmpjLTI5MjJkMTg2IC5zMCAub257ZmlsbDp2YXIoLS1qYy1jdDApfS5qYy0yOTIyZDE4NjpoYXMoLmxnLnMwOmhvdmVyKSAuc3I6bm90KC5zMCl7b3BhY2l0eTouMTZ9LmpjLTI5MjJkMTg2Omhhcyguc3IuczA6aG92ZXIpIC5zcjpub3QoLnMwKXtvcGFjaXR5Oi4zfS5qYy0yOTIyZDE4NjpoYXMoLnNyLnMwOmhvdmVyKSAubGc6bm90KC5zMCl7b3BhY2l0eTouNH0uamMtMjkyMmQxODY6aGFzKC5zci5zMDpob3ZlcikgLmxnLnMwIC5zd3t0cmFuc2Zvcm06c2NhbGUoMS4zNSl9LmpjLTI5MjJkMTg2OmhhcygubGcuczA6aG92ZXIpIC5sZy5zMCAuc3d7dHJhbnNmb3JtOnNjYWxlKDEuMzUpfUBtZWRpYSAocHJlZmVycy1yZWR1Y2VkLW1vdGlvbjpyZWR1Y2Upey5qYy0yOTIyZDE4NiwuamMtMjkyMmQxODYgKnt0cmFuc2l0aW9uOm5vbmUhaW1wb3J0YW50O2FuaW1hdGlvbjpub25lIWltcG9ydGFudH19PC9zdHlsZT48cmVjdCBjbGFzcz0iYmciIHg9IjAiIHk9IjAiIHdpZHRoPSI3NjAiIGhlaWdodD0iNDIwIiByeD0iOCIvPjx0ZXh0IGNsYXNzPSJ0dGwiIHg9IjE2IiB5PSIzMiI+Q2FzZXMgYnkgY2xvc2VkIHN0YXR1czwvdGV4dD48bGluZSBjbGFzcz0iZ2wiIHgxPSI2Ni42NCIgeTE9IjM2NiIgeDI9Ijc0NCIgeTI9IjM2NiIvPjx0ZXh0IGNsYXNzPSJ0ayBlbmQgbWlkIiB4PSI1OC42NCIgeT0iMzY2Ij4wPC90ZXh0PjxsaW5lIGNsYXNzPSJnbCIgeDE9IjY2LjY0IiB5MT0iMzEzIiB4Mj0iNzQ0IiB5Mj0iMzEzIi8+PHRleHQgY2xhc3M9InRrIGVuZCBtaWQiIHg9IjU4LjY0IiB5PSIzMTMiPjQwMDwvdGV4dD48bGluZSBjbGFzcz0iZ2wiIHgxPSI2Ni42NCIgeTE9IjI2MCIgeDI9Ijc0NCIgeTI9IjI2MCIvPjx0ZXh0IGNsYXNzPSJ0ayBlbmQgbWlkIiB4PSI1OC42NCIgeT0iMjYwIj44MDA8L3RleHQ+PGxpbmUgY2xhc3M9ImdsIiB4MT0iNjYuNjQiIHkxPSIyMDciIHgyPSI3NDQiIHkyPSIyMDciLz48dGV4dCBjbGFzcz0idGsgZW5kIG1pZCIgeD0iNTguNjQiIHk9IjIwNyI+MTIwMDwvdGV4dD48bGluZSBjbGFzcz0iZ2wiIHgxPSI2Ni42NCIgeTE9IjE1NCIgeDI9Ijc0NCIgeTI9IjE1NCIvPjx0ZXh0IGNsYXNzPSJ0ayBlbmQgbWlkIiB4PSI1OC42NCIgeT0iMTU0Ij4xNjAwPC90ZXh0PjxsaW5lIGNsYXNzPSJnbCIgeDE9IjY2LjY0IiB5MT0iMTAxIiB4Mj0iNzQ0IiB5Mj0iMTAxIi8+PHRleHQgY2xhc3M9InRrIGVuZCBtaWQiIHg9IjU4LjY0IiB5PSIxMDEiPjIwMDA8L3RleHQ+PGxpbmUgY2xhc3M9ImdsIiB4MT0iNjYuNjQiIHkxPSI0OCIgeDI9Ijc0NCIgeTI9IjQ4Ii8+PHRleHQgY2xhc3M9InRrIGVuZCBtaWQiIHg9IjU4LjY0IiB5PSI0OCI+MjQwMDwvdGV4dD48bGluZSBjbGFzcz0iYXgiIHgxPSI2Ni42NCIgeTE9IjM2NiIgeDI9Ijc0NCIgeTI9IjM2NiIvPjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjEyMy4wOSIgeT0iMzgyIj4wPC90ZXh0Pjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjIzNS45OCIgeT0iMzgyIj4xPC90ZXh0Pjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjM0OC44NyIgeT0iMzgyIj4yPC90ZXh0Pjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjQ2MS43NyIgeT0iMzgyIj4zPC90ZXh0Pjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjU3NC42NiIgeT0iMzgyIj40PC90ZXh0Pjx0ZXh0IGNsYXNzPSJ0ayBjdHIiIHg9IjY4Ny41NSIgeT0iMzgyIj48L3RleHQ+PGcgY2xhc3M9InNyIHMwIj48ZyBjbGFzcz0iczAiPjxwYXRoIGNsYXNzPSJiYXIgbSIgZD0iTTgwLjc1IDM2Nkw4MC43NSAyNDcuMDRBNCA0IDAgMCAxIDg0Ljc1IDI0My4wNEwxNjEuNDIgMjQzLjA0QTQgNCAwIDAgMSAxNjUuNDIgMjQ3LjA0TDE2NS40MiAzNjZaIi8+PC9nPjxnIGNsYXNzPSJzMCI+PHBhdGggY2xhc3M9ImJhciBtIiBkPSJNMTkzLjY1IDM2NkwxOTMuNjUgMzY2QTAuMjYgMC4yNiAwIDAgMSAxOTMuOTEgMzY1Ljc0TDI3OC4wNSAzNjUuNzRBMC4yNiAwLjI2IDAgMCAxIDI3OC4zMiAzNjZMMjc4LjMyIDM2NloiLz48L2c+PGcgY2xhc3M9InMwIj48cGF0aCBjbGFzcz0iYmFyIG0iIGQ9Ik0zMDYuNTQgMzY2TDMwNi41NCAzNjZBMC4yNiAwLjI2IDAgMCAxIDMwNi44IDM2NS43NEwzOTAuOTQgMzY1Ljc0QTAuMjYgMC4yNiAwIDAgMSAzOTEuMjEgMzY2TDM5MS4yMSAzNjZaIi8+PC9nPjxnIGNsYXNzPSJzMCI+PHBhdGggY2xhc3M9ImJhciBtIiBkPSJNNDE5LjQzIDM2Nkw0MTkuNDMgNzUuNTlBNCA0IDAgMCAxIDQyMy40MyA3MS41OUw1MDAuMSA3MS41OUE0IDQgMCAwIDEgNTA0LjEgNzUuNTlMNTA0LjEgMzY2WiIvPjwvZz48ZyBjbGFzcz0iczAiPjxwYXRoIGNsYXNzPSJiYXIgbSIgZD0iTTUzMi4zMyAzNjZMNTMyLjMzIDM2NkEwLjEzIDAuMTMgMCAwIDEgNTMyLjQ2IDM2NS44N0w2MTYuODYgMzY1Ljg3QTAuMTMgMC4xMyAwIDAgMSA2MTcgMzY2TDYxNyAzNjZaIi8+PC9nPjxnIGNsYXNzPSJzMCI+PHBhdGggY2xhc3M9ImJhciBtIiBkPSJNNjQ1LjIyIDM2Nkw2NDUuMjIgMzY2QTAuMTMgMC4xMyAwIDAgMSA2NDUuMzUgMzY1Ljg3TDcyOS43NiAzNjUuODdBMC4xMyAwLjEzIDAgMCAxIDcyOS44OSAzNjZMNzI5Ljg5IDM2NloiLz48L2c+PC9nPjx0ZXh0IGNsYXNzPSJhdCBjdHIiIHg9IjQwNS4zMiIgeT0iNDAwIj5TdGF0dXM8L3RleHQ+PHRleHQgY2xhc3M9ImF0IGN0ciIgeD0iMCIgeT0iMCIgdHJhbnNmb3JtPSJ0cmFuc2xhdGUoMjQgMjA3KSByb3RhdGUoLTkwKSI+Q2FzZXM8L3RleHQ+PC9zdmc+',
                'base64'), E 'Cases-by-closed-status.svg', E 'image/svg+xml', E '.svg', 13071,
        v_base + interval '0.460 seconds', NULL, NULL, NULL, v_conversation, E 'Administrator', v_message_1069);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'WritePlan',
        E '{"steps": [{"step": "Count the cases per status", "check": "The result comes back", "status": "pending", "specialist": null}, {"step": "Draw the counts as a chart", "check": "The result comes back", "status": "pending", "specialist": null}]}',
        E 'Plan recorded for this turn. Carry it out in order, mark the step you are on in_progress, and check each step before the next.\n1. [ ] Count the cases per status -> answered by you. Check: The result comes back\n2. [ ] Draw the counts as a chart -> answered by you. Check: The result comes back',
        1, 10, v_base + interval '0.185 seconds', v_run_167);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'ValidateSqlQuery',
        E '{"sql": "SELECT \\"ClosedStatusId\\" AS \\"Status\\", count(*) AS \\"Cases\\" FROM \\"Case\\" GROUP BY \\"ClosedStatusId\\" ORDER BY 1"}',
        E 'Valid. Every table, column and type in the statement resolves. This says nothing about whether it returns what you want, or about what it will cost -- ExplainSqlQuery tells you the cost before you run it.',
        1, 15, v_base + interval '0.210 seconds', v_run_167);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RunSqlQuery',
        E '{"sql": "SELECT \\"ClosedStatusId\\" AS \\"Status\\", count(*) AS \\"Cases\\" FROM \\"Case\\" GROUP BY \\"ClosedStatusId\\" ORDER BY 1", "label": "scripted"}',
        E '6 row(s), 2 column(s). data_pointer: "tbl_7483f1accc9441f18a7158bc0af1f112". Columns: Status, Cases. First 3: Status=0, Cases=928 | Status=1, Cases=2 | Status=2, Cases=2. Use InspectDataSchema/PreviewDataRows/QueryCachedData with this data_pointer to explore further. InspectDataSchema also reports what reading the whole table would cost in tokens, so check it before deciding how much of this you actually need.',
        1, 124, v_base + interval '0.231 seconds', v_run_167);
INSERT INTO "AskJoobyToolCall" ("ToolName", "Arguments", "Result", "StatusId", "DurationMs", "CreatedDate",
                                "AskJoobyRunId")
VALUES (E 'RenderChart',
        E '{"title": "Cases by closed status", "chartType": "column", "dataPointer": "tbl_7483f1accc9441f18a7158bc0af1f112", "valueColumns": "Cases", "categoryColumn": "Status"}',
        E 'Drew a column chart of 6 row(s) from "Status" against Cases. It is attached to this turn''s reply to the person, whichever agent drew it -- a chart drawn inside a spawned Joobrik reaches them exactly the same way, so if one reports back that it has already drawn something, do not draw it again. Describe what it shows in words; do not try to reproduce it.',
        1, 103, v_base + interval '0.373 seconds', v_run_167);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.178 seconds', NULL, NULL, NULL, NULL, v_run_167);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.208 seconds', NULL, NULL, NULL, NULL, v_run_167);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.228 seconds', NULL, NULL, NULL, NULL, v_run_167);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.366 seconds', NULL, NULL, NULL, NULL, v_run_167);
INSERT INTO "AskJoobyModelCall" ("ModelTypeId", "InputTokens", "OutputTokens", "FinishReasonId", "DurationMs",
                                 "FirstChunkMs", "CreatedDate", "CachedInputTokens", "PromptPrefixHash",
                                 "UsageCountsJson", "PromptDetailCachedTokens", "AskJoobyRunId")
VALUES (0, NULL, NULL, 0, 0, 0, v_base + interval '0.487 seconds', NULL, NULL, NULL, NULL, v_run_167);
INSERT INTO "AskJoobyTurnCost" ("InputTokens", "CachedInputTokens", "OutputTokens", "EmbeddingInputTokens",
                                "RerankDocumentsCompared", "JoobrikCount", "DistinctJoobrikCount", "ChatCost",
                                "EmbeddingCost", "RerankCost", "TotalCost", "CreatedDate", "AskJoobyRunId")
VALUES (0, NULL, 0, 0, 0, 1, 1, 0.0, NULL, NULL, 0.0, v_base + interval '0.562 seconds', v_run_167);
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (1,
        E '{"revision":1,"replan":false,"auto":false,"current":1,"reason":null,"steps":[{"number":1,"step":"Count the cases per status","status":"pending","specialist":null,"stable":null,"check":"The result comes back"},{"number":2,"step":"Draw the counts as a chart","status":"pending","specialist":null,"stable":null,"check":"The result comes back"}],"changes":[]}',
        v_base + interval '0.192 seconds', 0, NULL, NULL, v_run_167, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":2,"reason":"first","characters":412}', v_base + interval '0.205 seconds', 0, NULL, NULL,
        v_run_167, v_tenant, E 'Administrator');
INSERT INTO "AskJoobyTurnEvent" ("KindId", "DetailJson", "CreatedDate", "Deleted", "DeletedDate", "DeletedUser",
                                 "AskJoobyRunId", "TenantRegistryId", "CreatedUser")
VALUES (3, E '{"call":5,"reason":"cadence","characters":412}', v_base + interval '0.483 seconds', 0, NULL, NULL,
        v_run_167, v_tenant, E 'Administrator');
INSERT INTO "AskJoobySeedProvenance" ("TenantRegistryId", "SeedKey", "AskJoobyConversationId", "Area", "ModeId",
                                      "RagBuild", "GoldenAskId", "Note", "CreatedDate", "CreatedUser", "Deleted")
VALUES (v_tenant, E 'visualisation.build-chart.r1', v_conversation, E 'visualisation', 3, E 'rag-117683:43c9b917d739',
        E 'GA-030',
        E 'Scripted: the model replies came from the ScriptedModelClient and were not written by a live model. The turn, its tools, records, health grade and answer text are otherwise the real turn path against the demonstration data. Captured 2026-11-20 with a documentation corpus that was not up to date. Result: passed.',
        v_now, E 'Administrator', 0);
END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedAskJoobyConversations');
