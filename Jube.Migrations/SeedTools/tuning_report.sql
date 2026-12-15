WITH root AS (SELECT r."Id",
                     r."TenantRegistryId",
                     r."StopReasonId",
                     r."HealthLevelId",
                     r."HealthEffortId",
                     r."PeakHealthLevelId",
                     r."PeakHealthEffortId",
                     r."CreatedDate"
              FROM "AskJoobyRun" r
              WHERE r."ParentAskJoobyRunId" IS NULL
                AND r."CreatedDate" > now() at time zone 'utc' -
    interval '30 days'
    AND NOT EXISTS (SELECT 1 FROM "AskJoobySeedProvenance" p JOIN "AskJoobyConversation" c ON c."Id" = p."AskJoobyConversationId" WHERE c."Id" = r."AskJoobyConversationId")
    )
   , per_turn AS (
SELECT root."Id", (SELECT count (*) FROM "AskJoobyToolCall" t JOIN "AskJoobyRun" x ON x."Id" = t."AskJoobyRunId" WHERE (x."Id" = root."Id" OR x."ParentAskJoobyRunId" = root."Id") AND t."ToolName" NOT IN ('WritePlan')) AS tool_calls, (SELECT count (*) FROM "AskJoobyToolCall" t JOIN "AskJoobyRun" x ON x."Id" = t."AskJoobyRunId" WHERE (x."Id" = root."Id" OR x."ParentAskJoobyRunId" = root."Id") AND t."ToolName" = 'SearchRag') AS rag_searches, (SELECT count (*) FROM "AskJoobyRun" x WHERE x."ParentAskJoobyRunId" = root."Id") AS delegations, (SELECT coalesce (sum (m."InputTokens"), 0) FROM "AskJoobyModelCall" m JOIN "AskJoobyRun" x ON x."Id" = m."AskJoobyRunId" WHERE x."Id" = root."Id" OR x."ParentAskJoobyRunId" = root."Id") AS input_tokens
FROM root
    )
SELECT 'tool calls' AS measure, min(tool_calls) AS min, percentile_cont(0.5) WITHIN
GROUP (ORDER BY tool_calls) AS median, percentile_cont(0.9) WITHIN
GROUP (ORDER BY tool_calls) AS p90, max (tool_calls) AS max, count (*) AS turns
FROM per_turn
UNION ALL
SELECT 'documentation searches',
       min(rag_searches),
       percentile_cont(0.5) WITHIN GROUP (ORDER BY rag_searches), percentile_cont(0.9) WITHIN
GROUP (ORDER BY rag_searches), max (rag_searches), count (*)
FROM per_turn
UNION ALL
SELECT 'delegations', min(delegations), percentile_cont(0.5) WITHIN GROUP (ORDER BY delegations), percentile_cont(0.9) WITHIN
GROUP (ORDER BY delegations), max (delegations), count (*)
FROM per_turn
UNION ALL
SELECT 'input tokens',
       min(input_tokens),
       percentile_cont(0.5) WITHIN GROUP (ORDER BY input_tokens), percentile_cont(0.9) WITHIN
GROUP (ORDER BY input_tokens), max (input_tokens), count (*)
FROM per_turn;

SELECT coalesce("PeakHealthEffortId"::text, 'not graded') AS peak_effort,
       coalesce("PeakHealthLevelId"::text, 'not graded')  AS peak_level,
       count(*)                                           AS turns
FROM "AskJoobyRun"
WHERE "ParentAskJoobyRunId" IS NULL
  AND "CreatedDate" > now() at time zone 'utc' - interval '30 days'
GROUP BY 1, 2
ORDER BY 1, 2;

SELECT "StopReasonId", count(*) AS turns
FROM "AskJoobyRun"
WHERE "ParentAskJoobyRunId" IS NULL
  AND "CreatedDate" > now() at time zone 'utc' - interval '30 days'
GROUP BY 1
ORDER BY 2 DESC;

SELECT e."KindId", count(*) AS events
FROM "AskJoobyTurnEvent" e
WHERE e."CreatedDate" > now() at time zone 'utc' - interval '30 days' AND e."KindId" IN (3, 4, 5, 6, 7, 10, 13, 16)
GROUP BY 1
ORDER BY 1;

SELECT coalesce(e."DetailJson"::jsonb ->> 'addresses', 'none') AS on_task_verdict, count(*) AS verdicts
FROM "AskJoobyTurnEvent" e
WHERE e."KindId" = 16
  AND e."CreatedDate" > now() at time zone 'utc' - interval '30 days'
GROUP BY 1
ORDER BY 2 DESC;

SELECT "SettingsStamp", count(*) AS turns
FROM "AskJoobyRun"
WHERE "ParentAskJoobyRunId" IS NULL
  AND "CreatedDate" > now() at time zone 'utc' - interval '30 days'
GROUP BY 1
ORDER BY 2 DESC;
