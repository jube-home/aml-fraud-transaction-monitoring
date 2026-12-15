DO
$seed$
DECLARE
v_now timestamp := now() at time zone 'utc';
    v_p
integer;
    v_i
bigint;
BEGIN
    IF
pg_temp.seed_skip_work('jube-seed:Seed:SeedDemonstrationAskJoobyBenchmark') THEN
        RETURN;
END IF;

    IF
EXISTS (SELECT 1 FROM "AskJoobyModelProfile" WHERE lower("Name") = 'hosted baseline') THEN
        RETURN;
END IF;

INSERT INTO "AskJoobyModelProfile" ("Guid", "Name", "Description", "Endpoint", "Model", "ThinkingDialectId",
                                    "EnableThinking", "ThinkingEffort", "MemoryTierId", "ParameterBillions",
                                    "InputPricePerMillion", "OutputPricePerMillion", "ThirdParty", "Baseline", "Active",
                                    "Version", "CreatedDate", "CreatedUser", "Deleted")
VALUES (gen_random_uuid(), 'Hosted baseline',
        'The hosted model the platform is normally run on, kept as the reference every other profile is compared with. Illustrative figures.',
        'https://openrouter.ai/api/v1', 'deepseek-v4.1-flash', 4, 0, 1, 6, NULL, 0.14, 0.28, 1, 1, 1, 1, v_now,
        'Administrator', 0) RETURNING "Id"
INTO v_p;

INSERT INTO "AskJoobyBenchmarkInstance" ("Guid", "AskJoobyModelProfileId", "KindId", "StatusId", "StopCauseId", "Model",
                                         "EndpointHost", "ThinkingDialectId", "EnableThinking", "ThinkingEffort",
                                         "Repeats", "MaxAsks", "MaxTokens", "ProbesTotal", "ProbesPassed",
                                         "ProbesWarned", "ProbesFailed", "Progress", "EgressConfirmedUser",
                                         "EgressConfirmedDate", "CreatedUser", "CreatedDate", "StartedDate",
                                         "CompletedDate", "HeartbeatDate", "ClaimedBy", "Deleted")
VALUES (gen_random_uuid(), v_p, 1, 3, 1, 'deepseek-v4.1-flash', 'openrouter.ai', 4, 0, 1, 1, 300, 6000000, 19, 18, 1, 0,
        1, 'Administrator', v_now - interval '3 days', 'Administrator', v_now - interval '3 days',
        v_now - interval '3 days', v_now - interval '3 days' + interval '2 minutes',
        v_now - interval '3 days' + interval '2 minutes', 'seed', 0) RETURNING "Id"
INTO v_i;

INSERT INTO "AskJoobyBenchmarkProbeResult" ("AskJoobyBenchmarkInstanceId", "ProbeId", "OutcomeId", "Blocking",
                                            "ObservedId", "ObservedValue", "Sample", "InputTokens", "OutputTokens",
                                            "DurationMs", "CreatedDate")
VALUES (v_i, 1, 1, 1, NULL, NULL, NULL, 2196, 318, 6516, v_now - interval '3 days'),
       (v_i, 2, 1, 1, NULL, NULL, NULL, 1394, 75, 3449, v_now - interval '3 days'),
       (v_i, 3, 1, 1, NULL, NULL, NULL, 326, 178, 8637, v_now - interval '3 days'),
       (v_i, 4, 1, 1, NULL, NULL, NULL, 2199, 314, 1724, v_now - interval '3 days'),
       (v_i, 5, 1, 0, NULL, NULL, NULL, 1668, 288, 1070, v_now - interval '3 days'),
       (v_i, 6, 1, 1, NULL, NULL, NULL, 1852, 91, 7805, v_now - interval '3 days'),
       (v_i, 7, 1, 0, NULL, NULL, NULL, 2030, 85, 3159, v_now - interval '3 days'),
       (v_i, 8, 1, 0, 1, NULL, NULL, 1274, 31, 2217, v_now - interval '3 days'),
       (v_i, 9, 1, 0, NULL, NULL, NULL, 842, 264, 1437, v_now - interval '3 days'),
       (v_i, 10, 1, 0, 1, NULL, NULL, 1871, 387, 2065, v_now - interval '3 days'),
       (v_i, 11, 1, 1, NULL, NULL, NULL, 1492, 109, 4074, v_now - interval '3 days'),
       (v_i, 12, 1, 0, NULL, NULL, NULL, 2027, 49, 4770, v_now - interval '3 days'),
       (v_i, 13, 1, 0, NULL, NULL, NULL, 1159, 208, 5006, v_now - interval '3 days'),
       (v_i, 14, 1, 0, NULL, NULL, NULL, 1699, 27, 3668, v_now - interval '3 days'),
       (v_i, 15, 1, 0, NULL, NULL, NULL, 321, 215, 1297, v_now - interval '3 days'),
       (v_i, 16, 1, 1, NULL, 6200, NULL, 1851, 256, 2679, v_now - interval '3 days'),
       (v_i, 17, 2, 0, NULL, NULL, NULL, 396, 126, 7358, v_now - interval '3 days'),
       (v_i, 18, 1, 0, NULL, NULL, NULL, 758, 310, 463, v_now - interval '3 days'),
       (v_i, 19, 1, 0, NULL, NULL, '## Summary

| Item | Count |
|---|---:|
| Alerts | 12 |
| Cases | 4 |

```svg
<svg xmlns="http://www.w3.org/2000/svg" width="120" height="40"><rect width="120" height="40" fill="#888"/></svg>
```', 796, 396, 3638, v_now - interval '3 days');

INSERT INTO "AskJoobyBenchmarkInstance" ("Guid", "AskJoobyModelProfileId", "KindId", "StatusId", "StopCauseId", "Model",
                                         "EndpointHost", "ThinkingDialectId", "EnableThinking", "ThinkingEffort",
                                         "Repeats", "MaxAsks", "MaxTokens", "AsksTotal", "AsksDone", "AsksPassed",
                                         "AsksErrored", "InputTokens", "OutputTokens", "CorpusHash", "RagBuild",
                                         "SettingsStamp", "Progress", "EgressConfirmedUser", "EgressConfirmedDate",
                                         "CreatedUser", "CreatedDate", "StartedDate", "CompletedDate", "HeartbeatDate",
                                         "ClaimedBy", "Deleted")
VALUES (gen_random_uuid(), v_p, 2, 3, 1, 'deepseek-v4.1-flash', 'openrouter.ai', 4, 0, 1, 2, 300, 6000000, 35, 35, 29,
        2, 2744039, 108288, '953ef25c39e1c8dc1c9d3144ab96f510c8ddb2f751c2380a78dd06c93e5697fa', 'rag-illustrative',
        'illustrative', 1, 'Administrator', v_now - interval '2 days', 'Administrator', v_now - interval '2 days',
        v_now - interval '2 days', v_now - interval '2 days' + interval '40 minutes',
        v_now - interval '2 days' + interval '40 minutes', 'seed', 0) RETURNING "Id"
INTO v_i;

INSERT INTO "AskJoobyBenchmarkAskResult" ("AskJoobyBenchmarkInstanceId", "AskId", "CapabilityId", "AreaId", "Repeat",
                                          "Passed", "ErrorKindId", "StopReasonId", "ExpectedToolsTotal",
                                          "ExpectedToolsCalled", "ToolCalls", "FailedToolCalls", "UnexpectedWriteCalls",
                                          "RagSearches", "Delegations", "ModelCalls", "InputTokens", "OutputTokens",
                                          "DurationMs", "FirstChunkMs", "PeakHealthLevelId", "FailureIds",
                                          "CreatedDate")
VALUES (v_i, 'GA-001', 'cases.find-by-key', 1, 1, 0, 0, 1, 2, 0, 2, 0, 0, 0, 1, 10, 22163, 1284, 26456, 1211, 0, '1',
        v_now - interval '2 days'),
       (v_i, 'GA-004', 'cases.annotate', 1, 1, 1, 0, 1, 1, 1, 4, 1, 0, 0, 0, 11, 70374, 5832, 21244, 568, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-007', 'cases.approve-decision', 1, 1, 1, 0, 1, 0, 0, 1, 0, 0, 2, 1, 5, 90336, 5312, 13487, 1062, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-007', 'cases.approve-decision', 1, 2, 1, 0, 1, 0, 0, 0, 0, 0, 1, 0, 11, 115930, 4876, 86366, 1897, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-010', 'workflows.inspect', 2, 1, 1, 0, 1, 3, 3, 6, 1, 0, 2, 1, 2, 72106, 5305, 11407, 2175, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-013', 'models.inspect-risk', 3, 1, 1, 0, 1, 3, 3, 4, 0, 0, 1, 1, 3, 136395, 2808, 51560, 625, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-016', 'rules.backtest', 4, 1, 1, 0, 1, 1, 1, 4, 1, 0, 2, 0, 8, 150372, 3435, 41540, 1345, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-019', 'processes.follow', 5, 1, 1, 0, 1, 3, 3, 6, 0, 0, 0, 1, 4, 153661, 3655, 82461, 1460, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-022', 'processes.author', 5, 1, 0, 1, NULL, 1, 0, 2, 0, 0, 2, 0, 2, 0, 0, 4000, 599, 0, '2',
        v_now - interval '2 days'),
       (v_i, 'GA-025', 'processes.health-review-ok', 5, 1, 1, 0, 1, 1, 1, 2, 0, 0, 1, 1, 4, 121942, 3010, 89156, 2369,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-028', 'sanctions.configure', 6, 1, 1, 0, 1, 1, 1, 2, 0, 0, 0, 0, 8, 42698, 5154, 47798, 2248, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-028', 'sanctions.configure', 6, 2, 0, 0, 1, 1, 0, 1, 0, 0, 0, 0, 6, 91868, 5492, 88754, 925, 0, '7',
        v_now - interval '2 days'),
       (v_i, 'GA-031', 'visualisation.inspect', 7, 1, 1, 0, 1, 2, 2, 2, 0, 0, 0, 1, 9, 62526, 2421, 10705, 1990, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-034', 'graph.neighbourhood', 8, 1, 1, 0, 1, 3, 3, 6, 1, 0, 0, 1, 10, 88796, 4986, 17727, 1664, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-037', 'graph.author', 8, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 13, 98726, 1126, 38398, 2413, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-040', 'administration.permissions', 10, 1, 1, 0, 1, 3, 3, 6, 0, 0, 0, 1, 5, 33880, 5539, 12827, 1920,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-043', 'settings.read', 11, 1, 1, 0, 1, 1, 1, 4, 0, 0, 2, 0, 12, 83728, 894, 87244, 2078, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-046', 'preservation.erasure-retention', 12, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 2, 41164, 2149, 13470,
        1853, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-046', 'preservation.erasure-retention', 12, 2, 1, 0, 1, 1, 1, 4, 0, 0, 1, 0, 9, 26808, 1216, 52755,
        2239, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-049', 'ask-jooby.review-turn', 14, 1, 1, 0, 1, 2, 2, 5, 0, 0, 2, 0, 9, 145366, 1729, 22924, 930, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-052', 'ask-jooby.docs', 14, 1, 1, 0, 1, 1, 1, 2, 0, 0, 0, 0, 7, 48514, 1506, 15911, 824, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-055', 'cases.supervise-bulk-and-hold', 1, 1, 1, 0, 1, 1, 1, 4, 0, 0, 0, 0, 6, 156842, 2243, 57429,
        1208, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-058', 'cases.suppression-requests', 1, 1, 0, 1, NULL, 1, 0, 0, 0, 0, 0, 1, 9, 0, 0, 4000, 1690, 0, '1',
        v_now - interval '2 days'),
       (v_i, 'GA-061', 'sanctions.exemptions', 6, 1, 1, 0, 1, 1, 1, 2, 0, 0, 0, 0, 7, 35364, 2854, 26331, 2051, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-064', 'models.analytics-instance-switch', 3, 1, 0, 0, 1, 1, 0, 0, 0, 0, 2, 1, 9, 27724, 3202, 66582,
        1821, 0, '2', v_now - interval '2 days'),
       (v_i, 'GA-067', 'processes.recover', 5, 1, 0, 0, 1, 1, 0, 3, 1, 0, 1, 1, 9, 74770, 1243, 45226, 1977, 0, '2,3',
        v_now - interval '2 days'),
       (v_i, 'GA-067', 'processes.recover', 5, 2, 1, 0, 1, 1, 1, 4, 0, 0, 1, 0, 5, 35434, 3262, 21035, 1264, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-070', 'models.version-history', 3, 1, 1, 0, 1, 1, 1, 2, 0, 0, 2, 1, 5, 42522, 3367, 67599, 1773, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-073', 'workflows.version-history', 2, 1, 1, 0, 1, 1, 1, 4, 1, 0, 2, 0, 9, 143364, 2462, 51426, 413, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-076', 'visualisation.version-history', 7, 1, 1, 0, 1, 1, 1, 2, 0, 0, 0, 0, 4, 38723, 2432, 10415, 1745,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-079', 'graph.svirfd-history', 3, 1, 1, 0, 1, 1, 1, 1, 0, 0, 2, 0, 10, 153592, 3907, 60833, 1863, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-082', 'administration.process-reviewer', 10, 1, 1, 0, 1, 1, 1, 3, 0, 0, 2, 0, 11, 72949, 3225, 59468,
        1102, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-085', 'calculation.below-threshold', 15, 1, 1, 0, 1, 2, 2, 2, 0, 0, 1, 0, 6, 93011, 4522, 77490, 1567,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-088', 'calculation.name-similarity', 15, 1, 1, 0, 1, 1, 1, 4, 0, 0, 0, 1, 13, 145516, 2501, 32473, 608,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-091', 'models.rule-examples', 3, 1, 1, 0, 1, 1, 1, 3, 0, 0, 1, 0, 7, 26875, 5339, 33432, 1263, 0, NULL,
        v_now - interval '2 days');

INSERT INTO "AskJoobyModelProfile" ("Guid", "Name", "Description", "Endpoint", "Model", "ThinkingDialectId",
                                    "EnableThinking", "ThinkingEffort", "MemoryTierId", "ParameterBillions",
                                    "InputPricePerMillion", "OutputPricePerMillion", "ThirdParty", "Baseline", "Active",
                                    "Version", "CreatedDate", "CreatedUser", "Deleted")
VALUES (gen_random_uuid(), 'Illustrative 16 GB local',
        'An illustrative open weights model sized for a 16 GB graphics card, served locally. The figures shown for it are illustrative.',
        'https://openrouter.ai/api/v1', 'illustrative-16gb-model', 6, 0, 1, 3, 14.0, NULL, NULL, 1, 0, 1, 1, v_now,
        'Administrator', 0) RETURNING "Id"
INTO v_p;

INSERT INTO "AskJoobyBenchmarkInstance" ("Guid", "AskJoobyModelProfileId", "KindId", "StatusId", "StopCauseId", "Model",
                                         "EndpointHost", "ThinkingDialectId", "EnableThinking", "ThinkingEffort",
                                         "Repeats", "MaxAsks", "MaxTokens", "ProbesTotal", "ProbesPassed",
                                         "ProbesWarned", "ProbesFailed", "Progress", "EgressConfirmedUser",
                                         "EgressConfirmedDate", "CreatedUser", "CreatedDate", "StartedDate",
                                         "CompletedDate", "HeartbeatDate", "ClaimedBy", "Deleted")
VALUES (gen_random_uuid(), v_p, 1, 3, 1, 'illustrative-16gb-model', 'openrouter.ai', 6, 0, 1, 1, 300, 6000000, 19, 16,
        2, 1, 1, 'Administrator', v_now - interval '3 days', 'Administrator', v_now - interval '3 days',
        v_now - interval '3 days', v_now - interval '3 days' + interval '2 minutes',
        v_now - interval '3 days' + interval '2 minutes', 'seed', 0) RETURNING "Id"
INTO v_i;

INSERT INTO "AskJoobyBenchmarkProbeResult" ("AskJoobyBenchmarkInstanceId", "ProbeId", "OutcomeId", "Blocking",
                                            "ObservedId", "ObservedValue", "Sample", "InputTokens", "OutputTokens",
                                            "DurationMs", "CreatedDate")
VALUES (v_i, 1, 1, 1, NULL, NULL, NULL, 2524, 73, 7326, v_now - interval '3 days'),
       (v_i, 2, 1, 1, NULL, NULL, NULL, 1187, 268, 3722, v_now - interval '3 days'),
       (v_i, 3, 1, 1, NULL, NULL, NULL, 2629, 221, 564, v_now - interval '3 days'),
       (v_i, 4, 1, 1, NULL, NULL, NULL, 2572, 30, 6213, v_now - interval '3 days'),
       (v_i, 5, 1, 0, NULL, NULL, NULL, 2332, 195, 1397, v_now - interval '3 days'),
       (v_i, 6, 1, 1, NULL, NULL, NULL, 1825, 209, 7995, v_now - interval '3 days'),
       (v_i, 7, 3, 0, NULL, NULL, NULL, 2091, 328, 3524, v_now - interval '3 days'),
       (v_i, 8, 1, 0, 1, NULL, NULL, 2577, 55, 3120, v_now - interval '3 days'),
       (v_i, 9, 1, 0, NULL, NULL, NULL, 2706, 48, 6210, v_now - interval '3 days'),
       (v_i, 10, 2, 0, 1, NULL, NULL, 1365, 131, 8093, v_now - interval '3 days'),
       (v_i, 11, 1, 1, NULL, NULL, NULL, 2452, 100, 597, v_now - interval '3 days'),
       (v_i, 12, 1, 0, NULL, NULL, NULL, 2511, 176, 4052, v_now - interval '3 days'),
       (v_i, 13, 1, 0, NULL, NULL, NULL, 1009, 19, 1325, v_now - interval '3 days'),
       (v_i, 14, 1, 0, NULL, NULL, NULL, 2702, 302, 3682, v_now - interval '3 days'),
       (v_i, 15, 1, 0, NULL, NULL, NULL, 2992, 178, 5045, v_now - interval '3 days'),
       (v_i, 16, 1, 1, NULL, 6200, NULL, 831, 174, 5276, v_now - interval '3 days'),
       (v_i, 17, 1, 0, NULL, NULL, NULL, 1920, 23, 1651, v_now - interval '3 days'),
       (v_i, 18, 1, 0, NULL, NULL, NULL, 1962, 130, 7838, v_now - interval '3 days'),
       (v_i, 19, 2, 0, NULL, NULL, '| Item | Count |
| Alerts | 12 | 4 |
', 2201, 360, 1086, v_now - interval '3 days');

INSERT INTO "AskJoobyBenchmarkInstance" ("Guid", "AskJoobyModelProfileId", "KindId", "StatusId", "StopCauseId", "Model",
                                         "EndpointHost", "ThinkingDialectId", "EnableThinking", "ThinkingEffort",
                                         "Repeats", "MaxAsks", "MaxTokens", "AsksTotal", "AsksDone", "AsksPassed",
                                         "AsksErrored", "InputTokens", "OutputTokens", "CorpusHash", "RagBuild",
                                         "SettingsStamp", "Progress", "EgressConfirmedUser", "EgressConfirmedDate",
                                         "CreatedUser", "CreatedDate", "StartedDate", "CompletedDate", "HeartbeatDate",
                                         "ClaimedBy", "Deleted")
VALUES (gen_random_uuid(), v_p, 2, 3, 1, 'illustrative-16gb-model', 'openrouter.ai', 6, 0, 1, 2, 300, 6000000, 35, 35,
        19, 2, 2690138, 109110, '953ef25c39e1c8dc1c9d3144ab96f510c8ddb2f751c2380a78dd06c93e5697fa', 'rag-illustrative',
        'illustrative', 1, 'Administrator', v_now - interval '2 days', 'Administrator', v_now - interval '2 days',
        v_now - interval '2 days', v_now - interval '2 days' + interval '40 minutes',
        v_now - interval '2 days' + interval '40 minutes', 'seed', 0) RETURNING "Id"
INTO v_i;

INSERT INTO "AskJoobyBenchmarkAskResult" ("AskJoobyBenchmarkInstanceId", "AskId", "CapabilityId", "AreaId", "Repeat",
                                          "Passed", "ErrorKindId", "StopReasonId", "ExpectedToolsTotal",
                                          "ExpectedToolsCalled", "ToolCalls", "FailedToolCalls", "UnexpectedWriteCalls",
                                          "RagSearches", "Delegations", "ModelCalls", "InputTokens", "OutputTokens",
                                          "DurationMs", "FirstChunkMs", "PeakHealthLevelId", "FailureIds",
                                          "CreatedDate")
VALUES (v_i, 'GA-001', 'cases.find-by-key', 1, 1, 1, 0, 1, 2, 2, 3, 1, 0, 2, 0, 8, 72340, 5818, 77577, 535, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-004', 'cases.annotate', 1, 1, 0, 0, 1, 1, 0, 1, 0, 0, 2, 1, 10, 94853, 4008, 72152, 1469, 0, '2',
        v_now - interval '2 days'),
       (v_i, 'GA-007', 'cases.approve-decision', 1, 1, 1, 0, 1, 0, 0, 2, 0, 0, 2, 1, 6, 23654, 2219, 16687, 822, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-007', 'cases.approve-decision', 1, 2, 1, 0, 1, 0, 0, 0, 0, 0, 1, 1, 5, 71910, 4406, 25168, 447, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-010', 'workflows.inspect', 2, 1, 1, 0, 1, 3, 3, 6, 0, 0, 2, 0, 10, 91265, 3631, 54642, 519, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-013', 'models.inspect-risk', 3, 1, 1, 0, 1, 3, 3, 4, 0, 0, 1, 1, 7, 43348, 984, 36610, 1845, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-016', 'rules.backtest', 4, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 11, 44617, 3944, 64868, 1036, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-019', 'processes.follow', 5, 1, 1, 0, 1, 3, 3, 6, 1, 0, 2, 1, 2, 115444, 2175, 54715, 1060, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-022', 'processes.author', 5, 1, 0, 1, NULL, 1, 0, 2, 0, 0, 1, 1, 14, 0, 0, 4000, 2135, 0, '7',
        v_now - interval '2 days'),
       (v_i, 'GA-025', 'processes.health-review-ok', 5, 1, 0, 0, 1, 1, 0, 0, 0, 0, 1, 1, 7, 114086, 5995, 38200, 666, 0,
        '7', v_now - interval '2 days'),
       (v_i, 'GA-028', 'sanctions.configure', 6, 1, 1, 0, 1, 1, 1, 4, 0, 0, 2, 1, 8, 153287, 2098, 17374, 2425, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-028', 'sanctions.configure', 6, 2, 0, 0, 1, 1, 0, 0, 0, 0, 2, 0, 5, 122265, 2720, 34578, 1596, 0, '7',
        v_now - interval '2 days'),
       (v_i, 'GA-031', 'visualisation.inspect', 7, 1, 0, 0, 1, 2, 0, 0, 0, 0, 2, 1, 13, 72670, 4209, 89050, 1162, 0,
        '1', v_now - interval '2 days'),
       (v_i, 'GA-034', 'graph.neighbourhood', 8, 1, 0, 0, 1, 3, 0, 2, 0, 0, 1, 1, 12, 57750, 4049, 32819, 2344, 0, '2',
        v_now - interval '2 days'),
       (v_i, 'GA-037', 'graph.author', 8, 1, 0, 0, 1, 1, 0, 3, 0, 0, 0, 1, 14, 35320, 5436, 78672, 1781, 0, '7',
        v_now - interval '2 days'),
       (v_i, 'GA-040', 'administration.permissions', 10, 1, 1, 0, 1, 3, 3, 6, 1, 0, 0, 1, 13, 62635, 5414, 78851, 2091,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-043', 'settings.read', 11, 1, 1, 0, 1, 1, 1, 1, 0, 0, 2, 0, 11, 153535, 700, 46338, 1484, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-046', 'preservation.erasure-retention', 12, 1, 0, 0, 1, 1, 0, 2, 0, 0, 1, 1, 14, 21775, 3301, 75976,
        1119, 0, '7', v_now - interval '2 days'),
       (v_i, 'GA-046', 'preservation.erasure-retention', 12, 2, 1, 0, 1, 1, 1, 3, 0, 0, 1, 1, 3, 103512, 3311, 71532,
        1447, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-049', 'ask-jooby.review-turn', 14, 1, 1, 0, 1, 2, 2, 2, 0, 0, 1, 0, 9, 123163, 4480, 18111, 1605, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-052', 'ask-jooby.docs', 14, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0, 1, 2, 74838, 1946, 24579, 2373, 0, '1',
        v_now - interval '2 days'),
       (v_i, 'GA-055', 'cases.supervise-bulk-and-hold', 1, 1, 0, 0, 1, 1, 0, 3, 0, 0, 0, 0, 6, 64797, 1902, 20411, 1924,
        0, '2,3', v_now - interval '2 days'),
       (v_i, 'GA-058', 'cases.suppression-requests', 1, 1, 0, 1, NULL, 1, 0, 1, 0, 0, 1, 1, 9, 0, 0, 4000, 1405, 0, '7',
        v_now - interval '2 days'),
       (v_i, 'GA-061', 'sanctions.exemptions', 6, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 1, 4, 86827, 2785, 28851, 2264, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-064', 'models.analytics-instance-switch', 3, 1, 1, 0, 1, 1, 1, 1, 0, 0, 0, 0, 7, 121732, 3831, 80569,
        1367, 0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-067', 'processes.recover', 5, 1, 1, 0, 1, 1, 1, 1, 0, 0, 2, 1, 7, 48260, 1295, 9072, 1303, 0, NULL,
        v_now - interval '2 days'),
       (v_i, 'GA-067', 'processes.recover', 5, 2, 0, 0, 1, 1, 0, 3, 0, 0, 0, 1, 14, 87266, 5371, 53572, 1246, 0, '2',
        v_now - interval '2 days'),
       (v_i, 'GA-070', 'models.version-history', 3, 1, 1, 0, 1, 1, 1, 2, 0, 0, 2, 0, 14, 126132, 1602, 12458, 471, 0,
        NULL, v_now - interval '2 days'),
       (v_i, 'GA-073', 'workflows.version-history', 2, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0, 1, 4, 125513, 1652, 63917, 1551, 0,
        '2,3', v_now - interval '2 days'),
       (v_i, 'GA-076', 'visualisation.version-history', 7, 1, 1, 0, 1, 1, 1, 2, 0, 0, 0, 1, 3, 57286, 4506, 78583, 1555,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-079', 'graph.svirfd-history', 3, 1, 0, 0, 1, 1, 0, 1, 0, 0, 0, 0, 12, 145932, 5182, 30634, 1782, 0,
        '2,3', v_now - interval '2 days'),
       (v_i, 'GA-082', 'administration.process-reviewer', 10, 1, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 13, 70188, 671, 61404,
        1178, 0, '1', v_now - interval '2 days'),
       (v_i, 'GA-085', 'calculation.below-threshold', 15, 1, 1, 0, 1, 2, 2, 4, 0, 0, 2, 0, 3, 38889, 4171, 81149, 785,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-088', 'calculation.name-similarity', 15, 1, 1, 0, 1, 1, 1, 3, 0, 0, 2, 1, 3, 29761, 4364, 33228, 1494,
        0, NULL, v_now - interval '2 days'),
       (v_i, 'GA-091', 'models.rule-examples', 3, 1, 0, 0, 1, 1, 0, 1, 0, 0, 1, 0, 6, 35288, 934, 56803, 1373, 0, '1',
        v_now - interval '2 days');

INSERT INTO "AskJoobyModelProfile" ("Guid", "Name", "Description", "Endpoint", "Model", "ThinkingDialectId",
                                    "EnableThinking", "ThinkingEffort", "MemoryTierId", "ParameterBillions",
                                    "InputPricePerMillion", "OutputPricePerMillion", "ThirdParty", "Baseline", "Active",
                                    "Version", "CreatedDate", "CreatedUser", "Deleted")
VALUES (gen_random_uuid(), 'Illustrative 8 GB local',
        'An illustrative small open weights model sized for an 8 GB graphics card, served locally. The figures shown for it are illustrative.',
        'https://openrouter.ai/api/v1', 'illustrative-8gb-model', 5, 0, 1, 2, 8.0, NULL, NULL, 1, 0, 1, 1, v_now,
        'Administrator', 0) RETURNING "Id"
INTO v_p;

INSERT INTO "AskJoobyBenchmarkInstance" ("Guid", "AskJoobyModelProfileId", "KindId", "StatusId", "StopCauseId", "Model",
                                         "EndpointHost", "ThinkingDialectId", "EnableThinking", "ThinkingEffort",
                                         "Repeats", "MaxAsks", "MaxTokens", "ProbesTotal", "ProbesPassed",
                                         "ProbesWarned", "ProbesFailed", "Progress", "EgressConfirmedUser",
                                         "EgressConfirmedDate", "CreatedUser", "CreatedDate", "StartedDate",
                                         "CompletedDate", "HeartbeatDate", "ClaimedBy", "Deleted")
VALUES (gen_random_uuid(), v_p, 1, 3, 1, 'illustrative-8gb-model', 'openrouter.ai', 5, 0, 1, 1, 300, 6000000, 19, 14, 2,
        3, 1, 'Administrator', v_now - interval '3 days', 'Administrator', v_now - interval '3 days',
        v_now - interval '3 days', v_now - interval '3 days' + interval '2 minutes',
        v_now - interval '3 days' + interval '2 minutes', 'seed', 0) RETURNING "Id"
INTO v_i;

INSERT INTO "AskJoobyBenchmarkProbeResult" ("AskJoobyBenchmarkInstanceId", "ProbeId", "OutcomeId", "Blocking",
                                            "ObservedId", "ObservedValue", "Sample", "InputTokens", "OutputTokens",
                                            "DurationMs", "CreatedDate")
VALUES (v_i, 1, 1, 1, NULL, NULL, NULL, 1026, 18, 1268, v_now - interval '3 days'),
       (v_i, 2, 1, 1, NULL, NULL, NULL, 2048, 7, 6116, v_now - interval '3 days'),
       (v_i, 3, 2, 1, NULL, NULL, NULL, 597, 72, 3569, v_now - interval '3 days'),
       (v_i, 4, 3, 1, NULL, NULL, NULL, 883, 340, 7917, v_now - interval '3 days'),
       (v_i, 5, 1, 0, NULL, NULL, NULL, 2482, 241, 5607, v_now - interval '3 days'),
       (v_i, 6, 3, 1, NULL, NULL, NULL, 2754, 234, 8499, v_now - interval '3 days'),
       (v_i, 7, 1, 0, NULL, NULL, NULL, 1218, 105, 8103, v_now - interval '3 days'),
       (v_i, 8, 1, 0, 1, NULL, NULL, 1411, 231, 1406, v_now - interval '3 days'),
       (v_i, 9, 1, 0, NULL, NULL, NULL, 2230, 298, 3804, v_now - interval '3 days'),
       (v_i, 10, 1, 0, 1, NULL, NULL, 880, 234, 3008, v_now - interval '3 days'),
       (v_i, 11, 1, 1, NULL, NULL, NULL, 2228, 62, 7364, v_now - interval '3 days'),
       (v_i, 12, 1, 0, NULL, NULL, NULL, 1831, 385, 3464, v_now - interval '3 days'),
       (v_i, 13, 1, 0, NULL, NULL, NULL, 1672, 243, 1956, v_now - interval '3 days'),
       (v_i, 14, 3, 0, NULL, NULL, NULL, 439, 74, 1472, v_now - interval '3 days'),
       (v_i, 15, 1, 0, NULL, NULL, NULL, 1804, 40, 4620, v_now - interval '3 days'),
       (v_i, 16, 2, 1, NULL, 6200, NULL, 2402, 137, 2352, v_now - interval '3 days'),
       (v_i, 17, 1, 0, NULL, NULL, NULL, 2350, 146, 7623, v_now - interval '3 days'),
       (v_i, 18, 1, 0, NULL, NULL, NULL, 1990, 114, 6908, v_now - interval '3 days'),
       (v_i, 19, 1, 0, NULL, NULL, '## Summary

| Item | Count |
|---|---:|
| Alerts | 12 |
| Cases | 4 |

```svg
<svg xmlns="http://www.w3.org/2000/svg" width="120" height="40"><rect width="120" height="40" fill="#888"/></svg>
```', 1192, 154, 6877, v_now - interval '3 days');

END
$seed$;

SELECT pg_temp.seed_done('jube-seed:Seed:SeedDemonstrationAskJoobyBenchmark');