DO
$tmpl$
BEGIN
    IF
EXISTS (SELECT 1 FROM "DefaultVisualisationRegistry") THEN
        RETURN;
END IF;

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('c12462c4-a12c-299d-c373-c17698db7856', 'Executive.BoardComplianceOverview',
        'Executive: Board Compliance Overview',
        'One page for a board: the health of detection and case handling, the funnel from transactions to confirmed cases, monthly trends and the rules that moved most.',
        1, 12, 120, 120, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('01c46b2b-c452-b9fa-952f-fc2c9f98ba90',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bb827f2f-8fef-1836-67b7-71e578dd8d48',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.To', 'To', 'How many days before today the period ends. 0 means today.', 4,
        '0', 0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('52192b41-95b5-aa82-0cf6-f3cb2cb7cfb2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.AnalystHourlyCost', 'Analyst_Hourly_Cost',
        'The cost of one analyst hour, used to price the time spent on cases.', 3, '45', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f5186a47-e47c-63f2-7c85-90b8df3afc28',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.MinutesPerCase', 'Minutes_Per_Case',
        'The average minutes an analyst spends on a case, used to estimate analyst effort.', 3, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a66bf9d7-0512-b566-9fba-b009c8a2ebd7',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.HealthStrip', 'Health strip',
        'Headline measures of detection and case handling for the period, each with its movement against the prior period and a red, amber or green rating.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        a AS (
    SELECT count(*) FILTER (WHERE x."CreatedDate" >= w.f AND x."CreatedDate" < w.t) AS txns,
           count(*) FILTER (WHERE x."CreatedDate" >= w.f AND x."CreatedDate" < w.t AND x."ActivationRuleCount" > 0) AS alerts,
           count(*) FILTER (WHERE x."CreatedDate" >= pw.f AND x."CreatedDate" < pw.t) AS ptxns,
           count(*) FILTER (WHERE x."CreatedDate" >= pw.f AND x."CreatedDate" < pw.t AND x."ActivationRuleCount" > 0) AS palerts
    FROM "Archive" x CROSS JOIN w CROSS JOIN pw
    WHERE x."CreatedDate" >= pw.f AND x."CreatedDate" < w.t
),
        c AS (
    SELECT count(*) FILTER (WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS closed,
           count(*) FILTER (WHERE cs.closed AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t) AS pclosed,
           count(*) FILTER (WHERE cs.closed AND cs.fp AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS fp,
           count(*) FILTER (WHERE cs.closed AND cs.fp AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t) AS pfp,
           count(*) FILTER (WHERE cs.closed AND cs.resolution_target IS NOT NULL AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS targeted,
           count(*) FILTER (WHERE cs.closed AND cs.resolution_target IS NOT NULL AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t) AS ptargeted,
           count(*) FILTER (WHERE cs.closed AND cs.resolution_target IS NOT NULL AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t AND extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 60 > cs.resolution_target) AS breach,
           count(*) FILTER (WHERE cs.closed AND cs.resolution_target IS NOT NULL AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t AND extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 60 > cs.resolution_target) AS pbreach,
           percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 86400.0) FILTER (WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS med_days,
           percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 86400.0) FILTER (WHERE cs.closed AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t) AS pmed_days,
           count(*) FILTER (WHERE cs.closed AND cs."ClosedReasonId" = 5 AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS reported,
           count(*) FILTER (WHERE cs.closed AND cs."ClosedReasonId" = 5 AND cs."ClosedDate" >= pw.f AND cs."ClosedDate" < pw.t) AS preported,
           count(*) FILTER (WHERE cs."CreatedDate" < w.f AND (NOT cs.closed OR cs."ClosedDate" >= w.f)) AS open_start,
           count(*) FILTER (WHERE NOT cs.closed) AS open_now
    FROM cs CROSS JOIN w CROSS JOIN pw
),
        ap AS (
    SELECT count(*) AS pending FROM "EntityAnalysisModelActivationRule" r
    WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
      AND NOT EXISTS (SELECT 1 FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = 16 AND e."EntityId" = r."Id" AND e."EntityVersion" = r."Version" AND e."StateId" = 1)
),
        kpi AS (
    SELECT 1 AS ord, 'Alerts' AS label, a.alerts::numeric AS cur, a.palerts::numeric AS prior, 'n' AS kind,
           CASE WHEN a.palerts = 0 THEN 'N' WHEN a.alerts > a.palerts * 1.5 THEN 'R' WHEN a.alerts > a.palerts * 1.25 THEN 'A' ELSE 'G' END AS rag,
           'transactions that fired a rule' AS note FROM a
    UNION ALL SELECT 2, 'False-positive rate', c.fp::numeric / NULLIF(c.closed, 0), c.pfp::numeric / NULLIF(c.pclosed, 0), 'p',
           CASE WHEN c.closed = 0 THEN 'N' WHEN c.fp::numeric / c.closed > 0.85 THEN 'R' WHEN c.fp::numeric / c.closed > 0.70 THEN 'A' ELSE 'G' END,
           'of ' || c.closed || ' closed cases' FROM c
    UNION ALL SELECT 3, 'Median days to close', c.med_days::numeric, c.pmed_days::numeric, 'd',
           CASE WHEN c.med_days IS NULL THEN 'N' WHEN c.med_days > 3 THEN 'R' WHEN c.med_days > 2 THEN 'A' ELSE 'G' END, 'closed in the window' FROM c
    UNION ALL SELECT 4, 'Open backlog', c.open_now::numeric, c.open_start::numeric, 'n',
           CASE WHEN c.open_now > 100 THEN 'R' WHEN c.open_now > 50 THEN 'A' ELSE 'G' END, 'open now against open at the start' FROM c
    UNION ALL SELECT 5, 'Resolution target breached', c.breach::numeric / NULLIF(c.targeted, 0), c.pbreach::numeric / NULLIF(c.ptargeted, 0), 'p',
           CASE WHEN c.targeted = 0 THEN 'N' WHEN c.breach::numeric / c.targeted > 0.25 THEN 'R' WHEN c.breach::numeric / c.targeted > 0.10 THEN 'A' ELSE 'G' END,
           'of closed cases with a target' FROM c
    UNION ALL SELECT 6, 'Reported', c.reported::numeric, c.preported::numeric, 'n', 'N', 'closed as suspicion confirmed and reported' FROM c
    UNION ALL SELECT 7, 'Rule changes awaiting approval', ap.pending::numeric, NULL, 'n', CASE WHEN ap.pending = 0 THEN 'G' WHEN ap.pending > 2 THEN 'R' ELSE 'A' END, 'live rule versions without an approval' FROM ap
    UNION ALL SELECT 8, 'Alerts per 1,000 transactions', a.alerts * 1000.0 / NULLIF(a.txns, 0), a.palerts * 1000.0 / NULLIF(a.ptxns, 0), 'd',
           CASE WHEN a.txns = 0 THEN 'N' WHEN a.alerts * 1000.0 / a.txns > 120 THEN 'R' WHEN a.alerts * 1000.0 / a.txns > 90 THEN 'A' ELSE 'G' END, 'alert rate' FROM a
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 12, 2, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.HealthStrip'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('207c6f78-1c63-ac6b-ca66-2c7c8fdf7746',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.DetectionFunnel', 'Detection funnel',
        'How many transactions became alerts, cases and confirmed cases in the period.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        t AS (SELECT count(*) AS n FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t),
        al AS (SELECT a."EntityAnalysisModelInstanceEntryGuid" AS g FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t AND a."ActivationRuleCount" > 0),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        cohort AS (SELECT cs.* FROM cs JOIN al ON al.g = cs.entry_guid)
SELECT 'Transactions' AS "Stage", t.n AS "Count" FROM t
UNION ALL SELECT 'Alerts', count(*) FROM al
UNION ALL SELECT 'Cases opened', count(*) FROM cohort
UNION ALL SELECT 'Closed', count(*) FILTER (WHERE closed) FROM cohort
UNION ALL SELECT 'Confirmed', count(*) FILTER (WHERE closed AND confirmed) FROM cohort
UNION ALL SELECT 'Reported', count(*) FILTER (WHERE closed AND "ClosedReasonId" = 5) FROM cohort ORDER BY "Count" DESC,
        "Stage" $cmd$, 20, 0, 4, 3, NULL, NULL, 20, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.DetectionFunnel'), 'Stage', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.DetectionFunnel'), 'Count', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8ec03869-1852-0e41-5f19-79a7cadce683',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth',
        'Alerts, cases and false-positive rate by month',
        'Alerts raised, cases opened and the share of closed cases that were false positives, by month.',
        $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        (SELECT count(*)
         FROM "Archive" a
         WHERE a."CreatedDate" >= m.ms
           AND a."CreatedDate" < m.ms + interval '1 month' AND a."ActivationRuleCount" > 0) AS "Alerts",
       (SELECT count(*) FROM cs WHERE cs."CreatedDate" >= m.ms AND cs."CreatedDate" < m.ms + interval '1 month') AS "Cases opened",
       (SELECT round(100.0 * count(*) FILTER (WHERE cs.fp) / NULLIF(count(*), 0), 1) FROM cs WHERE cs.closed AND cs."ClosedDate" >= m.ms AND cs."ClosedDate" < m.ms + interval '1 month') AS "False-positive rate %"
FROM m
ORDER BY m.ms$cmd$, 30, 1, 8, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth'), 'Alerts', 2, 2, 2,
        1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth'), 'Cases opened', 2,
        3, 2, 2, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.AlertsCasesAndFalsePositiveRateByMonth'),
        'False-positive rate %', 3, 4, 27, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0ec2062c-bdd4-0f11-4400-8dc3c64240e0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.BacklogByMonth', 'Backlog by month',
        'Cases opened and closed in each month and how many were still open at month end.',
        $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        (SELECT count(*) FROM cs WHERE cs."CreatedDate" >= m.ms AND cs."CreatedDate" < m.ms + interval '1 month') AS "Opened",
       (SELECT count(*) FROM cs WHERE cs.closed AND cs."ClosedDate" >= m.ms AND cs."ClosedDate" < m.ms + interval '1 month') AS "Closed",
       (SELECT count(*) FROM cs WHERE cs."CreatedDate" < m.ms + interval '1 month' AND (NOT cs.closed OR cs."ClosedDate" >= m.ms + interval '1 month')) AS "Open at month end"
FROM m
ORDER BY m.ms$cmd$, 40, 0, 6, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.BacklogByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.BacklogByMonth'), 'Opened', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.BacklogByMonth'), 'Closed', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.BacklogByMonth'), 'Open at month end', 2, 4, 26, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('428d84ec-b8db-7cf7-aa33-863c5b714a0c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.OutcomeMixByMonth', 'Outcome mix by month',
        'How the cases closed in each month were decided.',
        $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", CASE cs."ClosedReasonId"
                                                           WHEN 1 THEN 'False positive: known activity'
                                                           WHEN 2 THEN 'False positive: rule too broad'
                                                           WHEN 3 THEN 'Duplicate'
                                                           WHEN 4 THEN 'Insufficient evidence'
                                                           WHEN 5 THEN 'Suspicion confirmed and reported'
                                                           WHEN 6 THEN 'Fraud confirmed'
                                                           WHEN 7 THEN 'Customer explained'
                                                           WHEN 8 THEN 'Other'
                                                           ELSE 'No reason recorded' END AS "Outcome", count(*) AS "Cases"
FROM m JOIN cs ON cs.closed AND cs."ClosedDate" >= m.ms AND cs."ClosedDate" < m.ms + interval '1 month'
GROUP BY m.ms, 2 ORDER BY m.ms, 2$cmd$, 50, 0, 6, 3, NULL, NULL, 5, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.OutcomeMixByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.OutcomeMixByMonth'), 'Outcome', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.OutcomeMixByMonth'), 'Cases', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('c2be3759-4421-697b-20c2-048a48da4c4e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.EfficiencyScorecard', 'Efficiency scorecard',
        'Measures of analyst effort and efficiency, priced with the hourly cost and minutes per case you supply.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        a AS (
    SELECT count(*) FILTER (WHERE x."CreatedDate" >= w.f AND x."CreatedDate" < w.t) AS txns,
           count(*) FILTER (WHERE x."CreatedDate" >= w.f AND x."CreatedDate" < w.t AND x."ActivationRuleCount" > 0) AS alerts
    FROM "Archive" x CROSS JOIN w WHERE x."CreatedDate" >= w.f AND x."CreatedDate" < w.t
),
        c AS (
    SELECT count(*) FILTER (WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t) AS opened,
           count(*) FILTER (WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS closed,
           count(*) FILTER (WHERE cs.closed AND cs.confirmed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS confirmed
    FROM cs CROSS JOIN w
),
        tr AS (
    SELECT count(*) FILTER (WHERE e."CaseEventTypeId" = 30) AS accepted, count(*) FILTER (WHERE e."CaseEventTypeId" = 31) AS overridden
    FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" IN (30, 31) AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t
),
        kpi AS (
    SELECT 1 AS ord, 'Estimated cost per alert' AS label, (c.opened::numeric / NULLIF(a.alerts, 0)) * @Minutes_Per_Case * @Analyst_Hourly_Cost / 60.0 AS cur, NULL::numeric AS prior, 'm' AS kind, 'N' AS rag,
           'investigation effort only, from the two cost parameters' AS note FROM a, c
    UNION ALL SELECT 2, 'Estimated cost per confirmed case', c.closed * @Minutes_Per_Case * @Analyst_Hourly_Cost / 60.0 / NULLIF(c.confirmed, 0), NULL, 'm', 'N', 'all closed effort over confirmed cases' FROM c
    UNION ALL SELECT 3, 'Alerts per 1,000 transactions', a.alerts * 1000.0 / NULLIF(a.txns, 0), NULL, 'd', 'N', 'alert rate' FROM a
    UNION ALL SELECT 4, 'Triage recommendations accepted', tr.accepted::numeric / NULLIF(tr.accepted + tr.overridden, 0), NULL, 'p',
           CASE WHEN tr.accepted + tr.overridden = 0 THEN 'N' WHEN tr.accepted::numeric / (tr.accepted + tr.overridden) < 0.6 THEN 'R' WHEN tr.accepted::numeric / (tr.accepted + tr.overridden) < 0.8 THEN 'A' ELSE 'G' END,
           'of ' || (tr.accepted + tr.overridden) || ' decided' FROM tr
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 60, 0, 12, 1, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.EfficiencyScorecard'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2cdb68a1-0278-38e4-e69b-f87df1f13fbc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.BoardComplianceOverview'),
        'Executive.BoardComplianceOverview.LargestMovementsByRule', 'Largest movements by rule',
        'The rules whose alert volume changed most against the prior period.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        ar AS (
    SELECT x."CreatedDate", k.rule_name, (x."CreatedDate" >= w.f) AS is_current
    FROM "Archive" x CROSS JOIN w CROSS JOIN pw
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(x."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE x."ActivationRuleCount" > 0 AND x."CreatedDate" >= pw.f AND x."CreatedDate" < w.t
)
SELECT ar.rule_name AS "Rule",
        count(*) FILTER (WHERE ar.is_current) AS "Alerts",
        count(*) FILTER (WHERE NOT ar.is_current) AS "Prior alerts",
        count(*) FILTER (WHERE ar.is_current) - count(*) FILTER (WHERE NOT ar.is_current) AS "Change",
        round(100.0 * (count(*) FILTER (WHERE ar.is_current) - count(*) FILTER (WHERE NOT ar.is_current)) /
              NULLIF(count(*) FILTER(WHERE NOT ar.is_current), 0), 0) AS "Change %"
FROM ar GROUP BY ar.rule_name
ORDER BY abs(count(*) FILTER (WHERE ar.is_current) - count(*) FILTER (WHERE NOT ar.is_current)) DESC,
        ar.rule_name LIMIT 15$cmd$, 70, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.LargestMovementsByRule'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.LargestMovementsByRule'), 'Alerts', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.LargestMovementsByRule'), 'Prior alerts', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.LargestMovementsByRule'), 'Change', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.BoardComplianceOverview.LargestMovementsByRule'), 'Change %', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('177f529e-53e7-a141-0043-3496fd8a4b65', 'Executive.SLAAndBottlenecks', 'Executive: SLA and Bottlenecks',
        'Where cases wait: ageing by status, response times against targets, targets missed, time in each status, queues by assignee and the deadlines falling due.',
        1, 12, 120, 120, 2, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2a6ee6ae-8a8c-aca1-8c19-b95e01be4e48',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8fbe9fd5-f920-a5e7-6665-1b259911ec5c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9b1a43bb-e6cd-a7f4-355b-c68ac7252795',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.WatchList', 'Watch list',
        'The service level measures that most need attention now, each with a red, amber or green rating.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        last_touch AS (
    SELECT e."CaseId", max(e."CreatedDate") AS last_event FROM "CaseEvent" e WHERE e."CaseEventTypeId" NOT IN (16) GROUP BY e."CaseId"
),
        lg AS (SELECT count(*) AS n FROM "Case" c WHERE c."LegalHold" = 1),
        ph AS (SELECT count(*) AS n FROM "Case" c WHERE c."Diary" = 1 AND c."DiaryTypeId" = 4 AND c."ClosedStatusId" IS DISTINCT FROM 3),
        dd AS (SELECT count(*) AS n FROM "Case" c WHERE c."ClosedStatusId" IS DISTINCT FROM 3 AND c."RiskNextDeadlineDate" IS NOT NULL AND c."RiskNextDeadlineDate" < (now() at time zone 'utc') + interval '7 days'),
        un AS (SELECT count(*) AS n FROM cs LEFT JOIN last_touch lt ON lt."CaseId" = cs."Id" WHERE NOT cs.closed AND coalesce(lt.last_event, cs."CreatedDate") < (now() at time zone 'utc') - interval '7 days'),
        kpi AS (
    SELECT 1 AS ord, 'Untouched for 7 days' AS label, un.n::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, CASE WHEN un.n = 0 THEN 'G' WHEN un.n > 10 THEN 'R' ELSE 'A' END AS rag, 'open cases with no activity' AS note FROM un
    UNION ALL SELECT 2, 'Deadlines due in 7 days', dd.n::numeric, NULL, 'n', CASE WHEN dd.n = 0 THEN 'G' WHEN dd.n > 15 THEN 'R' ELSE 'A' END, 'open cases at or past their deadline' FROM dd
    UNION ALL SELECT 3, 'Payment holds in force', ph.n::numeric, NULL, 'n', 'N', 'open cases holding a payment' FROM ph
    UNION ALL SELECT 4, 'Legal holds in force', lg.n::numeric, NULL, 'n', 'N', 'cases kept beyond retention' FROM lg
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 12, 1, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Ord', 2, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Label', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Display', 1, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Arrow', 1, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Change', 1, 5, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Rag', 1, 6, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.WatchList'), 'Note', 1, 7, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('05685dd0-b952-1e86-376a-533f139d9e7d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.OpenCasesByAgeAndStatus', 'Open cases by age and status',
        'Open cases grouped by how long they have been open and the status they are in.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        op AS (
    SELECT coalesce(cs.status_name, 'Unknown') AS status_name,
           CASE WHEN (now() at time zone 'utc') - cs."CreatedDate" < interval '24 hours' THEN '1: under 24 hours'
                WHEN (now() at time zone 'utc') - cs."CreatedDate" < interval '3 days' THEN '2: 1 to 3 days'
                WHEN (now() at time zone 'utc') - cs."CreatedDate" < interval '7 days' THEN '3: 3 to 7 days'
                ELSE '4: over 7 days' END AS bucket
    FROM cs WHERE NOT cs.closed
)
SELECT op.status_name AS "Status", op.bucket AS "Age", count(*) AS "Cases" FROM op GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 20,
        0, 6, 3, NULL, NULL, 4, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.OpenCasesByAgeAndStatus'), 'Status', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.OpenCasesByAgeAndStatus'), 'Age', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.OpenCasesByAgeAndStatus'), 'Cases', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b347e66c-a912-1bff-0f67-8d9945466321',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.ResponseTimesAgainstTargets', 'Response times against targets',
        'Typical time to act on a case compared with the target for each measure.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        ev AS (
    SELECT e."CaseId", min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" = 4) AS first_view,
           min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" IN (6, 14)) AS owned
    FROM "CaseEvent" e WHERE e."CaseEventTypeId" IN (4, 6, 14) GROUP BY e."CaseId"
),
        x AS (
    SELECT extract(epoch FROM (ev.first_view - cs."CreatedDate")) / 60 AS fv, extract(epoch FROM (ev.owned - cs."CreatedDate")) / 60 AS ow,
           CASE WHEN cs.closed THEN extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 60 END AS res,
           cs.first_view_target, cs.ownership_target, cs.resolution_target
    FROM cs JOIN ev ON ev."CaseId" = cs."Id" CROSS JOIN w WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t
)
SELECT t.label AS "Measure", round(t.val::numeric, 0) AS "Minutes", round(t.target::numeric, 0) AS "Target"
FROM (
    SELECT 1 AS o, 'First view, median' AS label, percentile_cont(0.5) WITHIN GROUP (ORDER BY fv) AS val, avg(first_view_target) AS target FROM x
    UNION ALL SELECT 2, 'First view, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY fv), avg(first_view_target) FROM x
    UNION ALL SELECT 3, 'Ownership, median', percentile_cont(0.5) WITHIN GROUP (ORDER BY ow), avg(ownership_target) FROM x
    UNION ALL SELECT 4, 'Ownership, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY ow), avg(ownership_target) FROM x
    UNION ALL SELECT 5, 'Resolution, median', percentile_cont(0.5) WITHIN GROUP (ORDER BY res), avg(resolution_target) FROM x
    UNION ALL SELECT 6, 'Resolution, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY res), avg(resolution_target) FROM x
) t WHERE t.val IS NOT NULL ORDER BY t.o$cmd$, 30, 1, 6, 3, NULL, NULL, 24, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ResponseTimesAgainstTargets'), 'Measure', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ResponseTimesAgainstTargets'), 'Minutes', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ResponseTimesAgainstTargets'), 'Target', 3, 3, 23, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('de597fc8-1400-7486-3d45-1c04bf5d2d90',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.TargetsMissedByMonth', 'Targets missed by month',
        'Cases that missed a service level target in each month.',
        $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        ev AS (
    SELECT e."CaseId", min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" = 4) AS first_view,
           min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" IN (6, 14)) AS owned
    FROM "CaseEvent" e WHERE e."CaseEventTypeId" IN (4, 6, 14) GROUP BY e."CaseId"
),
        x AS (
    SELECT cs."CreatedDate", extract(epoch FROM (ev.first_view - cs."CreatedDate")) / 60 > cs.first_view_target AS b_fv,
           extract(epoch FROM (ev.owned - cs."CreatedDate")) / 60 > cs.ownership_target AS b_ow,
           CASE WHEN cs.closed THEN extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 60 > cs.resolution_target
                ELSE extract(epoch FROM ((now() at time zone 'utc') - cs."CreatedDate")) / 60 > cs.resolution_target END AS b_res
    FROM cs LEFT JOIN ev ON ev."CaseId" = cs."Id"
)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", d.dimension AS "Target missed",
        count(*) FILTER (WHERE (d.dimension = 'First view' AND x.b_fv) OR (d.dimension = 'Ownership' AND x.b_ow) OR (d.dimension = 'Resolution' AND x.b_res)) AS "Cases"
FROM m CROSS JOIN (VALUES ('First view'), ('Ownership'), ('Resolution')) AS d(dimension)
JOIN x ON x."CreatedDate" >= m.ms AND x."CreatedDate" < m.ms + interval '1 month'
GROUP BY m.ms, d.dimension ORDER BY m.ms, d.dimension$cmd$, 40, 0, 6, 3, NULL, NULL, 3, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TargetsMissedByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TargetsMissedByMonth'), 'Target missed', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TargetsMissedByMonth'), 'Cases', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6a602d3f-6fbc-3a1b-5d0e-e432783155fb',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.TimeInEachStatus', 'Time in each status',
        'The spread of time cases spend in each status: minimum, quartiles and maximum.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        mv AS (
    SELECT e."CaseId", e."CreatedDate", e."Before",
           e."CreatedDate" - coalesce(lag(e."CreatedDate") OVER (PARTITION BY e."CaseId" ORDER BY e."CreatedDate"), c."CreatedDate") AS dwell
    FROM "CaseEvent" e JOIN "Case" c ON c."Id" = e."CaseId"
    WHERE e."CaseEventTypeId" IN (9, 17)
),
        st AS (SELECT s."Guid"::text AS guid, s."Name" FROM "CaseWorkflowStatus" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL))
SELECT st."Name" AS "Status",
        round(min(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS "Minimum",
        round((percentile_cont(0.25) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "First quartile",
        round((percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "Median",
        round((percentile_cont(0.75) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "Third quartile",
        round(max(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS "Maximum"
FROM mv CROSS JOIN w JOIN st ON st.guid = mv."Before"
WHERE mv."CreatedDate" >= w.f AND mv."CreatedDate" < w.t
GROUP BY st."Name" ORDER BY st."Name"$cmd$, 50, 1, 6, 3, NULL, NULL, 17, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'Status', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'Minimum', 3, 2, 11, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'First quartile', 3, 3, 12, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'Median', 3, 4, 13, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'Third quartile', 3, 5, 14, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.TimeInEachStatus'), 'Maximum', 3, 6, 15, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8506286c-e903-8104-93d9-7814181ea554',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.QueueByAssignee', 'Queue by assignee',
        'Open cases by assignee, how many are over target and how long the oldest has waited.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        op AS (
    SELECT coalesce(cs."LockedUser", 'Unassigned') AS who, cs."CreatedDate", cs.resolution_target
    FROM cs WHERE NOT cs.closed
)
SELECT op.who AS "Assignee", count(*) AS "Open",
        count(*) FILTER (WHERE op.resolution_target IS NOT NULL AND extract(epoch FROM ((now() at time zone 'utc') - op."CreatedDate")) / 60 > op.resolution_target) AS "Over target",
        round(max(extract(epoch FROM ((now() at time zone 'utc') - op."CreatedDate")) / 3600)::numeric,
              0) AS "Oldest hours",
        CASE
            WHEN count(*) FILTER (WHERE op.resolution_target IS NOT NULL AND extract(epoch FROM ((now() at time zone 'utc') - op."CreatedDate")) / 60 > op.resolution_target) > 3 THEN 'R'
            WHEN count(*) FILTER (WHERE op.resolution_target IS NOT NULL AND extract(epoch FROM ((now() at time zone 'utc') - op."CreatedDate")) / 60 > op.resolution_target) > 0 THEN 'A'
            ELSE 'G' END AS "Rag"
FROM op GROUP BY op.who ORDER BY 3 DESC, 2 DESC$cmd$, 60, 1, 6, 3, NULL, NULL, 29, $tt$ < table class="table table-sm w-full">
            <thead><tr><th>Assignee</th><th> Open </th><th>Over target</th><th>Oldest (hours)</th><th>Status</th></tr></thead>
            <tbody>
            <tr v- for ="row in rows">
            <td>[@row.Assignee@]</td>
            <td class="tabular-nums">[@row.Open@]</td>
            <td class="tabular-nums">[@row['Over target']@]</td>
            <td class="tabular-nums">[@row['Oldest hours']@]</td>
            <td><span class="badge badge-sm [@row.Rag == 'R' ? 'badge-error' : row.Rag == 'A' ? 'badge-warning' : 'badge-success'@]">[@row.Rag == 'R' ? 'Behind' : row.Rag == 'A' ? 'At risk' : 'On track'@]</span></td>
            </tr>
            </tbody>
            </ table >$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.QueueByAssignee'), 'Assignee', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.QueueByAssignee'), 'Open', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.QueueByAssignee'), 'Over target', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.QueueByAssignee'), 'Oldest hours', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.QueueByAssignee'), 'Rag', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e80f1320-3fb3-f17a-8608-5088fcda9b76',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.ClosuresByAnalystByWeek', 'Closures by analyst by week',
        'Cases each analyst closed in each week.',
        $cmd$WITH wk AS (SELECT generate_series(date_trunc('week', now() at time zone 'utc') - interval '11 weeks', date_trunc('week', now() at time zone 'utc'), interval '1 week') AS ws),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT coalesce(cs."ClosedUser", 'Unknown') AS "Analyst", to_char(wk.ws, 'IYYY-"W"IW') AS "Week", count(*) AS "Closed"
FROM wk JOIN cs ON cs.closed AND cs."ClosedDate" >= wk.ws AND cs."ClosedDate" < wk.ws + interval '1 week'
WHERE cs."ClosedUser" IS NOT NULL
GROUP BY 1, wk.ws ORDER BY wk.ws, 1$cmd$, 70, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator',
        0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ClosuresByAnalystByWeek'), 'Analyst', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ClosuresByAnalystByWeek'), 'Week', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ClosuresByAnalystByWeek'), 'Closed', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d4138760-0ec0-0fe1-9c69-dab067d4ac9d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.AutomaticEscalationsByMonth', 'Automatic escalations by month',
        'Cases the workflow escalated automatically in each month.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", count(e."Id") AS "Automatic escalations"
FROM m LEFT JOIN "CaseEvent" e ON e."CaseEventTypeId" = 17 AND e."CreatedDate" >= m.ms AND e."CreatedDate" < m.ms + interval '1 month'
GROUP BY m.ms ORDER BY m.ms$cmd$, 80, 0, 6, 2, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.AutomaticEscalationsByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.AutomaticEscalationsByMonth'), 'Automatic escalations', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4ffe98f6-08ca-e1b3-7880-ee9fbc450918',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.ChecklistGatesAndSLABreachesByMonth', 'Checklist gates and SLA breaches by month',
        'Checklist gates that blocked cases and service level breaches, by month.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        CASE e."CaseEventTypeId"
            WHEN 26 THEN 'Gate blocked'
            WHEN 27 THEN 'Gate overridden'
            ELSE 'SLA breached' END AS "Event", count(*) AS "Count"
FROM m JOIN "CaseEvent" e ON e."CaseEventTypeId" IN (26, 27, 28) AND e."CreatedDate" >= m.ms AND e."CreatedDate" < m.ms + interval '1 month'
GROUP BY m.ms, e."CaseEventTypeId" ORDER BY m.ms, 2$cmd$, 90, 0, 6, 2, NULL, NULL, 3, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ChecklistGatesAndSLABreachesByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ChecklistGatesAndSLABreachesByMonth'), 'Event', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.ChecklistGatesAndSLABreachesByMonth'), 'Count', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1f75aefe-05f0-e65a-d664-194b80df1beb',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.SLAAndBottlenecks'),
        'Executive.SLAAndBottlenecks.DeadlinesFallingDue', 'Deadlines falling due',
        'Open cases with the nearest deadlines, with the hours remaining.', $cmd$SELECT c."Id" AS "Case",
        c."CaseKeyValue" AS "Key", coalesce(st."Name", 'Unknown') AS "Status", c."RiskNextDeadlineDate" AS "Deadline",
        round(extract(epoch FROM (c."RiskNextDeadlineDate" - (now() at time zone 'utc'))) /
              3600)::integer AS "Hours remaining",
        coalesce(c."LockedUser", 'Unassigned') AS "Assignee",
        CASE c."RiskLaneId"
            WHEN 1 THEN 'Live money'
            WHEN 2 THEN 'Mandatory'
            WHEN 3 THEN 'Deadline near'
            ELSE 'Standard' END AS "Lane"
FROM "Case" c
LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
WHERE c."ClosedStatusId" IS DISTINCT FROM 3 AND c."RiskNextDeadlineDate" IS NOT NULL AND c."RiskNextDeadlineDate" < (now() at time zone 'utc') + interval '7 days'
ORDER BY c."RiskNextDeadlineDate" LIMIT 200$cmd$, 100, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Case', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Key', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Status', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Deadline', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Hours remaining', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Assignee', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.SLAAndBottlenecks.DeadlinesFallingDue'), 'Lane', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('0feda2a0-bea4-0082-1842-88fa3397c959', 'Executive.DetectionEffectivenessAndGeography',
        'Executive: Detection Effectiveness and Geography',
        'How well detection works: hit and confirmed rates by rule, alert volume, confirmed value by typology, response elevation and a review of every rule.',
        1, 12, 120, 120, 3, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('25348855-80a8-bfb3-9b3d-71ed8aa85410',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.From', 'From', 'How many days before today the period starts.', 4,
        '90', 0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ad9541a1-275c-e69e-1a37-d4deb51a98f2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.To', 'To',
        'How many days before today the period ends. 0 means today.', 4, '0', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d9eee46b-1790-6389-fca2-2416bca4a1dc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.DetectionSummary', 'Detection summary',
        'Headline measures of detection for the period, each with a red, amber or green rating.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        ar AS (
    SELECT k.rule_name, a."EntityAnalysisModelInstanceEntryGuid" AS g, a."CreatedDate", a."ResponseElevation"
    FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)),
        per AS (
    SELECT ar.rule_name, count(*) AS alerts, count(cs."Id") AS cases, count(*) FILTER (WHERE cs.closed) AS closed,
           count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS confirmed, count(*) FILTER (WHERE cs.closed AND cs.fp) AS fp
    FROM ar LEFT JOIN cs ON cs.entry_guid = ar.g GROUP BY ar.rule_name
),
        al AS (SELECT count(*) AS alerts FROM "Archive" a CROSS JOIN w WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t),
        rv AS (SELECT count(*) AS reviewed FROM "Archive" a CROSS JOIN w JOIN cs ON cs.entry_guid = a."EntityAnalysisModelInstanceEntryGuid" WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t),
        kpi AS (
    SELECT 1 AS ord, 'Live rules' AS label, count(*)::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, 'N' AS rag, 'active and not in shadow' AS note FROM rl WHERE rl."Active" = 1 AND coalesce(rl."Shadow", 0) = 0
    UNION ALL SELECT 2, 'Shadow rules', count(*)::numeric, NULL, 'n', 'N', 'recording matches only' FROM rl WHERE rl."Shadow" = 1
    UNION ALL SELECT 3, 'Alerts that opened a case', rv.reviewed::numeric / NULLIF(al.alerts, 0), NULL, 'p', CASE WHEN al.alerts = 0 THEN 'N' WHEN rv.reviewed::numeric / al.alerts < 0.7 THEN 'A' ELSE 'G' END, 'of ' || al.alerts || ' alerts' FROM al, rv
    UNION ALL SELECT 4, 'Rules never confirmed', count(*)::numeric, NULL, 'n', CASE WHEN count(*) = 0 THEN 'G' ELSE 'A' END, 'alerts closed with no confirmed outcome' FROM per WHERE per.closed > 0 AND per.confirmed = 0
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 12, 1, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.DetectionSummary'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b85b5e81-bff8-8e91-0713-4cc9f3b14b81',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule',
        'Hit rate against confirmed rate by rule',
        'For each rule, how often it fires against how often its alerts are confirmed.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        ar AS (
    SELECT k.rule_name, a."EntityAnalysisModelInstanceEntryGuid" AS g, a."CreatedDate", a."ResponseElevation"
    FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        per AS (
    SELECT ar.rule_name, count(*) AS alerts, count(cs."Id") AS cases, count(*) FILTER (WHERE cs.closed) AS closed,
           count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS confirmed, count(*) FILTER (WHERE cs.closed AND cs.fp) AS fp
    FROM ar LEFT JOIN cs ON cs.entry_guid = ar.g GROUP BY ar.rule_name
),
        tx AS (SELECT count(*) AS n FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t)
SELECT per.rule_name AS "Rule", round(100.0 * per.alerts / NULLIF(tx.n, 0), 2) AS "Hit rate %",
        round(100.0 * per.confirmed / NULLIF(per.closed, 0), 1) AS "Confirmed rate %", per.cases AS "Cases"
FROM per CROSS JOIN tx WHERE per.closed > 0 ORDER BY 1$cmd$, 20, 1, 6, 3, NULL, NULL, 13, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule'), 'Rule', 1, 1,
        3, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule'), 'Hit rate %',
        3, 2, 4, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule'),
        'Confirmed rate %', 3, 3, 5, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.HitRateAgainstConfirmedRateByRule'), 'Cases', 2, 4,
        6, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b1bffcdc-37b8-2d0e-50ab-e2524fc81925',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.AlertVolumeByRuleAndMonth', 'Alert volume by rule and month',
        'Alerts raised by each rule in each month.', $cmd$SELECT k.rule_name AS "Rule",
        to_char(date_trunc('month', a."CreatedDate"), 'YYYY-MM') AS "Month", count(*) AS "Alerts"
FROM "Archive" a
CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months')
GROUP BY k.rule_name, date_trunc('month', a."CreatedDate") ORDER BY date_trunc('month', a."CreatedDate"),
        k.rule_name$cmd$, 30, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.AlertVolumeByRuleAndMonth'), 'Rule', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.AlertVolumeByRuleAndMonth'), 'Month', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.AlertVolumeByRuleAndMonth'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9f2a3415-037f-2193-3f6c-508efdb599f1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.ConfirmedValueByTypologyAndMonth',
        'Confirmed value by typology and month', 'The value of confirmed cases by typology, by month.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        csj AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Typology",
        to_char(date_trunc('month', cs."ClosedDate"), 'YYYY-MM') AS "Month",
        round(sum(coalesce(cs."RiskValue", 0))::numeric, 0) AS "Confirmed value"
FROM csj cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid
WHERE cs.closed AND cs.confirmed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t
GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 40, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ConfirmedValueByTypologyAndMonth'), 'Typology', 1,
        1, 24, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ConfirmedValueByTypologyAndMonth'), 'Month', 1, 2,
        25, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ConfirmedValueByTypologyAndMonth'),
        'Confirmed value', 3, 3, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1587819e-f463-526a-f8b2-69b9e9db5616',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.ResponseElevationOfAlerts', 'Response elevation of alerts',
        'The spread of response elevation across alerts, as a histogram.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT a."ResponseElevation" AS "Response elevation"
FROM "Archive" a CROSS JOIN w
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t ORDER BY 1 LIMIT 5000$cmd$, 60,
        0, 4, 2, NULL, NULL, 14, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ResponseElevationOfAlerts'), 'Response elevation',
        3, 1, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6241d80c-b6c6-5cf2-a3c9-913934369037',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules', 'Shadow rules against live rules',
        'How much the shadow rules overlap with live rules and what they would add.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        sh AS (
    SELECT k.rule_name, (a."ActivationRuleCount" > 0) AS live
    FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'shadowActivation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
)
SELECT sh.rule_name AS "Shadow rule", count(*) AS "Matches",
        count(*) FILTER (WHERE sh.live) AS "Also alerted by a live rule",
        count(*) FILTER (WHERE NOT sh.live) AS "Net new", round(100.0 * count(*) FILTER (WHERE sh.live) / count(*), 1) AS "Overlap %"
FROM sh GROUP BY sh.rule_name ORDER BY 2 DESC LIMIT 500$cmd$, 70, 1, 8, 2, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules'), 'Shadow rule', 1, 1,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules'), 'Matches', 2, 2,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules'),
        'Also alerted by a live rule', 2, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules'), 'Net new', 2, 4,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.ShadowRulesAgainstLiveRules'), 'Overlap %', 3, 5,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('348ca4f8-ef9c-4be4-4d22-6812e3cbb6bf',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.RuleReview', 'Rule review',
        'Each rule with its alerts, cases and confirmations, and a finding on whether it needs review.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        ar AS (
    SELECT k.rule_name, a."EntityAnalysisModelInstanceEntryGuid" AS g, a."CreatedDate", a."ResponseElevation"
    FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)),
        per AS (
    SELECT ar.rule_name, count(*) AS alerts, count(cs."Id") AS cases, count(*) FILTER (WHERE cs.closed) AS closed,
           count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS confirmed, count(*) FILTER (WHERE cs.closed AND cs.fp) AS fp
    FROM ar LEFT JOIN cs ON cs.entry_guid = ar.g GROUP BY ar.rule_name
)
SELECT rl."Name" AS "Rule",
        CASE WHEN rl."Shadow" = 1 THEN 'Shadow' WHEN rl."Active" = 1 THEN 'Live' ELSE 'Inactive' END AS "State",
        coalesce(per.alerts, 0) AS "Alerts", coalesce(per.cases, 0) AS "Cases", coalesce(per.closed, 0) AS "Closed",
        coalesce(per.confirmed, 0) AS "Confirmed",
        CASE
            WHEN rl."Shadow" = 1 THEN 'Shadow rule: matches are recorded and have no effect'
            WHEN coalesce(per.alerts, 0) = 0 THEN 'No alerts in the window'
            WHEN rl."EnableCaseWorkflow" IS DISTINCT FROM 1 THEN 'Opens no cases'
            WHEN coalesce (per.closed, 0) > 0 AND coalesce (per.confirmed, 0) = 0 THEN 'Never confirmed'
            ELSE 'Producing confirmed outcomes' END AS "Finding"
            FROM rl LEFT JOIN per ON per.rule_name = rl."Name"
            ORDER BY 7, 1 LIMIT 500$cmd$, 80, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'State', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Alerts', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Cases', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Closed', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Confirmed', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.RuleReview'), 'Finding', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('42d7d32a-415e-f9cd-92e3-0541a84249dd',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography'),
        'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days',
        'False-positive rate by rule over 30, 90 and 365 days',
        'The false-positive rate of each rule over three windows, to show whether it is improving.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule",
        count(*) FILTER (WHERE cs."ClosedDate" >= (now() at time zone 'utc') - interval '30 days') AS "Closed 30 days",
        round(100.0 * count(*) FILTER (WHERE cs.fp AND cs."ClosedDate" >= (now() at time zone 'utc') - interval '30 days') / NULLIF(count(*) FILTER (WHERE cs."ClosedDate" >= (now() at time zone 'utc') - interval '30 days'), 0), 1) AS "False-positive % 30 days",
        count(*) FILTER (WHERE cs."ClosedDate" >= (now() at time zone 'utc') - interval '90 days') AS "Closed 90 days",
        round(100.0 * count(*) FILTER (WHERE cs.fp AND cs."ClosedDate" >= (now() at time zone 'utc') - interval '90 days') / NULLIF(count(*) FILTER (WHERE cs."ClosedDate" >= (now() at time zone 'utc') - interval '90 days'), 0), 1) AS "False-positive % 90 days",
        count(*) AS "Closed 365 days",
        round(100.0 * count(*) FILTER (WHERE cs.fp) / NULLIF(count(*), 0), 1) AS "False-positive % 365 days"
FROM cs LEFT JOIN rl ON rl."Guid" = cs.rule_guid
WHERE cs.closed AND cs."ClosedDate" >= (now() at time zone 'utc') - interval '365 days'
GROUP BY 1 ORDER BY 6 DESC LIMIT 500$cmd$, 90, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'Rule', 1, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'Closed 30 days', 2, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'False-positive % 30 days', 3, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'Closed 90 days', 2, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'False-positive % 90 days', 3, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'Closed 365 days', 2, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.DetectionEffectivenessAndGeography.FalsePositiveRateByRuleOver3090And365Days'),
        'False-positive % 365 days', 3, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('574a207f-8917-e9f0-2f33-144c6e185127', 'Executive.RuleAndModelGovernance',
        'Executive: Rule and Model Governance',
        'Whether rules and models are under control: score stability, maker-checker integrity, approvals and review dates, rule hit rates, AI triage oversight and backtests.',
        1, 12, 120, 120, 4, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a66cc38e-83e7-3a46-3a55-7ad97b241a72',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8b162183-dbad-8c26-d5e7-ce3d749f4d76',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.To', 'To', 'How many days before today the period ends. 0 means today.', 4,
        '0', 0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('25df0f05-cfeb-3768-42d3-eb11bfc08d15',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.ReviewIntervalDays', 'Review_Interval_Days',
        'The number of days after which a rule or model is due for review.', 2, '180', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a483bc40-32a1-bba0-8b00-b40b750e33fa',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.ScoreStability', 'Score stability',
        'Headline measures of how stable model scores are, with a red, amber or green rating.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cur AS (SELECT width_bucket(least(greatest(a."ResponseElevation", 0), 3.999), 0, 4, 20) AS b, count(*) AS n FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY 1),
        prv AS (SELECT width_bucket(least(greatest(a."ResponseElevation", 0), 3.999), 0, 4, 20) AS b, count(*) AS n FROM "Archive" a CROSS JOIN pw WHERE a."CreatedDate" >= pw.f AND a."CreatedDate" < pw.t GROUP BY 1),
        tc AS (SELECT sum(n) AS t FROM cur), tp AS (SELECT sum(n) AS t FROM prv),
        psi AS (
    SELECT sum((coalesce(c.n, 0)::numeric / tc.t + 0.0001 - (coalesce(p.n, 0)::numeric / tp.t + 0.0001)) * ln((coalesce(c.n, 0)::numeric / tc.t + 0.0001) / (coalesce(p.n, 0)::numeric / tp.t + 0.0001))) AS v
    FROM generate_series(1, 20) bn(b) LEFT JOIN cur c ON c.b = bn.b LEFT JOIN prv p ON p.b = bn.b CROSS JOIN tc CROSS JOIN tp WHERE tc.t > 0 AND tp.t > 0
),
        kpi AS (
    SELECT 1 AS ord, 'Score stability (population stability index)' AS label, psi.v AS cur, NULL::numeric AS prior, 'q' AS kind,
           CASE WHEN psi.v IS NULL THEN 'N' WHEN psi.v >= 0.25 THEN 'R' WHEN psi.v >= 0.10 THEN 'A' ELSE 'G' END AS rag,
           CASE WHEN psi.v IS NULL THEN 'not enough data' WHEN psi.v >= 0.25 THEN 'significant shift in the score distribution' WHEN psi.v >= 0.10 THEN 'moderate shift' ELSE 'stable against the prior window' END AS note
    FROM psi
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'q' THEN to_char(k.cur, 'FM990.000')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 4, 1, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStability'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('564a9f09-5aca-1e89-46bc-fbee8eed886e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.MakerCheckerIntegrity', 'Maker-checker integrity',
        'Checks that every governed change was approved by someone other than its maker.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        rv AS (
    SELECT r."Id" AS id, r."Version" AS version, r."CreatedUser" AS maker FROM "EntityAnalysisModelActivationRule" r
    UNION ALL SELECT v."EntityAnalysisModelActivationRuleId", v."Version", v."CreatedUser" FROM "EntityAnalysisModelActivationRuleVersion" v
),
        rvt AS (SELECT v."EntityAnalysisModelActivationRuleId" AS id, v."Version" AS version, v."CreatedDate" AS made FROM "EntityAnalysisModelActivationRuleVersion" v),
        ap AS (
    SELECT e."StateId", e."ReturnedDate", e."CreatedUser" AS checker, e."CreatedDate", e."EntityApprovalKindId",
           (SELECT rv.maker FROM rv WHERE e."EntityApprovalKindId" = 16 AND rv.id = e."EntityId" AND rv.version = e."EntityVersion" LIMIT 1) AS maker,
           (SELECT rvt.made FROM rvt WHERE e."EntityApprovalKindId" = 16 AND rvt.id = e."EntityId" AND rvt.version = e."EntityVersion" LIMIT 1) AS made
    FROM "EntityApproval" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t
),
        kpi AS (
    SELECT 1 AS ord, 'Changes approved' AS label, count(*) FILTER (WHERE ap."StateId" = 1)::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, 'N' AS rag, 'in the window' AS note FROM ap
    UNION ALL SELECT 2, 'Changes rejected', count(*) FILTER (WHERE ap."StateId" = 2)::numeric, NULL, 'n', 'N', 'sent back by the approver' FROM ap
    UNION ALL SELECT 3, 'Returned by the requester', count(*) FILTER (WHERE ap."ReturnedDate" IS NOT NULL)::numeric, NULL, 'n', 'N', 'retracted or resubmitted' FROM ap
    UNION ALL SELECT 4, 'Rule changes approved by their maker', count(*) FILTER (WHERE ap.maker IS NOT NULL AND ap.maker = ap.checker)::numeric, NULL, 'n',
           CASE WHEN count(*) FILTER (WHERE ap.maker IS NOT NULL AND ap.maker = ap.checker) = 0 THEN 'G' ELSE 'R' END, 'separation of duties; should be zero' FROM ap
    UNION ALL SELECT 5, 'Median hours to approve a rule change', (percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (ap."CreatedDate" - ap.made)) / 3600) FILTER (WHERE ap.made IS NOT NULL))::numeric, NULL, 'd',
           'N', 'superseded rule versions approved in the window' FROM ap
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'q' THEN to_char(k.cur, 'FM990.000')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 20, 0, 8, 2, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MakerCheckerIntegrity'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('cf759a22-886a-d7ab-6b1b-41f283d77975',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.GovernanceMatrix', 'Governance matrix',
        'Every rule and model with its state, version, last approval, review due date and anything awaiting approval.',
        $cmd$WITH thr AS (SELECT @Review_Interval_Days::numeric AS days),
        ent AS (
    SELECT 'Rule' AS kind, r."Id" AS id, r."Name" AS name, CASE WHEN r."Shadow" = 1 THEN 'Shadow' WHEN r."Active" = 1 THEN 'Live' ELSE 'Inactive' END AS state, r."Version" AS version, 16 AS approval_kind
    FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL
    SELECT 'Model', m."Id", m."Name", CASE WHEN m."Active" = 1 THEN 'Live' ELSE 'Inactive' END, m."Version", 1
    FROM "EntityAnalysisModel" m WHERE (m."Deleted" = 0 OR m."Deleted" IS NULL)
    UNION ALL
    SELECT 'Exhaustive model', x."Id", x."Name", CASE WHEN x."Active" = 1 THEN 'Live' ELSE 'Inactive' END, x."Version", 15
    FROM "ExhaustiveSearchInstance" x WHERE (x."Deleted" = 0 OR x."Deleted" IS NULL)
),
        bt AS (
    SELECT b."RuleId", max(b."CompletedDate") AS last_backtest
    FROM "EntityAnalysisModelBacktestInstance" b WHERE b."RuleType" = 'Activation' AND b."Status" = 3 AND (b."Deleted" = 0 OR b."Deleted" IS NULL) GROUP BY b."RuleId"
),
        m AS (
    SELECT ent.*, la."CreatedDate" AS approved_on, la."CreatedUser" AS approved_by,
           NOT EXISTS (SELECT 1 FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = ent.approval_kind AND e."EntityId" = ent.id AND e."EntityVersion" = ent.version AND e."StateId" = 1) AS awaiting,
           bt.last_backtest
    FROM ent
    LEFT JOIN LATERAL (SELECT e."CreatedDate", e."CreatedUser" FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = ent.approval_kind AND e."EntityId" = ent.id AND e."StateId" = 1 ORDER BY e."CreatedDate" DESC LIMIT 1) la ON true
    LEFT JOIN bt ON ent.approval_kind = 16 AND bt."RuleId" = ent.id
)
SELECT m.kind AS "Kind", m.name AS "Name", m.state AS "State", m.version AS "Version", m.approved_on AS "Last approved",
        coalesce(m.approved_by, '') AS "Approved by",
        round(extract(epoch FROM ((now() at time zone 'utc') - m.approved_on)) /
              86400)::integer AS "Days since approval",
        CASE
            WHEN m.approved_on IS NULL THEN 'Not approved'
            WHEN extract(epoch FROM ((now() at time zone 'utc') - m.approved_on)) / 86400 > thr.days THEN 'Overdue'
            WHEN extract(epoch FROM ((now() at time zone 'utc') - m.approved_on)) / 86400 > thr.days * 0.8
                THEN 'Due soon'
            ELSE 'Current' END AS "Review",
        CASE WHEN m.awaiting THEN 'Yes' ELSE 'No' END AS "Awaiting approval", m.last_backtest AS "Last backtest"
FROM m CROSS JOIN thr
ORDER BY CASE WHEN m.awaiting THEN 0 ELSE 1 END, m.kind, m.name$cmd$, 30, 1, 12, 4, NULL, NULL, 29, $tt$ < table class="table table-xs w-full">
            <thead><tr><th>Kind</th><th> Name </th><th> State </th><th>Ver</th><th> Last approved</th><th> By </th><th>Days</th><th>Review</th><th>Awaiting</th><th> Last backtest</th></tr></thead>
            <tbody>
            <tr v- for ="row in rows">
            <td>[@row.Kind@]</td>
            <td class="font-semibold">[@row.Name@]</td>
            <td><span class="badge badge-sm [@row.State == 'Live' ? 'badge-success' : row.State == 'Shadow' ? 'badge-info' : 'badge-ghost'@]">[@row.State@]</span></td>
            <td class="tabular-nums">[@row.Version@]</td>
            <td>[@row['Last approved'] | date @]</td>
            <td>[@row['Approved by']@]</td>
            <td class="tabular-nums">[@row['Days since approval']@]</td>
            <td><span class="badge badge-sm [@row.Review == 'Overdue' || row.Review == 'Not approved' ? 'badge-error' : row.Review == 'Due soon' ? 'badge-warning' : 'badge-success'@]">[@row.Review@]</span></td>
            <td><span class="badge badge-sm [@row['Awaiting approval'] == 'Yes' ? 'badge-warning' : 'badge-ghost'@]">[@row['Awaiting approval']@]</span></td>
            <td>[@row['Last backtest'] | date @]</td>
            </tr>
            </tbody>
            </ table >$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Kind', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Name', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'State', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Version', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Last approved', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Approved by', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Days since approval', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Review', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Awaiting approval', 1, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.GovernanceMatrix'), 'Last backtest', 4, 10, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1a8d248a-f1ee-7384-dc43-ba19843627dc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.ChangesByMonthAndKind', 'Changes by month and kind',
        'Configuration changes in each month by kind of entity.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", CASE e."EntityApprovalKindId"
                                                                                                                            WHEN 1
                                                                                                                                THEN 'Model'
                                                                                                                            WHEN 2
                                                                                                                                THEN 'List'
                                                                                                                            WHEN 3
                                                                                                                                THEN 'List value'
                                                                                                                            WHEN 4
                                                                                                                                THEN 'Dictionary'
                                                                                                                            WHEN 5
                                                                                                                                THEN 'Dictionary value'
                                                                                                                            WHEN 6
                                                                                                                                THEN 'Request field'
                                                                                                                            WHEN 7
                                                                                                                                THEN 'Inline script'
                                                                                                                            WHEN 8
                                                                                                                                THEN 'Inline function'
                                                                                                                            WHEN 9
                                                                                                                                THEN 'Gateway rule'
                                                                                                                            WHEN 10
                                                                                                                                THEN 'Sanction'
                                                                                                                            WHEN 11
                                                                                                                                THEN 'Abstraction rule'
                                                                                                                            WHEN 12
                                                                                                                                THEN 'Abstraction calculation'
                                                                                                                            WHEN 13
                                                                                                                                THEN 'TTL counter'
                                                                                                                            WHEN 14
                                                                                                                                THEN 'HTTP adaptation'
                                                                                                                            WHEN 15
                                                                                                                                THEN 'Exhaustive model'
                                                                                                                            WHEN 16
                                                                                                                                THEN 'Activation rule'
                                                                                                                            WHEN 17
                                                                                                                                THEN 'Tag'
                                                                                                                            WHEN 18
                                                                                                                                THEN 'Advanced analytics instance'
                                                                                                                            WHEN 19
                                                                                                                                THEN 'Response elevation range'
                                                                                                                            WHEN 20
                                                                                                                                THEN 'Graph recall'
                                                                                                                            WHEN 21
                                                                                                                                THEN 'Svirfd'
                                                                                                                            WHEN 22
                                                                                                                                THEN 'Override'
                                                                                                                            WHEN 23
                                                                                                                                THEN 'Rule override'
                                                                                                                            ELSE 'Other' END AS "Kind",
        count(*) AS "Changes"
FROM m JOIN "EntityApproval" e ON e."CreatedDate" >= m.ms AND e."CreatedDate" < m.ms + interval '1 month'
GROUP BY m.ms, 2 ORDER BY m.ms, 2$cmd$, 40, 0, 6, 3, NULL, NULL, 3, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ChangesByMonthAndKind'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ChangesByMonthAndKind'), 'Kind', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ChangesByMonthAndKind'), 'Changes', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bc0b80ed-cdd5-0722-6668-89a2177c5bdc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.ScoreStabilityByWeek', 'Score stability by week',
        'The population stability index of the score in each week.',
        $cmd$WITH wk AS (SELECT generate_series(date_trunc('week', now() at time zone 'utc') - interval '11 weeks', date_trunc('week', now() at time zone 'utc'), interval '1 week') AS ws),
        base AS (SELECT width_bucket(least(greatest(a."ResponseElevation", 0), 3.999), 0, 4, 20) AS b, count(*) AS n FROM "Archive" a WHERE a."CreatedDate" >= (now() at time zone 'utc') - interval '365 days' AND a."CreatedDate" < (now() at time zone 'utc') - interval '84 days' GROUP BY 1),
        bt AS (SELECT sum(n) AS t FROM base),
        wc AS (SELECT wk.ws, width_bucket(least(greatest(a."ResponseElevation", 0), 3.999), 0, 4, 20) AS b, count(*) AS n FROM wk JOIN "Archive" a ON a."CreatedDate" >= wk.ws AND a."CreatedDate" < wk.ws + interval '1 week' GROUP BY 1, 2),
        cur AS (SELECT wk.ws, bn.b, coalesce(wc.n, 0) AS n FROM wk CROSS JOIN generate_series(1, 20) bn(b) LEFT JOIN wc ON wc.ws = wk.ws AND wc.b = bn.b),
        ct AS (SELECT ws, sum(n) AS t FROM cur GROUP BY ws)
SELECT to_char(cur.ws, 'IYYY-"W"IW') AS "Week",
        round(
                sum((cur.n::numeric / ct.t + 0.0001 - (coalesce(base.n, 0)::numeric / bt.t + 0.0001)) * ln((cur.n::numeric / ct.t + 0.0001) / (coalesce(base.n, 0)::numeric / bt.t + 0.0001))),
                4) AS "Population stability index"
FROM cur JOIN ct ON ct.ws = cur.ws CROSS JOIN bt LEFT JOIN base ON base.b = cur.b
WHERE ct.t > 0 AND bt.t > 0 GROUP BY cur.ws ORDER BY cur.ws$cmd$, 50, 0, 6, 3, NULL, NULL, 7, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStabilityByWeek'), 'Week', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.ScoreStabilityByWeek'), 'Population stability index', 3, 2, 2,
        1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8183a914-2df7-dd2c-6b7f-ebcc23639353',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.RuleHitRateByWeek', 'Rule hit rate by week',
        'How often each rule fired against what it evaluated, by week.', $cmd$SELECT r."Name" AS "Rule",
        to_char(date_trunc('week', h."CreatedDate"), 'IYYY-"W"IW') AS "Week",
        round(100.0 * sum(h."ActivationCounter") / NULLIF(sum(h."EvaluationCounter"), 0), 2) AS "Hit rate %"
FROM "EntityAnalysisModelActivationRuleCounterHistory" h
JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = h."EntityAnalysisModelActivationRuleId"
JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)
WHERE h."CreatedDate" >= (now() at time zone 'utc') - interval '84 days'
GROUP BY r."Name", date_trunc('week', h."CreatedDate") ORDER BY date_trunc('week', h."CreatedDate"), r."Name" $cmd$, 60,
        0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.RuleHitRateByWeek'), 'Rule', 1, 1, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.RuleHitRateByWeek'), 'Week', 1, 2, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.RuleHitRateByWeek'), 'Hit rate %', 3, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f1b738f8-f61e-a98e-86d8-e093917e0102',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.AITriageOversight', 'AI triage oversight',
        'AI triage recommendations by month and how many analysts accepted or overrode.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        count(*) FILTER (WHERE e."CaseEventTypeId" = 29) AS "Recommended",
        count(*) FILTER (WHERE e."CaseEventTypeId" = 30) AS "Accepted",
        count(*) FILTER (WHERE e."CaseEventTypeId" = 31) AS "Overridden",
        round(100.0 *
              count(*) FILTER (WHERE e."CaseEventTypeId" = 30) / NULLIF(count(*) FILTER (WHERE e."CaseEventTypeId" IN (30, 31)), 0),
              1) AS "Acceptance %"
FROM m LEFT JOIN "CaseEvent" e ON e."CaseEventTypeId" IN (29, 30, 31) AND e."CreatedDate" >= m.ms AND e."CreatedDate" < m.ms + interval '1 month'
GROUP BY m.ms ORDER BY m.ms$cmd$, 70, 0, 6, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.AITriageOversight'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.AITriageOversight'), 'Recommended', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.AITriageOversight'), 'Accepted', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.AITriageOversight'), 'Overridden', 2, 4, 2, 2,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.AITriageOversight'), 'Acceptance %', 3, 5, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5d882bdd-132f-5809-98b6-3bee72ac09df',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.MachineLearningModels', 'Machine-learning models',
        'The machine learning models with their status, score and confusion matrix counts.',
        $cmd$SELECT x."Name" AS "Model", CASE x."StatusId"
                                             WHEN 16 THEN 'Finished'
                                             WHEN 19 THEN 'Stopped'
                                             WHEN 20 THEN 'No data'
                                             ELSE 'Status ' || x."StatusId" END AS "Status",
        x."Models" AS "Models tried", round(x."Score"::numeric, 3) AS "Score", x."CreatedDate" AS "Started",
        x."CompletedDate" AS "Completed",
        p.tp AS "True positives", p.fp AS "False positives", p.fn AS "False negatives", p.tn AS "True negatives",
        round(100.0 * p.tp / NULLIF(p.tp + p.fp, 0), 1) AS "Precision %",
        round(100.0 * p.tp / NULLIF(p.tp + p.fn, 0), 1) AS "Recall %",
        round(extract(epoch FROM ((now() at time zone 'utc') - x."CompletedDate")) / 86400)::integer AS "Days since trained"
FROM "ExhaustiveSearchInstance" x
LEFT JOIN LATERAL (
    SELECT pt."TruePositive" AS tp, pt."FalsePositive" AS fp, pt."FalseNegative" AS fn, pt."TrueNegative" AS tn
    FROM "ExhaustiveSearchInstancePromotedTrialInstance" pt
    JOIN "ExhaustiveSearchInstanceTrialInstance" ti ON ti."Id" = pt."ExhaustiveSearchInstanceTrialInstanceId"
    WHERE ti."ExhaustiveSearchInstanceId" = x."Id" AND (pt."Deleted" = 0 OR pt."Deleted" IS NULL) ORDER BY pt."Id" DESC LIMIT 1
) p ON true
WHERE (x."Deleted" = 0 OR x."Deleted" IS NULL) ORDER BY x."Name" LIMIT 500$cmd$, 80, 1, 12, 2, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Model', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Status', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Models tried', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Score', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Started', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Completed', 4, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'True positives', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'False positives', 2, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'False negatives', 2, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'True negatives', 2, 10, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Precision %', 3, 11, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Recall %', 3, 12, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.MachineLearningModels'), 'Days since trained', 2, 13, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8885cfb6-0e02-9d29-6857-b3bf368faa81',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.RuleAndModelGovernance'),
        'Executive.RuleAndModelGovernance.Backtests', 'Backtests',
        'Backtest runs of rules with the transactions scanned, hits, precision and recall.',
        $cmd$SELECT r."Name" AS "Rule", b."CreatedDate" AS "Run", b."CreatedUser" AS "Run by",
        CASE b."Status"
            WHEN 1 THEN 'Pending'
            WHEN 2 THEN 'Running'
            WHEN 3 THEN 'Succeeded'
            WHEN 4 THEN 'Failed'
            WHEN 5 THEN 'Cancelling'
            ELSE 'Cancelled' END AS "Outcome",
        b."Scanned" AS "Scanned", (b."Result" ->>'Fired')::bigint AS "Fired",
        (b."Result" ->>'TruePositives')::bigint AS "True positives",
        (b."Result" ->>'FalsePositives')::bigint AS "False positives",
        (b."Result" ->>'FalseNegatives')::bigint AS "False negatives",
        round(100.0 * (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalsePositives')::numeric, 0), 1) AS "Precision %",
        round(100.0 *
              (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalseNegatives')::numeric, 0),
              1) AS "Recall %"
FROM "EntityAnalysisModelBacktestInstance" b
LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = b."RuleId"
WHERE (b."Deleted" = 0 OR b."Deleted" IS NULL) ORDER BY b."CreatedDate" DESC LIMIT 200$cmd$, 90, 1, 12, 3, NULL, NULL,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Run', 4, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Run by', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Outcome', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Scanned', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Fired', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'True positives', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'False positives', 2, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'False negatives', 2, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Precision %', 3, 10, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.RuleAndModelGovernance.Backtests'), 'Recall %', 3, 11, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('a1766514-22e1-7ec3-97c4-97471220fa1c', 'Executive.ScreeningOverview', 'Executive: Screening Overview',
        'The state of sanctions and watch list screening: the lists held, how fresh each source is, import results, hits by match distance and the cases screening opened.',
        1, 12, 120, 120, 5, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('35aff647-6a46-8d18-9427-d98891271d2e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('94c786d8-e542-9fd2-a416-197ac7a19ecd',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('43b7b344-5380-f942-a22c-ca4c3e37902c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.ScreeningSummary', 'Screening summary',
        'Headline measures of sanctions screening for the period, with a red, amber or green rating.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        en AS (SELECT e."Id", e."SanctionEntrySourceId" AS source_id, e."CreatedDate" FROM "SanctionEntry" e WHERE (e."Deleted" = 0 OR e."Deleted" IS NULL)),
        im AS (
    SELECT i."SanctionEntrySourceId" AS source_id, max(i."StartDate") FILTER (WHERE i."Successful" = 1) AS last_ok
    FROM "SanctionEntryImport" i GROUP BY i."SanctionEntrySourceId"
),
        hits AS (
    SELECT count(*) AS n, count(*) FILTER (WHERE a."Json"->'sanction' IS NOT NULL AND a."Json"->'sanction' <> '{}'::jsonb) AS hit
    FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        kpi AS (
    SELECT 1 AS ord, 'Listed entries' AS label, count(*)::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, 'N' AS rag, 'across ' || count(DISTINCT en.source_id) || ' sources' AS note FROM en
    UNION ALL SELECT 2, 'Days since the oldest source was refreshed', max(extract(epoch FROM ((now() at time zone 'utc') - im.last_ok)) / 86400)::numeric, NULL, 'd',
           CASE WHEN max(extract(epoch FROM ((now() at time zone 'utc') - im.last_ok)) / 86400) > 35 THEN 'R' WHEN max(extract(epoch FROM ((now() at time zone 'utc') - im.last_ok)) / 86400) > 8 THEN 'A' ELSE 'G' END,
           'the stalest list governs' FROM im
    UNION ALL SELECT 3, 'Transactions screened', hits.n::numeric, NULL, 'n', 'N', 'in the window' FROM hits
    UNION ALL SELECT 4, 'Screening hits', hits.hit::numeric, NULL, 'n', 'N', 'transactions with a sanction match' FROM hits
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'q' THEN to_char(k.cur, 'FM990.000')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 12, 1, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Ord', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Label', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Arrow', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningSummary'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8f4f4b0d-300c-6521-6337-9e1141012e96',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.ListedEntriesBySource', 'Listed entries by source',
        'How many entries each sanctions or watch list source holds.',
        $cmd$SELECT coalesce(s."Name", 'Unknown') AS "Source", count(*) AS "Entries"
FROM (SELECT e."Id", e."SanctionEntrySourceId" AS source_id, e."CreatedDate" FROM "SanctionEntry" e WHERE (e."Deleted" = 0 OR e."Deleted" IS NULL)) e LEFT JOIN "SanctionEntrySource" s ON s."Id" = e.source_id
GROUP BY 1 ORDER BY 2 DESC$cmd$, 20, 0, 4, 2, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ListedEntriesBySource'), 'Source', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ListedEntriesBySource'), 'Entries', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('314a087d-0879-d6e6-e3dc-2569ae882a73',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.SourceFreshness', 'Source freshness',
        'When each source was last imported successfully and how many imports failed lately.',
        $cmd$SELECT s."Name" AS "Source",
        max(i."StartDate") FILTER (WHERE i."Successful" = 1) AS "Last successful import",
        round(extract(epoch FROM ((now() at time zone 'utc') - max(i."StartDate") FILTER(WHERE i."Successful" = 1))) /
              86400)::integer AS "Days since",
        count(*) FILTER (WHERE i."Successful" = 0 AND i."StartDate" > (now() at time zone 'utc') - interval '90 days') AS "Failed in 90 days",
        (SELECT i2."RejectedCount"
         FROM "SanctionEntryImport" i2
         WHERE i2."SanctionEntrySourceId" = s."Id"
           AND i2."Successful" = 1
         ORDER BY i2."StartDate" DESC LIMIT 1) AS "Rows rejected last time"
FROM "SanctionEntrySource" s LEFT JOIN "SanctionEntryImport" i
ON i."SanctionEntrySourceId" = s."Id"
GROUP BY s."Id", s."Name"
ORDER BY s."Name" $cmd$, 30, 1, 8, 2, NULL, NULL, 29, $tt$< table class="table table-sm w-full"> <thead><tr><th> Source </th><th> Last successful import</th><th>Days since</th><th>Failed (90 days)</th><th>Rejected last time </th><th>Status</th></tr></thead> <tbody> <tr v- for ="row in rows"> <td class="font-semibold">[@row.Source@]</td> <td>[@row['Last successful import'] | date @]</td> <td class="tabular-nums">[@row['Days since']@]</td> <td class="tabular-nums">[@row['Failed in 90 days']@]</td> <td class="tabular-nums">[@row['Rows rejected last time']@]</td> <td><span class="badge badge-sm [@row['Days since'] == null || row['Days since'] > 35 ? 'badge-error' : row['Days since'] > 8 ? 'badge-warning' : 'badge-success'@]">[@row['Days since'] == null ? 'Never imported' : row ['Days since'] > 35 ? 'Stale' : row ['Days since'] > 8 ? 'Ageing' : 'Fresh'@]</span></td> </tr> </tbody> </ table >$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.SourceFreshness'), 'Source', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.SourceFreshness'), 'Last successful import', 4, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.SourceFreshness'), 'Days since', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.SourceFreshness'), 'Failed in 90 days', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.SourceFreshness'), 'Rows rejected last time', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('18e8ae10-c761-2875-9511-b17fbf332571',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.ImportResultsByMonth', 'Import results by month',
        'Rows read by sanctions list imports in each month, by result.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", v.measure AS "Rows", sum(v.n) AS "Count"
FROM m JOIN "SanctionEntryImport" i ON i."StartDate" >= m.ms AND i."StartDate" < m.ms + interval '1 month'
CROSS JOIN LATERAL (VALUES ('Inserted', i."InsertedCount"), ('Removed', i."RemovedCount"), ('Rejected', i."RejectedCount")) AS v(measure, n)
GROUP BY m.ms, v.measure ORDER BY m.ms, v.measure$cmd$, 40, 0, 6, 3, NULL, NULL, 3, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ImportResultsByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ImportResultsByMonth'), 'Rows', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ImportResultsByMonth'), 'Count', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('c326c7fa-a1f4-3b43-cd0a-f80d45675781',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.RejectedRowsByReason', 'Rejected rows by reason',
        'Why rows were rejected by the list imports.',
        $cmd$SELECT CASE r."ReasonId" WHEN 1 THEN 'Too few fields' WHEN 2 THEN 'No reference column' WHEN 3 THEN 'Could not be parsed' ELSE 'Other' END AS "Reason",
        count(*) AS "Rows"
FROM "SanctionEntryRejection" r GROUP BY 1 ORDER BY 2 DESC$cmd$, 50, 0, 3, 3, NULL, NULL, 12, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.RejectedRowsByReason'), 'Reason', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.RejectedRowsByReason'), 'Rows', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5d3e5a24-f304-5728-b05d-0545eb96521f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.HitsByMatchDistance', 'Hits by match distance',
        'Screening hits grouped by how close the match was.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT 'Distance ' || (j.value)::text AS "Distance", count(*) AS "Hits"
FROM "Archive" a CROSS JOIN w
CROSS JOIN LATERAL jsonb_each(COALESCE(a."Json"->'sanction', '{}'::jsonb)) AS j(key, value)
WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY 1 ORDER BY 1$cmd$, 60, 0, 3, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.HitsByMatchDistance'), 'Distance', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.HitsByMatchDistance'), 'Hits', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b5fd9abf-7cf1-7451-35d4-1d5dbecae96f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.TransactionsScreenedAndHitsByMonth', 'Transactions screened and hits by month',
        'Transactions screened and the hits they produced, by month.',
        $cmd$SELECT to_char(date_trunc('month', a."CreatedDate"), 'YYYY-MM') AS "Month",
        count(*) AS "Transactions screened",
        count(*) FILTER (WHERE a."Json"->'sanction' IS NOT NULL AND a."Json"->'sanction' <> '{}'::jsonb) AS "Hits"
FROM "Archive" a WHERE a."CreatedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months')
GROUP BY date_trunc('month', a."CreatedDate") ORDER BY date_trunc('month', a."CreatedDate")$cmd$, 70, 0, 6, 3, NULL,
        NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.TransactionsScreenedAndHitsByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.TransactionsScreenedAndHitsByMonth'), 'Transactions screened', 2, 2,
        2, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.TransactionsScreenedAndHitsByMonth'), 'Hits', 2, 3, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1c291cbc-b8f3-28f3-ce98-d1903af4f081',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.OutcomesOfScreeningCasesByMonth', 'Outcomes of screening cases by month',
        'How the cases opened by screening were decided, by month.',
        $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
        csj AS (
    SELECT c."Id", c."Json" AS json, c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        CASE
            WHEN NOT cs.closed THEN 'Open'
            WHEN cs.confirmed THEN 'Confirmed'
            WHEN cs.fp THEN 'False positive'
            ELSE 'Other closed' END AS "Outcome", count(*) AS "Cases"
FROM m JOIN csj cs ON cs."CreatedDate" >= m.ms AND cs."CreatedDate" < m.ms + interval '1 month'
WHERE cs.json->'sanction' IS NOT NULL AND cs.json->'sanction' <> '{}'::jsonb
GROUP BY m.ms, 2 ORDER BY m.ms, 2$cmd$, 80, 0, 6, 3, NULL, NULL, 6, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.OutcomesOfScreeningCasesByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.OutcomesOfScreeningCasesByMonth'), 'Outcome', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.OutcomesOfScreeningCasesByMonth'), 'Cases', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2e36224f-3c40-3379-aa15-bb01a1457159',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.ScreeningOverview'),
        'Executive.ScreeningOverview.ScreeningConfiguration', 'Screening configuration',
        'How each screening is set up: field screened, algorithm and thresholds.', $cmd$SELECT s."Name" AS "Screening",
        s."MultipartStringDataName" AS "Field screened", s."Distance" AS "Distance",
        s."MatchAlgorithmId" AS "Algorithm", s."MinimumSimilarity" AS "Minimum similarity",
        s."MaxDistanceRatio" AS "Maximum distance ratio", CASE WHEN s."Active" = 1 THEN 'Yes' ELSE 'No' END AS "Active",
        s."Version" AS "Version", s."CreatedUser" AS "Created by"
FROM "EntityAnalysisModelSanction" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL) ORDER BY s."Name" LIMIT 500$cmd$,
        90, 1, 12, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Screening', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Field screened', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Distance', 5, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Algorithm', 5, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Minimum similarity', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Maximum distance ratio', 3, 6, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Active', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Version', 2, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.ScreeningOverview.ScreeningConfiguration'), 'Created by', 1, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('9f2d0207-bfd0-5232-e93f-18a12bca9392', 'Executive.AuditReadiness', 'Executive: Audit Readiness',
        'What an auditor would ask for: readiness checks, alerts without cases, rules awaiting approval, overrides in force, the configuration change log, suppressions and legal holds.',
        1, 12, 120, 120, 6, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f0721f1f-0a02-7189-1c0f-9326bca98a9f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a9bee455-8f4a-e149-b6c5-9e2316ad6d64',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0ed23b3a-7bc3-e5ac-08cf-05324fcf9a17',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.ReadinessChecks', 'Readiness checks',
        'Checks an auditor would run, each with a red, amber or green rating.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        silent AS (
    SELECT count(*) AS n FROM "Archive" a
    JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = a."EntityAnalysisModelActivationRuleId" AND r."EnableCaseWorkflow" = 1 AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= (now() at time zone 'utc') - interval '90 days'
      AND NOT EXISTS (SELECT 1 FROM "Case" c WHERE c."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid")
),
        noreason AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND cs."ClosedReasonId" IS NULL),
        nonote AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND NOT EXISTS (SELECT 1 FROM "CaseNote" n WHERE n."CaseId" = cs."Id")),
        auto AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND cs."ClosedUser" IN ('Automation', 'System')),
        pend AS (
    SELECT count(*) AS n FROM "EntityAnalysisModelActivationRule" r
    WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL) AND r."Active" = 1
      AND NOT EXISTS (SELECT 1 FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = 16 AND e."EntityId" = r."Id" AND e."EntityVersion" = r."Version" AND e."StateId" = 1)
),
        self AS (
    SELECT count(*) AS n FROM "EntityApproval" e
    JOIN (SELECT r."Id" AS id, r."Version" AS version, r."CreatedUser" AS maker FROM "EntityAnalysisModelActivationRule" r
          UNION ALL SELECT v."EntityAnalysisModelActivationRuleId", v."Version", v."CreatedUser" FROM "EntityAnalysisModelActivationRuleVersion" v) rv
      ON e."EntityApprovalKindId" = 16 AND rv.id = e."EntityId" AND rv.version = e."EntityVersion" AND rv.maker = e."CreatedUser"
),
        kpi AS (
    SELECT 1 AS ord, 'Alerts from case-opening rules with no case' AS label, silent.n::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, CASE WHEN silent.n = 0 THEN 'G' ELSE 'R' END AS rag, 'last 90 days; should be zero' AS note FROM silent
    UNION ALL SELECT 2, 'Closed cases with no close reason', noreason.n::numeric, NULL, 'n', CASE WHEN noreason.n = 0 THEN 'G' WHEN noreason.n > 5 THEN 'R' ELSE 'A' END, 'should be zero' FROM noreason
    UNION ALL SELECT 3, 'Closed cases with no note', nonote.n::numeric, NULL, 'n', CASE WHEN nonote.n = 0 THEN 'G' WHEN nonote.n > 50 THEN 'R' ELSE 'A' END, 'no rationale recorded' FROM nonote
    UNION ALL SELECT 4, 'Cases closed by automation', auto.n::numeric, NULL, 'n', CASE WHEN auto.n = 0 THEN 'G' ELSE 'A' END, 'closed without an analyst' FROM auto
    UNION ALL SELECT 5, 'Live rules without an approval', pend.n::numeric, NULL, 'n', CASE WHEN pend.n = 0 THEN 'G' ELSE 'R' END, 'current version not signed off' FROM pend
    UNION ALL SELECT 6, 'Rule changes approved by their maker', self.n::numeric, NULL, 'n', CASE WHEN self.n = 0 THEN 'G' ELSE 'R' END, 'separation of duties; should be zero' FROM self
    UNION ALL SELECT 7, 'Days of transactions archived', extract(epoch FROM (max(a."CreatedDate") - min(a."CreatedDate"))) / 86400, NULL, 'n', 'N', 'oldest to newest' FROM "Archive" a
    UNION ALL SELECT 8, 'Locks broken', count(*)::numeric, NULL, 'n', 'N', 'a supervisor took a case from its holder' FROM "CaseEvent" e WHERE e."CaseEventTypeId" = 18
)
SELECT k.ord AS "Ord", k.label AS "Label",
        coalesce(CASE k.kind
                     WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%'
                     WHEN 'd' THEN to_char(k.cur, 'FM990.0')
                     WHEN 'q' THEN to_char(k.cur, 'FM990.000')
                     WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00')
                     ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS "Display",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN '▬'
            WHEN k.cur > k.prior * 1.005 THEN '▲'
            WHEN k.cur < k.prior * 0.995 THEN '▼'
            ELSE '▬' END AS "Arrow",
        CASE
            WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior'
            ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS "Change",
        k.rag AS "Rag", k.note AS "Note"
FROM kpi k ORDER BY k.ord$cmd$, 10, 0, 12, 2, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <div class="stat bg-base-200 rounded-box" v-for="row in rows">
    <div class="stat-title">[@row.Label@]</div>
    <div class="stat-value text-2xl">[@row.Display@]</div>
    <div class="stat-desc">
      <span class="badge badge-sm [@row.Rag == 'G' ? 'badge-success' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'R' ? 'badge-error' : 'badge-ghost'@]">[@row.Arrow@] [@row.Change@]</span>
      [@row.Note@]
    </div>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Ord', 2, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Label', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Display', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Arrow', 1, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Change', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Rag', 1, 6, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ReadinessChecks'), 'Note', 1, 7, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('82acf0ae-a00a-0780-b94c-19f92535d032',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem', 'Alerts and the cases opened from them',
        'For each rule, alerts that did and did not lead to a case, with a finding.',
        $cmd$SELECT coalesce(r."Name", 'Unknown') AS "Rule",
        CASE WHEN r."EnableCaseWorkflow" = 1 THEN 'Opens cases' ELSE 'Does not open cases' END AS "Configured",
        count(*) AS "Alerts", count(c."Id") AS "Alerts with a case",
        count(*) - count(c."Id") AS "Alerts without a case",
        CASE
            WHEN r."EnableCaseWorkflow" = 1 AND count(*) > count(c."Id") THEN 'Investigate'
            WHEN r."EnableCaseWorkflow" = 1 THEN 'Complete'
            ELSE 'By design' END AS "Finding"
FROM "Archive" a
JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = a."EntityAnalysisModelActivationRuleId"
LEFT JOIN "Case" c ON c."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= (now() at time zone 'utc') - interval '90 days'
GROUP BY r."Name", r."EnableCaseWorkflow" ORDER BY 5 DESC, 1 LIMIT 500$cmd$, 20, 1, 12, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Configured', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Alerts', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Alerts with a case', 2, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Alerts without a case', 2, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.AlertsAndTheCasesOpenedFromThem'), 'Finding', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('30b17b8f-9ed2-4e48-f9ba-03627a6dc8ee',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.RulesAwaitingApproval', 'Rules awaiting approval',
        'Rules whose latest version has not been approved, and for how long.', $cmd$SELECT r."Name" AS "Rule",
        CASE WHEN r."Shadow" = 1 THEN 'Shadow' WHEN r."Active" = 1 THEN 'Live' ELSE 'Inactive' END AS "State",
        r."Version" AS "Version", r."CreatedUser" AS "Made by",
        round(extract(epoch FROM ((now() at time zone 'utc') - r."CreatedDate")) /
              86400)::integer AS "Days since created",
        (SELECT count(*)
         FROM "EntityApproval" e
         WHERE e."EntityApprovalKindId" = 16
           AND e."EntityId" = r."Id"
           AND e."EntityVersion" = r."Version"
           AND e."StateId" = 2) AS "Rejections of this version"
            FROM "EntityAnalysisModelActivationRule" r
            WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
            AND NOT EXISTS (SELECT 1 FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = 16 AND e."EntityId" = r."Id" AND e."EntityVersion" = r."Version" AND e."StateId" = 1)
            ORDER BY r."Active" DESC, r."Name" LIMIT 500$cmd$, 30, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'State', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'Version', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'Made by', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'Days since created', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.RulesAwaitingApproval'), 'Rejections of this version', 2, 6, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e05aa820-37cd-6c23-a74d-2ef0749b78ec',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.OverridesInForce', 'Overrides in force',
        'Active overrides that change a rule''s effect for a key, with who asked and who approved.',
        $cmd$SELECT CASE o."OverrideKind" WHEN 1 THEN 'Force' ELSE 'Suppress' END AS "Effect",
        o."EntityAnalysisModelActivationRuleName" AS "Rule", o."OverrideKey" AS "Key", o."OverrideKeyValue" AS "Value",
        o."CreatedUser" AS "Requested by", o."CreatedDate" AS "Requested", o."DeleteExpiryDate" AS "Expires",
        (SELECT e."CreatedUser"
         FROM "EntityApproval" e
         WHERE e."EntityApprovalKindId" = 23
           AND e."EntityId" = o."Id"
           AND e."StateId" = 1
         ORDER BY e."CreatedDate" DESC LIMIT 1) AS "Approved by"
FROM "EntityAnalysisModelActivationRuleOverride" o
WHERE (o."Deleted" = 0
   OR o."Deleted" IS NULL)
  AND (o."DeleteExpiryDate" IS NULL
   OR o."DeleteExpiryDate"
    > (now() at time zone 'utc'))
ORDER BY o."DeleteExpiryDate" LIMIT 500$cmd$, 40, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Effect', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Rule', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Key', 1, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Value', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Requested by', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Requested', 4, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Expires', 4, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.OverridesInForce'), 'Approved by', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3cfce2ff-86bf-b816-33ce-d8f14c1eb688',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.ConfigurationChangeLog', 'Configuration change log',
        'Every approval decision on a configuration change.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        rn AS (SELECT r."Id" AS id, r."Name" AS name FROM "EntityAnalysisModelActivationRule" r)
SELECT e."CreatedDate" AS "Decided", CASE e."EntityApprovalKindId"
                                                    WHEN 1 THEN 'Model'
                                                    WHEN 2 THEN 'List'
                                                    WHEN 3 THEN 'List value'
                                                    WHEN 4 THEN 'Dictionary'
                                                    WHEN 5 THEN 'Dictionary value'
                                                    WHEN 6 THEN 'Request field'
                                                    WHEN 7 THEN 'Inline script'
                                                    WHEN 8 THEN 'Inline function'
                                                    WHEN 9 THEN 'Gateway rule'
                                                    WHEN 10 THEN 'Sanction'
                                                    WHEN 11 THEN 'Abstraction rule'
                                                    WHEN 12 THEN 'Abstraction calculation'
                                                    WHEN 13 THEN 'TTL counter'
                                                    WHEN 14 THEN 'HTTP adaptation'
                                                    WHEN 15 THEN 'Exhaustive model'
                                                    WHEN 16 THEN 'Activation rule'
                                                    WHEN 17 THEN 'Tag'
                                                    WHEN 18 THEN 'Advanced analytics instance'
                                                    WHEN 19 THEN 'Response elevation range'
                                                    WHEN 20 THEN 'Graph recall'
                                                    WHEN 21 THEN 'Svirfd'
                                                    WHEN 22 THEN 'Override'
                                                    WHEN 23 THEN 'Rule override'
                                                    ELSE 'Other' END AS "Kind",
        coalesce(rn.name, 'Id ' || e."EntityId") AS "Entity", e."EntityVersion" AS "Version",
        CASE e."StateId" WHEN 1 THEN 'Approved' ELSE 'Rejected' END AS "Decision",
        e."CreatedUser" AS "Decided by", e."Note" AS "Note", e."ReturnedDate" AS "Returned", e."ReturnedUser" AS "Returned by"
FROM "EntityApproval" e CROSS JOIN w LEFT JOIN rn ON e."EntityApprovalKindId" = 16 AND rn.id = e."EntityId"
WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t ORDER BY e."CreatedDate" DESC LIMIT 1000$cmd$, 50, 1, 12, 4,
        NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Decided', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Kind', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Entity', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Version', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Decision', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Decided by', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Returned', 4, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.ConfigurationChangeLog'), 'Returned by', 1, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('04f054a0-3f9f-95ab-99d3-cd712fc5b88b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.CaseSuppressionRequests', 'Case suppression requests',
        'Requests to suppress alerts for a case, with their state and who decided.', $cmd$SELECT s."Id" AS "Request",
        s."CaseKeyValue" AS "Key", CASE s."StateId"
                                       WHEN 1 THEN 'Pending'
                                       WHEN 2 THEN 'Approved'
                                       WHEN 3 THEN 'Rejected'
                                       ELSE 'Retracted' END AS "State",
        s."CreatedUser" AS "Requested by", s."CreatedDate" AS "Requested", s."DecidedUser" AS "Decided by",
        s."DecidedDate" AS "Decided", s."ExpiryDate" AS "Expires", s."Reason" AS "Reason"
FROM "CaseSuppression" s ORDER BY s."CreatedDate" DESC LIMIT 500$cmd$, 60, 1, 12, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Request', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Key', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'State', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Requested by', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Requested', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Decided by', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Decided', 4, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Expires', 4, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CaseSuppressionRequests'), 'Reason', 1, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e0fb2c90-b392-ba21-7074-75ede2e4e30d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.LegalHoldsPlacedAndLifted', 'Legal holds placed and lifted',
        'Legal holds placed on cases and the cases they were lifted from.', $cmd$SELECT e."CreatedDate" AS "When",
        CASE e."CaseEventTypeId" WHEN 32 THEN 'Placed' ELSE 'Lifted' END AS "Hold", e."CaseId" AS "Case",
        e."CaseKeyValue" AS "Key", e."CreatedUser" AS "By", e."After" AS "Reason"
FROM "CaseEvent" e WHERE e."CaseEventTypeId" IN (32, 33) ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$, 70, 1, 6, 3,
        NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'Hold', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'Case', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'Key', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'By', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.LegalHoldsPlacedAndLifted'), 'Reason', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('c6d85be5-b767-1740-3d6f-7a92ac7bd121',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Executive.AuditReadiness'),
        'Executive.AuditReadiness.CasesSampledForQualityReviewByMonth', 'Cases sampled for quality review by month',
        'Closed cases and how many were sampled for review, by month.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(date_trunc('month', cs."ClosedDate"), 'YYYY-MM') AS "Month", count(*) AS "Closed",
        count(*) FILTER (WHERE EXISTS (SELECT 1 FROM "Case" c WHERE c."Id" = cs."Id" AND c."QaSampleStatusId" = 2)) AS "Sampled for review",
        round(100.0 *
              count(*) FILTER (WHERE EXISTS (SELECT 1 FROM "Case" c WHERE c."Id" = cs."Id" AND c."QaSampleStatusId" = 2)) / count(*),
              1) AS "Sampled %"
FROM cs WHERE cs.closed AND cs."ClosedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months')
GROUP BY date_trunc('month', cs."ClosedDate") ORDER BY date_trunc('month', cs."ClosedDate")$cmd$, 80, 1, 6, 3, NULL,
        NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CasesSampledForQualityReviewByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CasesSampledForQualityReviewByMonth'), 'Closed', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CasesSampledForQualityReviewByMonth'), 'Sampled for review', 2, 3, 2,
        1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Executive.AuditReadiness.CasesSampledForQualityReviewByMonth'), 'Sampled %', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('05fd2b82-8cc9-f254-12ab-919609613104', 'Rules.ActivationRulePerformance', 'Rules: Activation Rule Performance',
        'How each activation rule behaves: activations and hit rates over time, alerts by rule, weekday and hour, entities with most alerts, silent rules and a league table.',
        1, 12, 120, 120, 7, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('26886e25-f6dc-ad83-618a-52c39bd4d423',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6ebdb200-05dd-0af8-df60-87da3b618a15',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.To', 'To', 'How many days before today the period ends. 0 means today.', 4,
        '0', 0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('902f0301-47f6-8b98-8edf-f255ae58e660',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.RuleName', 'Rule_Name',
        'The activation rule to show, or % for every rule. A name may contain % as a wildcard.', 1, '%', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f8b04306-797d-f60a-1488-f3d4dcba550f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.ActivationsAndHitRateByDay', 'Activations and hit rate by day',
        'Activations and the share of evaluations that activated, by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        h AS (
    SELECT r."Name" AS rule_name, h."CreatedDate", h."EvaluationCounter" AS ev, h."ActivationCounter" AS act
    FROM "EntityAnalysisModelActivationRuleCounterHistory" h
    JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = h."EntityAnalysisModelActivationRuleId"
    JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)
    CROSS JOIN w WHERE h."CreatedDate" >= w.f AND h."CreatedDate" < w.t
)
SELECT to_char(date_trunc('day', h."CreatedDate"), 'YYYY-MM-DD') AS "Day", sum(h.act) AS "Activations",
        round(100.0 * sum(h.act) / NULLIF(sum(h.ev), 0), 2) AS "Hit rate %"
FROM h GROUP BY date_trunc('day', h."CreatedDate") ORDER BY date_trunc('day', h."CreatedDate")$cmd$, 10, 0, 8, 3, NULL,
        NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ActivationsAndHitRateByDay'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ActivationsAndHitRateByDay'), 'Activations', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ActivationsAndHitRateByDay'), 'Hit rate %', 3, 3, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('74aa2fb3-9444-c62d-9204-1adba2403be2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.HitRateByRule', 'Hit rate by rule',
        'Evaluations, activations and hit rate for each rule.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        h AS (
    SELECT r."Name" AS rule_name, h."CreatedDate", h."EvaluationCounter" AS ev, h."ActivationCounter" AS act
    FROM "EntityAnalysisModelActivationRuleCounterHistory" h
    JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = h."EntityAnalysisModelActivationRuleId"
    JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)
    CROSS JOIN w WHERE h."CreatedDate" >= w.f AND h."CreatedDate" < w.t
)
SELECT h.rule_name AS "Rule", sum(h.ev) AS "Evaluations", sum(h.act) AS "Activations",
        round(100.0 * sum(h.act) / NULLIF(sum(h.ev), 0), 2) AS "Hit rate %"
FROM h GROUP BY h.rule_name HAVING sum(h.ev) > 0 ORDER BY 4 DESC$cmd$, 20, 1, 4, 3, NULL, NULL, 2, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRule'), 'Rule', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRule'), 'Evaluations', 3, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRule'), 'Activations', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRule'), 'Hit rate %', 3, 4, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('917b8d2f-753a-0643-fe18-6d5739d0bb7e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.HitRateByRuleAndWeek', 'Hit rate by rule and week',
        'The hit rate of each rule in each week.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        h AS (
    SELECT r."Name" AS rule_name, h."CreatedDate", h."EvaluationCounter" AS ev, h."ActivationCounter" AS act
    FROM "EntityAnalysisModelActivationRuleCounterHistory" h
    JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = h."EntityAnalysisModelActivationRuleId"
    JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)
    CROSS JOIN w WHERE h."CreatedDate" >= w.f AND h."CreatedDate" < w.t
)
SELECT h.rule_name AS "Rule", to_char(date_trunc('week', h."CreatedDate"), 'IYYY-"W"IW') AS "Week",
        round(100.0 * sum(h.act) / NULLIF(sum(h.ev), 0), 2) AS "Hit rate %"
FROM h GROUP BY h.rule_name,
        date_trunc('week', h."CreatedDate") HAVING sum(h.ev) > 0 ORDER BY date_trunc('week', h."CreatedDate"), 1$cmd$,
        30, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRuleAndWeek'), 'Rule', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRuleAndWeek'), 'Week', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.HitRateByRuleAndWeek'), 'Hit rate %', 3, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('416d1047-73f4-3013-bcc5-b5ae3e83385c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.AlertsByRuleAndDay', 'Alerts by rule and day',
        'Alerts raised by each rule on each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', a."CreatedDate"), 'YYYY-MM-DD') AS "Day", k.rule_name AS "Rule", count(*) AS "Alerts"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY date_trunc('day', a."CreatedDate"), k.rule_name ORDER BY date_trunc('day', a."CreatedDate"), 2$cmd$, 40, 0, 6,
        3, NULL, NULL, 9, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByRuleAndDay'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByRuleAndDay'), 'Rule', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByRuleAndDay'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ce6337c6-5134-98f2-b180-cff8709dbe47',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.PrevailingRuleAgainstAllFirings', 'Prevailing rule against all firings',
        'How often each rule was the prevailing rule of an alert against how often it fired.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT k.rule_name AS "Rule", CASE
                                             WHEN a."Json" ->>'prevailingEntityAnalysisModelActivationRuleName' = k.rule_name
                                                 THEN 'Prevailing'
                                             ELSE 'Also fired' END AS "Role in the alert", count(*) AS "Alerts"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 50, 0, 6, 3, NULL, NULL, 4, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.PrevailingRuleAgainstAllFirings'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.PrevailingRuleAgainstAllFirings'), 'Role in the alert', 1, 2, 3,
        1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.PrevailingRuleAgainstAllFirings'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9729c6d3-d411-2d8d-35c7-42e876ebfee5',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.ResponseElevationByRule', 'Response elevation by rule',
        'Average and highest response elevation of the alerts of each rule.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT k.rule_name AS "Rule", round(avg(a."ResponseElevation")::numeric, 2) AS "Mean elevation",
        round(max(a."ResponseElevation")::numeric, 2) AS "Maximum elevation", count(*) AS "Alerts"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY 1 ORDER BY 2 DESC$cmd$, 60, 1, 6, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ResponseElevationByRule'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ResponseElevationByRule'), 'Mean elevation', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ResponseElevationByRule'), 'Maximum elevation', 3, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.ResponseElevationByRule'), 'Alerts', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5228b8dd-08b2-3634-0221-8eecb26993f5',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.AlertsByWeekdayAndHour', 'Alerts by weekday and hour',
        'A heatmap of alerts by weekday and hour.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(a."CreatedDate", 'ID') || ' ' || to_char(a."CreatedDate", 'Dy') AS "Weekday",
        to_char(a."CreatedDate", 'HH24') AS "Hour", count(*) AS "Alerts"
FROM "Archive" a CROSS JOIN w WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 80, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByWeekdayAndHour'), 'Weekday', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByWeekdayAndHour'), 'Hour', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.AlertsByWeekdayAndHour'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1080074a-6d09-d4b5-0913-0dab4603807f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts', 'Entities with the most alerts',
        'The entities that triggered most alerts, with the rule and latest alert.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT a."EntryKeyValue" AS "Entity", k.rule_name AS "Rule", count(*) AS "Alerts", max(a."CreatedDate") AS "Latest"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t AND k.rule_name LIKE @Rule_Name AND a."EntryKeyValue" IS NOT NULL
GROUP BY 1, 2 ORDER BY 3 DESC, 1 LIMIT 50$cmd$, 90, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts'), 'Entity', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts'), 'Rule', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts'), 'Alerts', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.EntitiesWithTheMostAlerts'), 'Latest', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d1fff1f9-4d96-0b8a-45a1-c89ebee6d80a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.RulesThatDidNotFire', 'Rules that did not fire',
        'Active rules that raised no alert in the period.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT DISTINCT k.rule_name FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
)
SELECT r."Name" AS "Rule", r."Version" AS "Version", r."CreatedUser" AS "Made by", r."CreatedDate" AS "Created", CASE
                                                                                                                                   WHEN r."EnableCaseWorkflow" = 1
                                                                                                                                       THEN 'Opens cases'
                                                                                                                                   ELSE 'Does not open cases' END AS "Configured"
FROM "EntityAnalysisModelActivationRule" r
WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL) AND r."Active" = 1 AND coalesce(r."Shadow", 0) = 0 AND NOT EXISTS (SELECT 1 FROM fired f WHERE f.rule_name = r."Name") ORDER BY r."Name" LIMIT 500$cmd$,
        100, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RulesThatDidNotFire'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RulesThatDidNotFire'), 'Version', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RulesThatDidNotFire'), 'Made by', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RulesThatDidNotFire'), 'Created', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RulesThatDidNotFire'), 'Configured', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bc4a0750-4348-f372-12a7-3453ebd66524',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ActivationRulePerformance'),
        'Rules.ActivationRulePerformance.RuleLeagueTable', 'Rule league table',
        'Every rule ranked by alerts with its hit rate, cases and precision.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        ar AS (
    SELECT k.rule_name, a."EntityAnalysisModelInstanceEntryGuid" AS g, a."CreatedDate"
    FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        tx AS (SELECT count(*) AS n FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t)
SELECT ar.rule_name AS "Rule", count(*) AS "Alerts", round(100.0 * count(*) / NULLIF(tx.n, 0), 2) AS "Hit rate %",
        count(cs."Id") AS "Cases", count(*) FILTER (WHERE cs.closed) AS "Closed",
        count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS "Confirmed",
        round(100.0 * count(*) FILTER (WHERE cs.closed AND cs.confirmed) / NULLIF(count(*) FILTER (WHERE cs.closed), 0), 1) AS "Precision %",
        round(100.0 * count(*) FILTER (WHERE cs.closed AND cs.fp) / NULLIF(count(*) FILTER (WHERE cs.closed), 0), 1) AS "False-positive %"
FROM ar CROSS JOIN tx LEFT JOIN cs ON cs.entry_guid = ar.g GROUP BY ar.rule_name, tx.n ORDER BY 2 DESC LIMIT 500$cmd$,
        110, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Alerts', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Hit rate %', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Cases', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Closed', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Confirmed', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'Precision %', 3, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ActivationRulePerformance.RuleLeagueTable'), 'False-positive %', 3, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('4d5df929-a2f0-6b02-8909-0603c457a79d', 'Rules.OutcomesAndPrecision', 'Rules: Outcomes and Precision',
        'What became of the alerts each rule raised: precision, close reasons, time to close, analyst hours lost to false positives, confirmed value and cumulative gains.',
        1, 12, 120, 120, 8, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('cf9ec558-ecbd-5060-4c55-825394921dbf',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('51e4d5e7-1402-a5dc-18c1-3abde9617a6b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('407772fa-ba5b-0e44-411a-6514b1df4a25',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.RuleName', 'Rule_Name',
        'The activation rule to show, or % for every rule. A name may contain % as a wildcard.', 1, '%', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('279b5ef7-cd15-d2f3-a558-2fdb5a8e8e34',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.MinutesPerCase', 'Minutes_Per_Case',
        'The average minutes an analyst spends on a case, used to estimate analyst effort.', 3, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e4ad9fe5-183b-31ab-ba59-00fee0898104',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.PrecisionByRule', 'Precision by rule',
        'The share of each rule''s closed cases that were confirmed.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", count(*) AS "Closed",
        count(*) FILTER (WHERE cs.confirmed) AS "Confirmed",
        round(100.0 * count(*) FILTER (WHERE cs.confirmed) / count(*), 1) AS "Precision %"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1 ORDER BY 4 DESC$cmd$,
        10, 1, 4, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByRule'), 'Rule', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByRule'), 'Closed', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByRule'), 'Confirmed', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByRule'), 'Precision %', 3, 4, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b26b4542-2e5f-3691-0362-70a0f054ec0a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.CloseReasonsByRule', 'Close reasons by rule',
        'Why the cases of each rule were closed.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", CASE cs."ClosedReasonId"
                                                                WHEN 1 THEN 'False positive: known activity'
                                                                WHEN 2 THEN 'False positive: rule too broad'
                                                                WHEN 3 THEN 'Duplicate'
                                                                WHEN 4 THEN 'Insufficient evidence'
                                                                WHEN 5 THEN 'Reported'
                                                                WHEN 6 THEN 'Fraud confirmed'
                                                                WHEN 7 THEN 'Customer explained'
                                                                WHEN 8 THEN 'Other'
                                                                ELSE 'No reason recorded' END AS "Reason", count(*) AS "Cases"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 20, 0, 8, 3, NULL, NULL, 6, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CloseReasonsByRule'), 'Rule', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CloseReasonsByRule'), 'Reason', 1, 2, 3, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CloseReasonsByRule'), 'Cases', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8ca4f2a3-2100-fe09-e093-65b5c96a43e7',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.CasesOpenedAndClosedByRule', 'Cases opened and closed by rule',
        'Cases opened and closed for each rule.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule",
        count(*) FILTER (WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t) AS "Opened",
        count(*) FILTER (WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t) AS "Closed"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid GROUP BY 1 ORDER BY 2 DESC$cmd$, 30, 0, 6, 3, NULL, NULL,
        16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CasesOpenedAndClosedByRule'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CasesOpenedAndClosedByRule'), 'Opened', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CasesOpenedAndClosedByRule'), 'Closed', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2ac0e260-c27e-6494-789e-b4204271cd9d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.MedianDaysToCloseByRule', 'Median days to close by rule',
        'The median days the cases of each rule took to close.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", round(
                (percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 86400.0)):: numeric,
                2) AS "Median days"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        40, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.MedianDaysToCloseByRule'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.MedianDaysToCloseByRule'), 'Median days', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6315cf1e-d646-2589-dfff-fa522961ebd7',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.AnalystHoursSpentOnFalsePositivesByRule',
        'Analyst hours spent on false positives by rule',
        'Estimated analyst hours lost to false positives for each rule.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", round((count(*) * @Minutes_Per_Case / 60.0):: numeric, 1) AS "Hours"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs.fp AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        50, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.AnalystHoursSpentOnFalsePositivesByRule'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.AnalystHoursSpentOnFalsePositivesByRule'), 'Hours', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5e1f8acf-5471-83a5-7bbb-1cffb83f5fdd',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.ConfirmedValueByRule', 'Confirmed value by rule',
        'The value confirmed as suspicious for each rule.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        csj AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", round(sum(coalesce(cs."RiskValue", 0))::numeric, 0) AS "Confirmed value"
FROM csj cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs.confirmed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1 ORDER BY 2 DESC NULLS LAST,
        1$cmd$, 60, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.ConfirmedValueByRule'), 'Rule', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.ConfirmedValueByRule'), 'Confirmed value', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('eaf8de8a-8c66-a1c2-8590-f77653e6f69b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.PrecisionByMonthForOneRule', 'Precision by month for one rule',
        'The precision of the chosen rule in each month.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT to_char(date_trunc('month', cs."ClosedDate"), 'YYYY-MM') AS "Month", count(*) AS "Closed",
        round(100.0 * count(*) FILTER (WHERE cs.confirmed) / count(*), 1) AS "Precision %"
FROM cs JOIN rl ON rl."Guid" = cs.rule_guid AND rl."Name" LIKE @Rule_Name
WHERE cs.closed AND cs."ClosedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months')
GROUP BY date_trunc('month', cs."ClosedDate") ORDER BY date_trunc('month', cs."ClosedDate")$cmd$, 70, 1, 6, 3, NULL,
        NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByMonthForOneRule'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByMonthForOneRule'), 'Closed', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.PrecisionByMonthForOneRule'), 'Precision %', 3, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6a6656aa-d4f7-7be9-b9c8-be619b2f92ee',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.CumulativeGainsByResponseElevation', 'Cumulative gains by response elevation',
        'How much of the confirmed activity is captured by taking alerts in order of response elevation.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        csj AS (
    SELECT c."Id", c."Json" AS json, c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rk AS (
    SELECT cs.confirmed, ntile(10) OVER (ORDER BY (cs.json->'responseElevation'->>'value')::double precision DESC) AS decile
    FROM csj cs CROSS JOIN w
    WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t AND cs.json->'responseElevation'->>'value' IS NOT NULL
),
        d AS (SELECT decile, count(*) FILTER (WHERE confirmed) AS hits FROM rk GROUP BY decile)
SELECT 'Top ' || (d.decile * 10) || '%' AS "Decile",
        round(100.0 * sum(d.hits) OVER (ORDER BY d.decile) / NULLIF(sum(d.hits) OVER (), 0), 1) AS "Confirmed captured %",
        d.decile * 10.0 AS "Random %"
FROM d ORDER BY d.decile$cmd$, 80, 0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CumulativeGainsByResponseElevation'), 'Decile', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CumulativeGainsByResponseElevation'), 'Confirmed captured %', 3, 2,
        2, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.CumulativeGainsByResponseElevation'), 'Random %', 3, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('dfd555e1-5b54-6bac-86de-ee9113eb1ae0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OutcomesAndPrecision'),
        'Rules.OutcomesAndPrecision.OutcomesByRule', 'Outcomes by rule',
        'The outcomes of the closed cases of each rule with the first and last closing.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser", c."RiskValue",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", CASE cs."ClosedReasonId"
                                                                WHEN 1 THEN 'False positive: known activity'
                                                                WHEN 2 THEN 'False positive: rule too broad'
                                                                WHEN 3 THEN 'Duplicate'
                                                                WHEN 4 THEN 'Insufficient evidence'
                                                                WHEN 5 THEN 'Reported'
                                                                WHEN 6 THEN 'Fraud confirmed'
                                                                WHEN 7 THEN 'Customer explained'
                                                                WHEN 8 THEN 'Other'
                                                                ELSE 'No reason recorded' END AS "Outcome",
        count(*) AS "Cases", min(cs."ClosedDate") AS "First closed", max(cs."ClosedDate") AS "Last closed"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY 1,
        2 ORDER BY 1, 3 DESC LIMIT 500$cmd$, 90, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.OutcomesByRule'), 'Rule', 1, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.OutcomesByRule'), 'Outcome', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.OutcomesByRule'), 'Cases', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.OutcomesByRule'), 'First closed', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OutcomesAndPrecision.OutcomesByRule'), 'Last closed', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('ebf94f4c-588d-630f-f29c-38032631d3b8', 'Rules.OverlapAndRedundancy', 'Rules: Overlap and Redundancy',
        'Which rules raise the same alerts: rules that fire together, alerts only one rule raised and rule pairs ranked by overlap, to show which rules are redundant.',
        1, 12, 120, 120, 9, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a6fe69c8-6718-993c-afe0-93bc3e233ed8',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.From', 'From', 'How many days before today the period starts.', 4, '14', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9e8d5d7a-0dda-2201-8878-42ca2f37bb63',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8182e09b-fc79-44ee-e8ea-b6f1e6c3dbe3',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.RulesThatFireTogether', 'Rules that fire together',
        'How often pairs of rules fire on the same alert.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT a."Id", k.rule_name FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
)
SELECT f1.rule_name AS "Rule", f2.rule_name AS "Also fired",
        count(*) AS "Alerts" FROM fired f1 JOIN fired f2 ON f1."Id" = f2."Id" AND f1.rule_name <> f2.rule_name GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 10, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulesThatFireTogether'), 'Rule', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulesThatFireTogether'), 'Also fired', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulesThatFireTogether'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d7456e2d-05c1-a08e-0e02-0b899c9f0e8e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised', 'Alerts only this rule raised',
        'Alerts that only one rule raised, as a count and a share.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT a."Id", k.rule_name FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        n AS (SELECT "Id", count(*) AS c FROM fired GROUP BY "Id")
SELECT f.rule_name AS "Rule", count(*) AS "Alerts", count(*) FILTER (WHERE n.c = 1) AS "Unique alerts",
        round(100.0 * count(*) FILTER (WHERE n.c = 1) / count(*), 1) AS "Unique %"
FROM fired f JOIN n ON n."Id" = f."Id" GROUP BY f.rule_name ORDER BY 3 DESC$cmd$, 20, 1, 6, 3, NULL, NULL, 2, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised'), 'Alerts', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised'), 'Unique alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsOnlyThisRuleRaised'), 'Unique %', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b843e328-7f78-33fc-3251-f801991446ff',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule',
        'Share of each rule''s alerts also caught by another rule',
        'For each rule, the share of its alerts that another rule also raised.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT a."Id", k.rule_name FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        n AS (SELECT "Id", count(*) AS c FROM fired GROUP BY "Id")
SELECT f.rule_name AS "Rule", count(*) AS "Alerts", count(*) FILTER (WHERE n.c > 1) AS "Also caught by another",
        round(100.0 * count(*) FILTER (WHERE n.c > 1) / count(*), 1) AS "Overlap %"
FROM fired f JOIN n ON n."Id" = f."Id" GROUP BY f.rule_name ORDER BY 4 DESC LIMIT 500$cmd$, 30, 1, 6, 3, NULL, NULL,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule'), 'Rule', 1, 1, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule'), 'Alerts', 2, 2,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule'),
        'Also caught by another', 2, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.ShareOfEachRuleSAlertsAlsoCaughtByAnotherRule'), 'Overlap %', 3, 4,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8c1b0a2b-c165-cc18-5112-d68395277875',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap', 'Rule pairs ranked by overlap',
        'Pairs of rules ranked by how much their alerts overlap, with a finding.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT a."Id", k.rule_name FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        t AS (SELECT rule_name, count(*) AS n FROM fired GROUP BY rule_name),
        pr AS (SELECT f1.rule_name AS a, f2.rule_name AS b, count(*) AS both_n FROM fired f1 JOIN fired f2 ON f1."Id" = f2."Id" AND f1.rule_name < f2.rule_name GROUP BY 1, 2)
SELECT pr.a AS "Rule", pr.b AS "Other rule", pr.both_n AS "Both fired",
        round(100.0 * pr.both_n / (ta.n + tb.n - pr.both_n), 1) AS "Overlap of the two %",
        CASE
            WHEN 100.0 * pr.both_n / (ta.n + tb.n - pr.both_n) > 90 THEN 'Candidate to retire'
            ELSE 'Keep' END AS "Finding"
FROM pr JOIN t ta ON ta.rule_name = pr.a JOIN t tb ON tb.rule_name = pr.b ORDER BY 4 DESC LIMIT 25$cmd$, 40, 1, 6, 3,
        NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap'), 'Other rule', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap'), 'Both fired', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap'), 'Overlap of the two %', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.RulePairsRankedByOverlap'), 'Finding', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('33b293bc-193e-051d-ae81-bacfb9dbef7c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.OverlapAndRedundancy'),
        'Rules.OverlapAndRedundancy.AlertsByNumberOfRulesFired', 'Alerts by number of rules fired',
        'How many alerts were raised by one, two or more rules.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        fired AS (
    SELECT a."Id", k.rule_name FROM "Archive" a CROSS JOIN w
    CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'activation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
),
        n AS (SELECT "Id", count(*) AS c FROM fired GROUP BY "Id")
SELECT n.c || CASE WHEN n.c = 1 THEN ' rule' ELSE ' rules' END AS "Rules fired",
        count(*) AS "Alerts" FROM n GROUP BY n.c ORDER BY n.c$cmd$, 50, 0, 6, 2, NULL, NULL, 1, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsByNumberOfRulesFired'), 'Rules fired', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.OverlapAndRedundancy.AlertsByNumberOfRulesFired'), 'Alerts', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('133a5dbd-3fcb-ee0b-e459-ea3a2218bd84', 'Rules.ShadowAndTuningEvidence', 'Rules: Shadow and Tuning Evidence',
        'The evidence for tuning a rule before it goes live: shadow rule matches, their overlap with live rules, backtest results and the outcomes of alerts by rule.',
        1, 12, 120, 120, 10, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('be626d63-19e8-bdc6-1cd2-0ab8801ebce0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e9525107-58d0-68f2-af72-6485ec62d367',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0',
        0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f7a5d4de-4d33-0c5a-2a74-951ad1783427',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.RuleName', 'Rule_Name',
        'The activation rule to show, or % for every rule. A name may contain % as a wildcard.', 1, '%', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b27f29f3-d010-5577-3426-094b5330ed87',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.ShadowMatchesByDay', 'Shadow matches by day',
        'Matches of each shadow rule by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', a."CreatedDate"), 'YYYY-MM-DD') AS "Day", k.rule_name AS "Shadow rule", count(*) AS "Matches"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'shadowActivation', '{}'::jsonb)) AS k(rule_name)
WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY date_trunc('day', a."CreatedDate"),
        k.rule_name ORDER BY date_trunc('day', a."CreatedDate"), 2$cmd$, 10, 0, 6, 3, NULL, NULL, 7, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesByDay'), 'Shadow rule', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesByDay'), 'Matches', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('365b5487-0c8d-800c-7a43-8a76a19731f2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules', 'Shadow rules against live rules',
        'How much the shadow rules overlap with live rules and what they would add.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT k.rule_name AS "Shadow rule", count(*) AS "Matches",
        count(*) FILTER (WHERE a."ActivationRuleCount" > 0) AS "Also alerted by a live rule",
        count(*) FILTER (WHERE a."ActivationRuleCount" = 0) AS "Net new",
        round(100.0 * count(*) FILTER (WHERE a."ActivationRuleCount" > 0) / count(*), 1) AS "Overlap %"
FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'shadowActivation', '{}'::jsonb)) AS k(rule_name)
WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC LIMIT 500$cmd$, 20, 1, 6, 3, NULL,
        NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules'), 'Shadow rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules'), 'Matches', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules'), 'Also alerted by a live rule', 2,
        3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules'), 'Net new', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowRulesAgainstLiveRules'), 'Overlap %', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('63ed4376-0d54-a0ac-9178-43ffa49247d2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed',
        'Shadow matches on entities later confirmed',
        'Shadow rule matches on entities that later had a confirmed case.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        sh AS (
    SELECT k.rule_name, a."EntryKeyValue" AS entity, a."CreatedDate"
    FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_object_keys(COALESCE(a."Json"->'shadowActivation', '{}'::jsonb)) AS k(rule_name)
    WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
)
SELECT sh.rule_name AS "Shadow rule", count(*) AS "Matches",
        count(*) FILTER (WHERE EXISTS (SELECT 1 FROM cs WHERE cs."CaseKeyValue" = sh.entity AND cs.closed AND cs.confirmed)) AS "On entities with a confirmed case",
        round(100.0 *
              count(*) FILTER (WHERE EXISTS (SELECT 1 FROM cs WHERE cs."CaseKeyValue" = sh.entity AND cs.closed AND cs.confirmed)) / count(*),
              1) AS "Confirmed share %"
FROM sh GROUP BY sh.rule_name ORDER BY 2 DESC LIMIT 500$cmd$, 30, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed'), 'Shadow rule', 1, 1,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed'), 'Matches', 2, 2, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed'),
        'On entities with a confirmed case', 2, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.ShadowMatchesOnEntitiesLaterConfirmed'), 'Confirmed share %', 3,
        4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('c6d77d86-6495-1afa-acdc-1c57ad7536bf',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.BacktestRegister', 'Backtest register',
        'Every backtest run with its rows scanned, hits, precision and recall.', $cmd$SELECT r."Name" AS "Rule",
        b."CreatedDate" AS "Run", b."CreatedUser" AS "Run by", b."Scanned" AS "Scanned",
        (b."Result" ->>'Fired')::bigint AS "Fired",
        (b."Result" ->>'TruePositives')::bigint AS "True positives",
        (b."Result" ->>'FalsePositives')::bigint AS "False positives",
        (b."Result" ->>'FalseNegatives')::bigint AS "False negatives",
        round(100.0 * (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalsePositives')::numeric, 0), 1) AS "Precision %",
        round(100.0 * (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalseNegatives')::numeric, 0), 1) AS "Recall %",
        round(extract(epoch FROM (b."CompletedDate" - b."StartedDate")))::integer AS "Seconds"
FROM "EntityAnalysisModelBacktestInstance" b LEFT JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = b."RuleId"
WHERE (b."Deleted" = 0 OR b."Deleted" IS NULL) AND b."Status" = 3 ORDER BY b."CreatedDate" DESC LIMIT 200$cmd$, 40, 1,
        6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Run', 4, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Run by', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Scanned', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Fired', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'True positives', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'False positives', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'False negatives', 2, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Precision %', 3, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Recall %', 3, 10, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestRegister'), 'Seconds', 2, 11, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e3d2df90-33ee-bc23-d6dc-5a55da8811d4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.BacktestPrecisionAndRecallForOneRule',
        'Backtest precision and recall for one rule',
        'Precision and recall of the chosen rule across its backtest runs.',
        $cmd$SELECT to_char(b."CreatedDate", 'YYYY-MM-DD') AS "Run",
        round(100.0 * (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalsePositives')::numeric, 0), 1) AS "Precision %",
        round(100.0 *
              (b."Result" ->>'TruePositives')::numeric / NULLIF((b."Result"->>'TruePositives')::numeric + (b."Result"->>'FalseNegatives')::numeric, 0),
              1) AS "Recall %"
FROM "EntityAnalysisModelBacktestInstance" b JOIN "EntityAnalysisModelActivationRule" r ON r."Id" = b."RuleId" AND r."Name" LIKE @Rule_Name
WHERE (b."Deleted" = 0 OR b."Deleted" IS NULL) AND b."Status" = 3 ORDER BY b."CreatedDate"$cmd$, 50, 0, 6, 3, NULL,
        NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestPrecisionAndRecallForOneRule'), 'Run', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestPrecisionAndRecallForOneRule'), 'Precision %', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.BacktestPrecisionAndRecallForOneRule'), 'Recall %', 3, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('600cae55-a2c2-5b65-e15b-49868e2d4ade',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.ShadowAndTuningEvidence'),
        'Rules.ShadowAndTuningEvidence.AboveTheLineAlertOutcomesByRule', 'Above the line: alert outcomes by rule',
        'Outcomes of the alerts of each rule, to judge where to set the line.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule", CASE
                                                                WHEN NOT cs.closed THEN 'Open'
                                                                WHEN cs.confirmed THEN 'Confirmed'
                                                                WHEN cs.fp THEN 'False positive'
                                                                ELSE 'Other closed' END AS "Outcome", count(*) AS "Alerts"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 60, 0, 6, 3, NULL, NULL, 5, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.AboveTheLineAlertOutcomesByRule'), 'Rule', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.AboveTheLineAlertOutcomesByRule'), 'Outcome', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.ShadowAndTuningEvidence.AboveTheLineAlertOutcomesByRule'), 'Alerts', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('51274c0f-d8ce-349a-e73a-2ac5d277d187', 'Rules.GatewayAndSampling', 'Rules: Gateway and Sampling',
        'The gateway rules that decide which transactions are evaluated, how often they match, and the sample executions that were run.',
        1, 12, 120, 120, 11, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('dac9147e-33ac-957e-53f4-16757cca8adf',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.GatewayAndSampling'),
        'Rules.GatewayAndSampling.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6c09dbbb-83f6-5b05-c25b-88609dc1dd04',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.GatewayAndSampling'),
        'Rules.GatewayAndSampling.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3d832d42-a07f-46eb-6fe8-da76ce7b8ed0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.GatewayAndSampling'),
        'Rules.GatewayAndSampling.GatewayRuleInventory', 'Gateway rule inventory',
        'The gateway rules with their sample size, version and activations.', $cmd$SELECT g."Name" AS "Gateway rule",
        CASE WHEN g."Active" = 1 THEN 'Yes' ELSE 'No' END AS "Active", g."GatewaySample" AS "Sample",
        g."MaxResponseElevation" AS "Maximum elevation", g."Version" AS "Version",
        g."ActivationCounter" AS "Activations", g."CreatedUser" AS "Made by", g."CreatedDate" AS "Created"
FROM "EntityAnalysisModelGatewayRule" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL) ORDER BY g."Name" LIMIT 500$cmd$,
        10, 1, 12, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Gateway rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Active', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Sample', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Maximum elevation', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Version', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Activations', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Made by', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayRuleInventory'), 'Created', 4, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f7b236c6-67bd-cd75-0758-2aa038ae6f78',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.GatewayAndSampling'),
        'Rules.GatewayAndSampling.GatewayEvaluationsAndMatchesByDay', 'Gateway evaluations and matches by day',
        'Gateway matches and the match rate by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', h."CreatedDate"), 'YYYY-MM-DD') AS "Day", sum(h."ActivationCounter") AS "Matches",
        round(100.0 * sum(h."ActivationCounter") / NULLIF(sum(h."EvaluationCounter"), 0), 2) AS "Match rate %"
FROM "EntityAnalysisModelGatewayRuleCounterHistory" h JOIN "EntityAnalysisModelGatewayRule" g ON g."Id" = h."EntityAnalysisModelGatewayRuleId" JOIN "EntityAnalysisModel" m ON m."Id" = g."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE h."CreatedDate" >= w.f AND h."CreatedDate" < w.t
GROUP BY date_trunc('day', h."CreatedDate") ORDER BY date_trunc('day', h."CreatedDate")$cmd$, 20, 0, 6, 3, NULL, NULL,
        16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayEvaluationsAndMatchesByDay'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayEvaluationsAndMatchesByDay'), 'Matches', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.GatewayEvaluationsAndMatchesByDay'), 'Match rate %', 3, 3, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d0cfc962-bc59-8f13-5435-fd332c3cf4f3',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Rules.GatewayAndSampling'),
        'Rules.GatewayAndSampling.SampleExecutions', 'Sample executions',
        'Sample runs with their period, rows returned, response time and outcome.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT s."CreatedDate" AS "Run", s."CreatedUser" AS "Run by", s."DateFrom" AS "From", s."DateTo" AS "To",
        s."Sample" AS "Sample", s."RowCount" AS "Rows", s."ResponseTime" AS "Response time",
        CASE
            WHEN s."InError" = 1 THEN 'Failed'
            ELSE 'Succeeded' END AS "Outcome"
FROM "EntityAnalysisModelSampleExecutionLog" s JOIN "EntityAnalysisModel" m ON m."Id" = s."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE s."CreatedDate" >= w.f AND s."CreatedDate" < w.t ORDER BY s."CreatedDate" DESC LIMIT 200$cmd$,
        30, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Run', 4, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Run by', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'From', 4, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'To', 4, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Sample', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Rows', 2, 6, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Response time', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Rules.GatewayAndSampling.SampleExecutions'), 'Outcome', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('2088b5d1-f3d9-a1e5-b0a2-3d6b62ba3607', 'Monitoring.TransactionVolumes', 'Monitoring: Transaction Volumes',
        'How many transactions the platform sees and how they are distributed by day, weekday and hour, with the highest response elevations and the tags applied.',
        1, 12, 120, 120, 12, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f470d9b9-1258-d570-77af-16f837439a87',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('539bb854-fc42-5fea-5100-a6810c9e6139',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0',
        0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('22e6ed50-b500-79fc-26ac-20adf05451d9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.TransactionsByDay', 'Transactions by day', 'Transactions received each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', a."CreatedDate"), 'YYYY-MM-DD') AS "Day", count(*) AS "Transactions" FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t
GROUP BY date_trunc('day', a."CreatedDate") ORDER BY date_trunc('day', a."CreatedDate")$cmd$, 10, 0, 8, 3, NULL, NULL,
        1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TransactionsByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TransactionsByDay'), 'Transactions', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e5a3bf90-9dfc-a5ba-f789-9c8410ffdc8c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.TransactionsByWeekdayAndHour', 'Transactions by weekday and hour',
        'A heatmap of transactions by weekday and hour.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(a."CreatedDate", 'ID') || ' ' || to_char(a."CreatedDate", 'Dy') AS "Weekday",
        to_char(a."CreatedDate", 'HH24') AS "Hour", count(*) AS "Transactions"
FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY 1, 2 ORDER BY 1, 2$cmd$,
        20, 0, 4, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TransactionsByWeekdayAndHour'), 'Weekday', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TransactionsByWeekdayAndHour'), 'Hour', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TransactionsByWeekdayAndHour'), 'Transactions', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a1295290-93f6-62ea-fc35-f68e0547ceeb',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.ResponseElevationByDay', 'Response elevation by day',
        'Transactions each day by band of response elevation.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', a."CreatedDate"), 'YYYY-MM-DD') AS "Day",
        CASE
            WHEN a."ResponseElevation" < 0.5 THEN '1: below 0.5'
            WHEN a."ResponseElevation" < 1 THEN '2: 0.5 to 1'
            WHEN a."ResponseElevation" < 2 THEN '3: 1 to 2'
            WHEN a."ResponseElevation" < 3 THEN '4: 2 to 3'
            ELSE '5: 3 and above' END AS "Band",
        count(*) AS "Transactions"
FROM "Archive" a CROSS JOIN w WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY date_trunc('day', a."CreatedDate"),
        2 ORDER BY date_trunc('day', a."CreatedDate"), 2$cmd$, 60, 0, 8, 3, NULL, NULL, 3, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.ResponseElevationByDay'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.ResponseElevationByDay'), 'Band', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.ResponseElevationByDay'), 'Transactions', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ef01afa0-b8b5-5a4d-b104-7e5e8df6ed3f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.HighestResponseElevations', 'Highest response elevations',
        'The transactions with the highest response elevation.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT a."CreatedDate" AS "When", a."EntryKeyValue" AS "Entity", a."ActivationRuleCount" AS "Rules fired",
        pr."Name" AS "Prevailing rule", a."ResponseElevation" AS "Response elevation"
FROM "Archive" a CROSS JOIN w LEFT JOIN "EntityAnalysisModelActivationRule" pr ON pr."Id" = a."EntityAnalysisModelActivationRuleId"
WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t AND a."ResponseElevation" IS NOT NULL ORDER BY a."ResponseElevation" DESC,
        a."Id" DESC LIMIT 100$cmd$, 90, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.HighestResponseElevations'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.HighestResponseElevations'), 'Entity', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.HighestResponseElevations'), 'Rules fired', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.HighestResponseElevations'), 'Prevailing rule', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.HighestResponseElevations'), 'Response elevation', 3, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e1615f6e-7050-810f-02b5-772e73505aa7',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.TransactionVolumes'),
        'Monitoring.TransactionVolumes.TagsAppliedByDay', 'Tags applied by day',
        'Tags applied to transactions each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', t."CreatedDate"), 'YYYY-MM-DD') AS "Day", t."Name" AS "Tag", count(*) AS "Tags"
FROM "ArchiveTag" t CROSS JOIN w WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL) AND t."CreatedDate" >= w.f AND t."CreatedDate" < w.t
GROUP BY date_trunc('day', t."CreatedDate"), t."Name" ORDER BY date_trunc('day', t."CreatedDate"), 2$cmd$, 100, 0, 6, 3,
        NULL, NULL, 3, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TagsAppliedByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TagsAppliedByDay'), 'Tag', 1, 2, 3, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.TransactionVolumes.TagsAppliedByDay'), 'Tags', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('b9bea44f-e932-e19e-4179-da6afc96e8a5', 'Monitoring.Entities', 'Monitoring: Entities',
        'Which entities draw the most attention: most alerts, most cases and repeat cases, the transactions and alert history of one entity and the activation watcher feed and map.',
        1, 12, 120, 120, 13, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d81b4c92-6ac1-3669-242b-31172fa386b2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3443e325-c07a-0b88-369a-7dcc685b099d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'), 'Monitoring.Entities.To',
        'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0dbefc56-c6be-058f-64ac-c9acdb124fa6',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.KeyValue', 'Key_Value',
        'The key of the entity to look up, such as an account or customer identifier.', 1, 'Enter an entity key', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('16cbc7d8-6615-212f-5c30-f13372822117',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.EntitiesWithTheMostAlerts', 'Entities with the most alerts',
        'Entities with the most alerts and the number of different rules involved.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT a."EntryKeyValue" AS "Entity", count(*) AS "Alerts",
        count(DISTINCT a."EntityAnalysisModelActivationRuleId") AS "Different rules", max(a."CreatedDate") AS "Latest alert"
FROM "Archive" a CROSS JOIN w WHERE a."ActivationRuleCount" > 0 AND a."CreatedDate" >= w.f AND a."CreatedDate" < w.t AND a."EntryKeyValue" IS NOT NULL
GROUP BY 1 ORDER BY 2 DESC, 1 LIMIT 50$cmd$, 10, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostAlerts'), 'Entity', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostAlerts'), 'Alerts', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostAlerts'), 'Different rules', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostAlerts'), 'Latest alert', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9d672150-f3e9-d382-ab43-85cc03f50a96',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.EntitiesWithTheMostCases', 'Entities with the most cases',
        'Entities with the most cases and how many were open or confirmed.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT cs."CaseKeyValue" AS "Entity", count(*) AS "Cases", count(*) FILTER (WHERE NOT cs.closed) AS "Open",
        count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS "Confirmed", max(cs."CreatedDate") AS "Latest case"
FROM cs CROSS JOIN w WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC,
        1 LIMIT 50$cmd$, 20, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostCases'), 'Entity', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostCases'), 'Cases', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostCases'), 'Open', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostCases'), 'Confirmed', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithTheMostCases'), 'Latest case', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8dc8029a-e3c9-d123-3266-623e27047dd9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.EntitiesWithRepeatCases', 'Entities with repeat cases',
        'Entities that have had more than one case and the days between them.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT cs."CaseKeyValue" AS "Entity", count(*) AS "Cases", min(cs."CreatedDate") AS "First case",
        max(cs."CreatedDate") AS "Latest case",
        round(extract(epoch FROM (max(cs."CreatedDate") - min(cs."CreatedDate"))) /
              86400)::integer AS "Days between first and latest",
        count(*) FILTER (WHERE cs.closed AND cs.confirmed) AS "Confirmed"
FROM cs GROUP BY 1 HAVING count(*) > 1 ORDER BY 2 DESC LIMIT 100$cmd$, 30, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'Entity', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'Cases', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'First case', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'Latest case', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'Days between first and latest', 2, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesWithRepeatCases'), 'Confirmed', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('81e4daaf-1e6a-07e9-3182-12e30d55289e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.TransactionsForOneEntity', 'Transactions for one entity',
        'The transactions of the entity you enter, with the rules fired.', $cmd$SELECT a."CreatedDate" AS "When",
        a."EntryKeyValue" AS "Entity", a."ActivationRuleCount" AS "Rules fired", pr."Name" AS "Prevailing rule",
        a."ResponseElevation" AS "Response elevation"
FROM "Archive" a LEFT JOIN "EntityAnalysisModelActivationRule" pr ON pr."Id" = a."EntityAnalysisModelActivationRuleId"
WHERE a."EntryKeyValue" = @Key_Value
ORDER BY a."CreatedDate" DESC, a."Id" DESC LIMIT 500$cmd$, 40, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.TransactionsForOneEntity'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.TransactionsForOneEntity'), 'Entity', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.TransactionsForOneEntity'), 'Rules fired', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.TransactionsForOneEntity'), 'Prevailing rule', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.TransactionsForOneEntity'), 'Response elevation', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('abaa08a9-d3a9-6c31-f987-4dad61db47e5',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.AlertsForOneEntityByMonth', 'Alerts for one entity by month',
        'Alerts for the entity you enter, by month.',
        $cmd$SELECT to_char(date_trunc('month', a."CreatedDate"), 'YYYY-MM') AS "Month", count(*) AS "Alerts"
FROM "Archive" a
WHERE a."EntryKeyValue" = @Key_Value AND a."ActivationRuleCount" > 0 GROUP BY date_trunc('month', a."CreatedDate") ORDER BY date_trunc('month', a."CreatedDate")$cmd$,
        50, 0, 6, 2, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.AlertsForOneEntityByMonth'), 'Month', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.AlertsForOneEntityByMonth'), 'Alerts', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ff9cb6a6-4f81-aa02-ba6a-67e41b6a37ac',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.EntitiesFirstSeenByDay', 'Entities first seen by day', 'New entities first seen each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        first_seen AS (
    SELECT a."EntryKeyValue" AS entity, min(a."CreatedDate") AS first_at
    FROM "Archive" a
    WHERE a."EntryKeyValue" IS NOT NULL AND a."CreatedDate" >= (now() at time zone 'utc') - interval '365 days' GROUP BY 1
)
SELECT to_char(date_trunc('day', f.first_at), 'YYYY-MM-DD') AS "Day",
        count(*) AS "New entities" FROM first_seen f CROSS JOIN w WHERE f.first_at >= w.f AND f.first_at < w.t GROUP BY date_trunc('day', f.first_at) ORDER BY date_trunc('day', f.first_at)$cmd$,
        60, 0, 6, 2, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesFirstSeenByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.EntitiesFirstSeenByDay'), 'New entities', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('cf4d1a0b-f0c1-0177-5127-8b1dca0adbb4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.ActivationWatcherFeed', 'Activation watcher feed',
        'The latest activations seen by the activation watcher.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT t."CreatedDate" AS "When", t."Key" AS "Key", t."KeyValue" AS "Entity", t."ActivationRuleSummary" AS "Rules",
        t."ResponseElevationName" AS "Level", t."ResponseElevation" AS "Response elevation"
FROM "ActivationWatcher" t CROSS JOIN w WHERE t."CreatedDate" >= w.f AND t."CreatedDate" < w.t ORDER BY t."CreatedDate" DESC LIMIT 200$cmd$,
        70, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'When', 4, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'Key', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'Entity', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'Rules', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'Level', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherFeed'), 'Response elevation', 3, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3eac4326-a72b-451f-14a6-2249dbb9f542',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Monitoring.Entities'),
        'Monitoring.Entities.ActivationWatcherMap', 'Activation watcher map',
        'Activations seen by the activation watcher placed on a map.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT t."KeyValue" AS "Entity", t."Latitude" AS "Latitude", t."Longitude" AS "Longitude", t."ResponseElevation" AS "Response elevation"
FROM "ActivationWatcher" t CROSS JOIN w WHERE t."CreatedDate" >= w.f AND t."CreatedDate" < w.t AND t."Latitude" IS NOT NULL AND t."Longitude" IS NOT NULL ORDER BY t."CreatedDate" DESC LIMIT 300$cmd$,
        80, 0, 6, 3, NULL, NULL, 28, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherMap'), 'Entity', 1, 1, 19, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherMap'), 'Latitude', 3, 2, 16, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherMap'), 'Longitude', 3, 3, 17, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Monitoring.Entities.ActivationWatcherMap'), 'Response elevation', 3, 4, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('a6e20bd9-e6fe-5e5d-91cc-07d869c2eb23', 'Cases.Registers', 'Cases: Registers',
        'The working registers of case management: open cases by status, lane and rating, cases opened and closed, open and closed case registers, diary entries, payment holds, legal holds and quality samples.',
        1, 12, 120, 120, 14, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('7b7c0549-3c6f-5442-f0c5-577ca2f6e1f7',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'), 'Cases.Registers.From',
        'From', 'How many days before today the period starts.', 4, '30', 0, now() at time zone 'utc', 'Administrator',
        0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a31d766b-d725-3928-2381-5c3c8e510bd2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'), 'Cases.Registers.To', 'To',
        'How many days before today the period ends. 0 means today.', 4, '0', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('87fcb012-9a88-d701-5ee8-2dd798cc0ccf',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.OpenCasesByStatus', 'Open cases by status', 'Open cases by workflow status.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT coalesce(cs.status_name, 'Unknown') AS "Status",
        count(*) AS "Cases" FROM cs WHERE NOT cs.closed GROUP BY 1 ORDER BY 2 DESC$cmd$, 10, 0, 4, 3, NULL, NULL, 12,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCasesByStatus'),
        'Status', 1, 1, 1, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCasesByStatus'),
        'Cases', 2, 2, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4665317c-5455-1e3a-851c-10f5154ac662',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.OpenCasesByRiskLane', 'Open cases by risk lane', 'Open cases by risk lane.',
        $cmd$SELECT CASE c."RiskLaneId" WHEN 1 THEN 'Live money' WHEN 2 THEN 'Mandatory' WHEN 3 THEN 'Deadline near' ELSE 'Standard' END AS "Lane",
        count(*) AS "Cases"
FROM "Case" c WHERE c."ClosedStatusId" IS DISTINCT FROM 3 GROUP BY 1 ORDER BY 2 DESC$cmd$, 20, 0, 4, 3, NULL, NULL, 2,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCasesByRiskLane'),
        'Lane', 1, 1, 1, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCasesByRiskLane'),
        'Cases', 2, 2, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b70ebe6f-f65e-e69a-1e00-9061d8133f2e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.RatingOfOpenCases', 'Rating of open cases', 'Open cases by analyst rating.',
        $cmd$SELECT CASE WHEN c."Rating" = 0 THEN 'Unrated' ELSE 'Rating ' || c."Rating" END AS "Rating",
        count(*) AS "Cases" FROM "Case" c WHERE c."ClosedStatusId" IS DISTINCT FROM 3 GROUP BY 1 ORDER BY 1$cmd$, 30, 0,
        4, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.RatingOfOpenCases'),
        'Rating', 1, 1, 1, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.RatingOfOpenCases'),
        'Cases', 2, 2, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1331f889-830a-06d4-f1f5-12c465685cb6',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.CasesOpenedAndClosedByDay', 'Cases opened and closed by day',
        'Cases opened and closed each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        d AS (SELECT generate_series(date_trunc('day', (SELECT f FROM w)), date_trunc('day', (SELECT t FROM w)), interval '1 day') AS ds)
SELECT to_char(d.ds, 'YYYY-MM-DD') AS "Day",
        (SELECT count(*) FROM cs WHERE cs."CreatedDate" >= d.ds AND cs."CreatedDate" < d.ds + interval '1 day') AS "Opened",
       (SELECT count(*) FROM cs WHERE cs.closed AND cs."ClosedDate" >= d.ds AND cs."ClosedDate" < d.ds + interval '1 day') AS "Closed"
FROM d
ORDER BY d.ds$cmd$, 40, 0, 8, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.CasesOpenedAndClosedByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.CasesOpenedAndClosedByDay'), 'Opened', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.CasesOpenedAndClosedByDay'), 'Closed', 2, 3, 2, 2, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('7b7bb4b3-91b3-cbb0-87b7-035b5ecb4d8d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.CasesByOriginatingRule', 'Cases by originating rule', 'Cases by the rule that opened them.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT coalesce(rl."Name", 'Unknown') AS "Rule",
        count(*) AS "Cases" FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        50, 0, 4, 3, NULL, NULL, 26, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.CasesByOriginatingRule'), 'Rule', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.CasesByOriginatingRule'), 'Cases', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('04bfdc84-47b8-6e34-2456-af818a053f14',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.OpenCaseRegister', 'Open case register',
        'Every open case with its status, age, assignee, lane, deadline and legal hold.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT c."Id" AS "Case", coalesce(c."CaseKeyValue", '') AS "Key", coalesce(cs.status_name, 'Unknown') AS "Status",
        c."CreatedDate" AS "Opened",
        round(extract(epoch FROM ((now() at time zone 'utc') - c."CreatedDate")) / 3600)::integer AS "Age hours",
        coalesce(c."LockedUser", 'Unassigned') AS "Assignee",
        CASE c."RiskLaneId"
            WHEN 1 THEN 'Live money'
            WHEN 2 THEN 'Mandatory'
            WHEN 3 THEN 'Deadline near'
            ELSE 'Standard' END AS "Lane", c."RiskPriority" AS "Priority", c."Rating" AS "Rating",
        c."RiskNextDeadlineDate" AS "Deadline", CASE
                                                    WHEN c."LegalHold" = 1 THEN 'Yes'
                                                    ELSE 'No' END AS "Legal hold"
FROM "Case" c JOIN cs ON cs."Id" = c."Id" WHERE c."ClosedStatusId" IS DISTINCT FROM 3 ORDER BY c."RiskPriority" DESC NULLS LAST,
        c."CreatedDate", c."Id" LIMIT 1000$cmd$, 60, 1, 12, 4, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Status', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Opened', 4, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Age hours', 2, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Assignee', 1, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Lane', 1, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Priority', 2, 8, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Rating', 5, 9, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Deadline', 4, 10, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.OpenCaseRegister'),
        'Legal hold', 1, 11, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6013ff0c-b654-5c70-9de3-aace80fe15af',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.ClosedCaseRegister', 'Closed case register',
        'Closed cases with the rule, who closed them, time open and reason.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        rl AS (SELECT r."Guid", r."Name", r."Shadow", r."Active", r."EnableCaseWorkflow" FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL))
SELECT cs."Id" AS "Case", cs."CaseKeyValue" AS "Key", coalesce(rl."Name", 'Unknown') AS "Rule",
        cs."CreatedDate" AS "Opened", cs."ClosedDate" AS "Closed", cs."ClosedUser" AS "Closed by",
        round(extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 3600)::integer AS "Hours open",
        CASE cs."ClosedReasonId"
            WHEN 1 THEN 'False positive: known activity'
            WHEN 2 THEN 'False positive: rule too broad'
            WHEN 3 THEN 'Duplicate'
            WHEN 4 THEN 'Insufficient evidence'
            WHEN 5 THEN 'Suspicion confirmed and reported'
            WHEN 6 THEN 'Fraud confirmed'
            WHEN 7 THEN 'Customer explained'
            WHEN 8 THEN 'Other'
            ELSE 'No reason recorded' END AS "Reason", cs.status_name AS "Closing status"
FROM cs CROSS JOIN w LEFT JOIN rl ON rl."Guid" = cs.rule_guid WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t ORDER BY cs."ClosedDate" DESC,
        cs."Id" LIMIT 1000$cmd$, 70, 1, 12, 4, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Rule', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Opened', 4, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Closed', 4, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Closed by', 1, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Hours open', 2, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Reason', 1, 8, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.ClosedCaseRegister'),
        'Closing status', 1, 9, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('db739331-fc1a-740d-fea4-06c0cab5a9c3',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.DiaryEntriesDue', 'Diary entries due', 'Diary entries set on cases that are due.',
        $cmd$SELECT c."Id" AS "Case", coalesce(c."CaseKeyValue", '') AS "Key", CASE c."DiaryTypeId"
                                                                                   WHEN 1 THEN 'Review'
                                                                                   WHEN 2 THEN 'Customer response'
                                                                                   WHEN 3 THEN 'Regulatory deadline'
                                                                                   WHEN 4 THEN 'Payment hold'
                                                                                   ELSE 'Other' END AS "Diary",
        c."DiaryDate" AS "Due",
        c."DiaryUser" AS "Set by" FROM "Case" c WHERE c."Diary" = 1 AND c."ClosedStatusId" IS DISTINCT FROM 3 AND c."DiaryDate" <= (now() at time zone 'utc') ORDER BY c."DiaryDate",
        c."Id" LIMIT 500$cmd$, 80, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.DiaryEntriesDue'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.DiaryEntriesDue'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.DiaryEntriesDue'),
        'Diary', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.DiaryEntriesDue'),
        'Due', 4, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.DiaryEntriesDue'),
        'Set by', 1, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2a9a6612-bc41-2d40-9bb0-b8c63b67a64c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.PaymentHoldsInForce', 'Payment holds in force',
        'Payments held while a case is reviewed, with the review deadline.', $cmd$SELECT c."Id" AS "Case",
        coalesce(c."CaseKeyValue", '') AS "Key", c."DiaryDate" AS "Review by", c."DiaryUser" AS "Held by",
        c."CreatedDate" AS "Case opened"
FROM "Case" c WHERE c."Diary" = 1 AND c."DiaryTypeId" = 4 AND c."ClosedStatusId" IS DISTINCT FROM 3 ORDER BY c."DiaryDate",
        c."Id" LIMIT 500$cmd$, 90, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.PaymentHoldsInForce'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.PaymentHoldsInForce'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.PaymentHoldsInForce'),
        'Review by', 4, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.PaymentHoldsInForce'),
        'Held by', 1, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.PaymentHoldsInForce'),
        'Case opened', 4, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('eba92ada-0ac1-4db6-077e-3b55afb5cc12',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.LegalHoldRegister', 'Legal hold register',
        'Cases under legal hold, who placed the hold and why.', $cmd$SELECT c."Id" AS "Case",
        coalesce(c."CaseKeyValue", '') AS "Key", c."LegalHoldDate" AS "Placed", c."LegalHoldUser" AS "Placed by",
        c."LegalHoldReason" AS "Reason", CASE
                                             WHEN c."ClosedStatusId" = 3 THEN 'Closed'
                                             ELSE 'Open' END AS "Case state"
FROM "Case" c WHERE c."LegalHold" = 1 ORDER BY c."LegalHoldDate" DESC, c."Id" LIMIT 500$cmd$, 100, 1, 6, 3, NULL, NULL,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Placed', 4, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Placed by', 1, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Reason', 1, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.Registers.LegalHoldRegister'),
        'Case state', 1, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a8016746-64a6-5f75-0073-3a8a9b7219d2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.Registers'),
        'Cases.Registers.QualitySampleRegister', 'Quality sample register', 'Closed cases sampled for quality review.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT c."Id" AS "Case", coalesce(c."CaseKeyValue", '') AS "Key", c."QaSampleDate" AS "Sampled",
        c."ClosedUser" AS "Closed by", c."ClosedDate" AS "Closed"
FROM "Case" c CROSS JOIN w WHERE c."QaSampleStatusId" = 2 AND c."QaSampleDate" >= w.f AND c."QaSampleDate" < w.t ORDER BY c."QaSampleDate" DESC,
        c."Id" LIMIT 500$cmd$, 110, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.QualitySampleRegister'), 'Case', 2, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.QualitySampleRegister'), 'Key', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.QualitySampleRegister'), 'Sampled', 4, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.QualitySampleRegister'), 'Closed by', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.Registers.QualitySampleRegister'), 'Closed', 4, 5, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('2d505f79-3fa6-4f8c-2513-4c779c6c3074', 'Cases.AnalystActivity', 'Cases: Analyst Activity',
        'What analysts do: activity by type and day, peeks against full opens, actions, closures and notes by analyst, daily goals, current locks, allocations and the activity log of one case.',
        1, 12, 120, 120, 15, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('41584015-7df6-15ef-2f9d-4fc02d9ccd3b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ae140604-285a-0852-5393-e64beaf0811d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ac298ff9-3539-34a7-1a40-577e2f5351ad',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.CaseId', 'Case_Id',
        'The identifier of the case whose activity log is shown. 0 shows none.', 2, '0', 0, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ebaa4815-c472-854e-69c3-41591c89e6a0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.CaseActivityByTypeAndDay', 'Case activity by type and day',
        'Case events by type each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', e."CreatedDate"), 'YYYY-MM-DD') AS "Day", CASE e."CaseEventTypeId"
                                                                                          WHEN 1 THEN 'Automatic unlock'
                                                                                          WHEN 2 THEN 'Skim'
                                                                                          WHEN 3 THEN 'Automatic lock'
                                                                                          WHEN 4 THEN 'Full open'
                                                                                          WHEN 5 THEN 'Closed'
                                                                                          WHEN 6 THEN 'Manual lock'
                                                                                          WHEN 7 THEN 'Diary'
                                                                                          WHEN 8 THEN 'Workflow change'
                                                                                          WHEN 9 THEN 'Status change'
                                                                                          WHEN 10
                                                                                              THEN 'Diary date change'
                                                                                          WHEN 11 THEN 'Rating change'
                                                                                          WHEN 12 THEN 'Suspend closed'
                                                                                          WHEN 13 THEN 'Suspend open'
                                                                                          WHEN 14 THEN 'Allocation'
                                                                                          WHEN 15
                                                                                              THEN 'Expired case processed'
                                                                                          WHEN 16 THEN 'Peek'
                                                                                          WHEN 17
                                                                                              THEN 'Automatic escalation'
                                                                                          WHEN 18 THEN 'Lock broken'
                                                                                          WHEN 19 THEN 'Diary cleared'
                                                                                          WHEN 20 THEN 'Quality sample'
                                                                                          WHEN 21 THEN 'Checklist shown'
                                                                                          WHEN 22
                                                                                              THEN 'Checklist hidden'
                                                                                          WHEN 23
                                                                                              THEN 'Checklist item checked'
                                                                                          WHEN 24
                                                                                              THEN 'Checklist item unchecked'
                                                                                          WHEN 25 THEN 'Gate blocked'
                                                                                          WHEN 26 THEN 'Gate blocked'
                                                                                          WHEN 27 THEN 'Gate overridden'
                                                                                          WHEN 28 THEN 'SLA breached'
                                                                                          WHEN 29
                                                                                              THEN 'Triage recommended'
                                                                                          WHEN 30 THEN 'Triage accepted'
                                                                                          WHEN 31
                                                                                              THEN 'Triage overridden'
                                                                                          WHEN 32
                                                                                              THEN 'Legal hold placed'
                                                                                          WHEN 33
                                                                                              THEN 'Legal hold lifted'
                                                                                          WHEN 34
                                                                                              THEN 'Assessment recorded'
                                                                                          WHEN 35
                                                                                              THEN 'Assessment withdrawn'
                                                                                          WHEN 36 THEN 'Case linked'
                                                                                          WHEN 37 THEN 'Case unlinked'
                                                                                          ELSE 'Other' END AS "Activity",
        count(*) AS "Events"
FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 5, 6, 9, 14, 17, 20) GROUP BY date_trunc('day', e."CreatedDate"),
        2 ORDER BY date_trunc('day', e."CreatedDate"), 2$cmd$, 10, 0, 8, 3, NULL, NULL, 3, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.CaseActivityByTypeAndDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.CaseActivityByTypeAndDay'), 'Activity', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.CaseActivityByTypeAndDay'), 'Events', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5c418f3a-44ac-0698-b5d8-4cbe2a7affd1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.PeeksAgainstFullOpens', 'Peeks against full opens',
        'How often cases were only previewed against opened in full, by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', e."CreatedDate"), 'YYYY-MM-DD') AS "Day",
        count(*) FILTER (WHERE e."CaseEventTypeId" = 16) AS "Peeks", count(*) FILTER (WHERE e."CaseEventTypeId" = 4) AS "Full opens"
FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 16) GROUP BY date_trunc('day', e."CreatedDate") ORDER BY date_trunc('day', e."CreatedDate")$cmd$,
        20, 0, 4, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.PeeksAgainstFullOpens'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.PeeksAgainstFullOpens'), 'Peeks', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.PeeksAgainstFullOpens'), 'Full opens', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('be035a5b-3134-8ff8-bee2-0e96c5e6ee9d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.ActionsByAnalyst', 'Actions by analyst', 'Actions each analyst took by type.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT e."CreatedUser" AS "Analyst", CASE e."CaseEventTypeId"
                                                    WHEN 1 THEN 'Automatic unlock'
                                                    WHEN 2 THEN 'Skim'
                                                    WHEN 3 THEN 'Automatic lock'
                                                    WHEN 4 THEN 'Full open'
                                                    WHEN 5 THEN 'Closed'
                                                    WHEN 6 THEN 'Manual lock'
                                                    WHEN 7 THEN 'Diary'
                                                    WHEN 8 THEN 'Workflow change'
                                                    WHEN 9 THEN 'Status change'
                                                    WHEN 10 THEN 'Diary date change'
                                                    WHEN 11 THEN 'Rating change'
                                                    WHEN 12 THEN 'Suspend closed'
                                                    WHEN 13 THEN 'Suspend open'
                                                    WHEN 14 THEN 'Allocation'
                                                    WHEN 15 THEN 'Expired case processed'
                                                    WHEN 16 THEN 'Peek'
                                                    WHEN 17 THEN 'Automatic escalation'
                                                    WHEN 18 THEN 'Lock broken'
                                                    WHEN 19 THEN 'Diary cleared'
                                                    WHEN 20 THEN 'Quality sample'
                                                    WHEN 21 THEN 'Checklist shown'
                                                    WHEN 22 THEN 'Checklist hidden'
                                                    WHEN 23 THEN 'Checklist item checked'
                                                    WHEN 24 THEN 'Checklist item unchecked'
                                                    WHEN 25 THEN 'Gate blocked'
                                                    WHEN 26 THEN 'Gate blocked'
                                                    WHEN 27 THEN 'Gate overridden'
                                                    WHEN 28 THEN 'SLA breached'
                                                    WHEN 29 THEN 'Triage recommended'
                                                    WHEN 30 THEN 'Triage accepted'
                                                    WHEN 31 THEN 'Triage overridden'
                                                    WHEN 32 THEN 'Legal hold placed'
                                                    WHEN 33 THEN 'Legal hold lifted'
                                                    WHEN 34 THEN 'Assessment recorded'
                                                    WHEN 35 THEN 'Assessment withdrawn'
                                                    WHEN 36 THEN 'Case linked'
                                                    WHEN 37 THEN 'Case unlinked'
                                                    ELSE 'Other' END AS "Activity", count(*) AS "Events"
FROM "CaseEvent" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND e."CaseEventTypeId" IN (4, 5, 6, 9, 14, 16, 17, 20) AND e."CreatedUser" IS NOT NULL GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 30, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActionsByAnalyst'), 'Analyst', 1, 1, 24, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActionsByAnalyst'), 'Activity', 1, 2, 25, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActionsByAnalyst'), 'Events', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f87430c3-9cfd-6886-04be-28ff16d37114',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.ClosuresByAnalystByWeek', 'Closures by analyst by week',
        'Cases each analyst closed each week.', $cmd$WITH cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT to_char(date_trunc('week', cs."ClosedDate"), 'IYYY-"W"IW') AS "Week", cs."ClosedUser" AS "Analyst", count(*) AS "Closed"
FROM cs WHERE cs.closed AND cs."ClosedUser" IS NOT NULL AND cs."ClosedDate" >= date_trunc('week', (now() at time zone 'utc') - interval '11 weeks') GROUP BY date_trunc('week', cs."ClosedDate"),
        2 ORDER BY date_trunc('week', cs."ClosedDate"), 2$cmd$, 40, 0, 6, 3, NULL, NULL, 7, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ClosuresByAnalystByWeek'), 'Week', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ClosuresByAnalystByWeek'), 'Analyst', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ClosuresByAnalystByWeek'), 'Closed', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4766a321-674e-dbfc-ab70-d9b01edf7034',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.NotesByAnalystAndKind', 'Notes by analyst and kind', 'Notes each analyst wrote by kind.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT n."CreatedUser" AS "Analyst",
        CASE n."KindId" WHEN 2 THEN 'Narrative' WHEN 4 THEN 'Document' ELSE 'Note' END AS "Kind", count(*) AS "Notes"
FROM "CaseNote" n CROSS JOIN w WHERE n."CreatedDate" >= w.f AND n."CreatedDate" < w.t AND n."CreatedUser" IS NOT NULL GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 50, 0, 6, 3, NULL, NULL, 4, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.NotesByAnalystAndKind'), 'Analyst', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.NotesByAnalystAndKind'), 'Kind', 1, 2, 3, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.NotesByAnalystAndKind'), 'Notes', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a05a72b8-72ea-6dcd-e5c5-657641d0b52b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.NotesByAction', 'Notes by action', 'Notes by the action they recorded.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT coalesce(a."Name", 'No action') AS "Action", count(*) AS "Notes"
FROM "CaseNote" n CROSS JOIN w LEFT JOIN "CaseWorkflowAction" a ON a."Id" = n."ActionId" WHERE n."CreatedDate" >= w.f AND n."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        60, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.NotesByAction'),
        'Action', 1, 1, 1, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.NotesByAction'),
        'Notes', 2, 2, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('79887c68-25f1-9393-566a-da16cf5223e1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.DailyClosuresAgainstTheDailyGoal', 'Daily closures against the daily goal',
        'Each analyst''s average closures per day against the daily goal.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT cs."ClosedUser" AS "Analyst",
        round((count(*) / greatest(1, extract(epoch FROM ((SELECT t FROM w) - (SELECT f FROM w))) / 86400.0)):: numeric,
              1) AS "Closed per day",
        (SELECT max(wf."DailyGoal")
         FROM "CaseWorkflow" wf
         WHERE (wf."Deleted" = 0 OR wf."Deleted" IS NULL)) AS "Daily goal"
            FROM cs CROSS JOIN w WHERE cs.closed AND cs."ClosedUser" IS NOT NULL AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t GROUP BY cs."ClosedUser" ORDER BY 2 DESC$cmd$,
        70, 0, 6, 3, NULL, NULL, 24, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.DailyClosuresAgainstTheDailyGoal'), 'Analyst', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.DailyClosuresAgainstTheDailyGoal'), 'Closed per day', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.DailyClosuresAgainstTheDailyGoal'), 'Daily goal', 2, 3, 23, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('22e2959c-ada7-8139-a752-07c43bdc2399',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.CurrentLocks', 'Current locks', 'Cases locked by an analyst now and for how long.',
        $cmd$SELECT c."Id" AS "Case", c."CaseKeyValue" AS "Key", c."LockedUser" AS "Held by",
        c."LockedDate" AS "Locked since",
        round(extract(epoch FROM ((now() at time zone 'utc') - c."LockedDate")) / 3600)::integer AS "Hours held"
FROM "Case" c WHERE c."Locked" = 1 AND c."ClosedStatusId" IS DISTINCT FROM 3 ORDER BY c."LockedDate" LIMIT 500$cmd$, 80,
        1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.CurrentLocks'),
        'Case', 2, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.CurrentLocks'),
        'Key', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.CurrentLocks'),
        'Held by', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.CurrentLocks'),
        'Locked since', 4, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.CurrentLocks'),
        'Hours held', 2, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d1359e71-49da-dac4-9365-73db51a421c9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.Allocations', 'Allocations', 'Cases allocated from one person to another.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT e."CreatedDate" AS "When", e."CaseId" AS "Case", e."CaseKeyValue" AS "Key", e."Before" AS "From",
        e."After" AS "To", e."CreatedUser" AS "By"
FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" = 14 AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$,
        90, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'When', 4, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'Case', 2, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'Key', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'From', 1, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'To', 1, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.AnalystActivity.Allocations'),
        'By', 1, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('541db769-ee24-1812-f07d-c0076d30e049',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.AnalystActivity'),
        'Cases.AnalystActivity.ActivityLogForOneCase', 'Activity log for one case',
        'Every event on the case whose identifier you enter.', $cmd$SELECT e."CreatedDate" AS "When",
        CASE e."CaseEventTypeId"
            WHEN 1 THEN 'Automatic unlock'
            WHEN 2 THEN 'Skim'
            WHEN 3 THEN 'Automatic lock'
            WHEN 4 THEN 'Full open'
            WHEN 5 THEN 'Closed'
            WHEN 6 THEN 'Manual lock'
            WHEN 7 THEN 'Diary'
            WHEN 8 THEN 'Workflow change'
            WHEN 9 THEN 'Status change'
            WHEN 10 THEN 'Diary date change'
            WHEN 11 THEN 'Rating change'
            WHEN 12 THEN 'Suspend closed'
            WHEN 13 THEN 'Suspend open'
            WHEN 14 THEN 'Allocation'
            WHEN 15 THEN 'Expired case processed'
            WHEN 16 THEN 'Peek'
            WHEN 17 THEN 'Automatic escalation'
            WHEN 18 THEN 'Lock broken'
            WHEN 19 THEN 'Diary cleared'
            WHEN 20 THEN 'Quality sample'
            WHEN 21 THEN 'Checklist shown'
            WHEN 22 THEN 'Checklist hidden'
            WHEN 23 THEN 'Checklist item checked'
            WHEN 24 THEN 'Checklist item unchecked'
            WHEN 25 THEN 'Gate blocked'
            WHEN 26 THEN 'Gate blocked'
            WHEN 27 THEN 'Gate overridden'
            WHEN 28 THEN 'SLA breached'
            WHEN 29 THEN 'Triage recommended'
            WHEN 30 THEN 'Triage accepted'
            WHEN 31 THEN 'Triage overridden'
            WHEN 32 THEN 'Legal hold placed'
            WHEN 33 THEN 'Legal hold lifted'
            WHEN 34 THEN 'Assessment recorded'
            WHEN 35 THEN 'Assessment withdrawn'
            WHEN 36 THEN 'Case linked'
            WHEN 37 THEN 'Case unlinked'
            ELSE 'Other' END AS "Activity", e."CreatedUser" AS "By", e."Before" AS "Before", e."After" AS "After"
FROM "CaseEvent" e WHERE e."CaseId" = @Case_Id ORDER BY e."CreatedDate" LIMIT 500$cmd$, 100, 1, 6, 3, NULL, NULL, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActivityLogForOneCase'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActivityLogForOneCase'), 'Activity', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActivityLogForOneCase'), 'By', 1, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActivityLogForOneCase'), 'Before', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.AnalystActivity.ActivityLogForOneCase'), 'After', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('cab54487-510c-398f-1358-f9dec3f99c12', 'Cases.FlowAndHandoffs', 'Cases: Flow and Handoffs',
        'How cases move through the workflow: status to status transitions, time in each status, automatic escalations, case lifetime, suspensions, reopenings and workflow changes.',
        1, 12, 120, 120, 16, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('882972e1-723d-0275-61cb-292be9b079d8',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('46776ad7-b658-4f84-af07-b2fed74396b5',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ab6be94a-d206-6bdb-c1eb-31d474a72f71',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.StatusToStatusTransitions', 'Status to status transitions',
        'How many cases moved from each status to each other status.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        st AS (SELECT s."Guid"::text AS guid, s."Name", s."Priority" FROM "CaseWorkflowStatus" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL))
SELECT coalesce(sf."Name", 'Unknown') AS "From", coalesce(sto."Name", 'Unknown') AS "To", count(*) AS "Moves"
FROM "CaseEvent" e CROSS JOIN w LEFT JOIN st sf ON sf.guid = e."Before" LEFT JOIN st sto ON sto.guid = e."After"
WHERE e."CaseEventTypeId" IN (9, 17) AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t GROUP BY 1, 2 ORDER BY 1,
        2$cmd$, 10, 0, 6, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.StatusToStatusTransitions'), 'From', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.StatusToStatusTransitions'), 'To', 1, 2, 25, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.StatusToStatusTransitions'), 'Moves', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0d7dc21a-b4dd-2dcc-98e8-886f87968581',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.CasesThatVisitedEachStatus', 'Cases that visited each status',
        'How many cases passed through each status.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        st AS (SELECT s."Guid"::text AS guid, s."Name", s."Priority" FROM "CaseWorkflowStatus" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL)),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
),
        vis AS (
    SELECT cs."Id" AS case_id, cs.status_guid::text AS guid FROM cs CROSS JOIN w WHERE cs."CreatedDate" >= w.f AND cs."CreatedDate" < w.t
    UNION SELECT e."CaseId", e."Before" FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" IN (9, 17) AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t
    UNION SELECT e."CaseId", e."After" FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" IN (9, 17) AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t
)
SELECT st."Name" AS "Status",
        count(DISTINCT vis.case_id) AS "Cases" FROM vis JOIN st ON st.guid = vis.guid GROUP BY st."Name",
        st."Priority" ORDER BY 2 DESC$cmd$, 20, 0, 6, 3, NULL, NULL, 20, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.CasesThatVisitedEachStatus'), 'Status', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.CasesThatVisitedEachStatus'), 'Cases', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5595dc08-0e9d-85cf-a813-3fb7bef909c3',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.TimeInEachStatus', 'Time in each status',
        'The spread of time cases spent in each status.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        mv AS (
    SELECT e."CaseId", e."CreatedDate", e."Before",
           e."CreatedDate" - coalesce(lag(e."CreatedDate") OVER (PARTITION BY e."CaseId" ORDER BY e."CreatedDate"), c."CreatedDate") AS dwell
    FROM "CaseEvent" e JOIN "Case" c ON c."Id" = e."CaseId" WHERE e."CaseEventTypeId" IN (9, 17)
),
        st AS (SELECT s."Guid"::text AS guid, s."Name", s."Priority" FROM "CaseWorkflowStatus" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL))
SELECT st."Name" AS "Status", round(min(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS "Minimum",
        round((percentile_cont(0.25) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "First quartile",
        round((percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "Median",
        round((percentile_cont(0.75) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60)):: numeric, 0) AS "Third quartile",
        round(max(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS "Maximum"
FROM mv CROSS JOIN w JOIN st ON st.guid = mv."Before" WHERE mv."CreatedDate" >= w.f AND mv."CreatedDate" < w.t GROUP BY st."Name" ORDER BY st."Name"$cmd$,
        30, 1, 6, 3, NULL, NULL, 17, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'Status', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'Minimum', 3, 2, 11, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'First quartile', 3, 3, 12, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'Median', 3, 4, 13, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'Third quartile', 3, 5, 14, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.TimeInEachStatus'), 'Maximum', 3, 6, 15, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('910d7e2d-e018-3c78-b60d-a1265d8f973a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.AutomaticEscalationsByStatus', 'Automatic escalations by status',
        'Automatic escalations out of each status.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        st AS (SELECT s."Guid"::text AS guid, s."Name", s."Priority" FROM "CaseWorkflowStatus" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL))
SELECT coalesce(st."Name", 'Unknown') AS "Escalated from", count(*) AS "Escalations"
FROM "CaseEvent" e CROSS JOIN w LEFT JOIN st ON st.guid = e."Before" WHERE e."CaseEventTypeId" = 17 AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        40, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.AutomaticEscalationsByStatus'), 'Escalated from', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.AutomaticEscalationsByStatus'), 'Escalations', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9df35375-8be3-70ac-8ce5-5c79dd4b4795',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.CaseLifetime', 'Case lifetime', 'A histogram of how many days cases stay open.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        cs AS (
    SELECT c."Id", c."CreatedDate", c."ClosedDate", (c."ClosedStatusId" IS NOT DISTINCT FROM 3) AS closed, c."ClosedReasonId", c."ClosedUser", c."CaseKeyValue", c."LockedUser",
           c."EntityAnalysisModelActivationRuleGuid" AS rule_guid, c."EntityAnalysisModelInstanceEntryGuid" AS entry_guid, c."CaseWorkflowStatusGuid" AS status_guid,
           wf."ResolutionTargetMinutes" AS resolution_target, wf."FirstViewTargetMinutes" AS first_view_target, wf."OwnershipTargetMinutes" AS ownership_target,
           (st."OutcomeId" = 1) AS confirmed,
           (st."OutcomeId" = 2) AS fp,
           st."Name" AS status_name
    FROM "Case" c
    LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
    LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
)
SELECT round((extract(epoch FROM (cs."ClosedDate" - cs."CreatedDate")) / 86400.0)::numeric, 2) AS "Days open" FROM cs CROSS JOIN w WHERE cs.closed AND cs."ClosedDate" >= w.f AND cs."ClosedDate" < w.t ORDER BY 1 LIMIT 5000$cmd$,
        50, 0, 6, 3, NULL, NULL, 14, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Cases.FlowAndHandoffs.CaseLifetime'),
        'Days open', 3, 1, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('54c4d5f9-031f-9e43-8967-6b207bde15eb',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.SuspendedAndReopenedCasesByMonth', 'Suspended and reopened cases by month',
        'Cases suspended and reopened in each month.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        CASE e."CaseEventTypeId" WHEN 12 THEN 'Suspend closed' ELSE 'Suspended open' END AS "Event", count(*) AS "Cases"
FROM m JOIN "CaseEvent" e ON e."CaseEventTypeId" IN (12, 13) AND e."CreatedDate" >= m.ms AND e."CreatedDate" < m.ms + interval '1 month' GROUP BY m.ms,
        2 ORDER BY m.ms, 2$cmd$, 60, 0, 6, 3, NULL, NULL, 3, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.SuspendedAndReopenedCasesByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.SuspendedAndReopenedCasesByMonth'), 'Event', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.SuspendedAndReopenedCasesByMonth'), 'Cases', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1c708900-b67e-8d03-7fce-2fc860c99799',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.FlowAndHandoffs'),
        'Cases.FlowAndHandoffs.WorkflowChanges', 'Workflow changes',
        'Each move of a case between statuses and who made it.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT e."CreatedDate" AS "When", e."CaseId" AS "Case", e."CaseKeyValue" AS "Key", e."Before" AS "From",
        e."After" AS "To", e."CreatedUser" AS "By"
FROM "CaseEvent" e CROSS JOIN w WHERE e."CaseEventTypeId" = 8 AND e."CreatedDate" >= w.f AND e."CreatedDate" < w.t ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$,
        70, 1, 12, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'When', 4, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'Case', 2, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'Key', 1, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'From', 1, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'To', 1, 5, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.FlowAndHandoffs.WorkflowChanges'), 'By', 1, 6, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('85fe4bbc-eac1-25bf-b0d8-2b860fea809f', 'Cases.SuppressionsAndOverrides', 'Cases: Suppressions and Overrides',
        'Governed exceptions to detection: suppression requests by state and month, time to decide, suppressions about to expire, their wider impact and the overrides in force.',
        1, 12, 120, 120, 17, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('284792ce-ba02-1c11-f0eb-5ac25341b754',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5d75fb4d-9b1d-ac1d-d01b-32cd31d49527',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0',
        0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1d5fa619-6f96-abf5-3506-1eabceb29f67',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.SuppressionRequestsByState', 'Suppression requests by state',
        'Suppression requests by their state.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT CASE s."StateId" WHEN 1 THEN 'Pending' WHEN 2 THEN 'Approved' WHEN 3 THEN 'Rejected' ELSE 'Retracted' END AS "State",
        count(*) AS "Requests"
FROM "CaseSuppression" s CROSS JOIN w WHERE s."CreatedDate" >= w.f AND s."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        10, 0, 4, 3, NULL, NULL, 12, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionRequestsByState'), 'State', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionRequestsByState'), 'Requests', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5a7594f3-f7dd-910d-633e-852abf6c313b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.SuppressionRequestsByMonth', 'Suppression requests by month',
        'Suppression requests each month by state.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month", CASE s."StateId"
                                                                                                               WHEN 1
                                                                                                                   THEN 'Pending'
                                                                                                               WHEN 2
                                                                                                                   THEN 'Approved'
                                                                                                               WHEN 3
                                                                                                                   THEN 'Rejected'
                                                                                                               ELSE 'Retracted' END AS "State",
        count(*) AS "Requests"
FROM m JOIN "CaseSuppression" s ON s."CreatedDate" >= m.ms AND s."CreatedDate" < m.ms + interval '1 month' GROUP BY m.ms,
        2 ORDER BY m.ms, 2$cmd$, 20, 0, 8, 3, NULL, NULL, 3, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionRequestsByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionRequestsByMonth'), 'State', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionRequestsByMonth'), 'Requests', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('77d074dd-76e5-d268-46ad-60f02d431fe3',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.HoursToDecideASuppression', 'Hours to decide a suppression',
        'A histogram of the hours taken to decide suppression requests.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT round((extract(epoch FROM (s."DecidedDate" - s."CreatedDate")) / 3600.0)::numeric, 1) AS "Hours" FROM "CaseSuppression" s CROSS JOIN w
WHERE s."DecidedDate" IS NOT NULL AND s."CreatedDate" >= w.f AND s."CreatedDate" < w.t ORDER BY 1 LIMIT 5000$cmd$, 30,
        0, 4, 3, NULL, NULL, 14, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.HoursToDecideASuppression'), 'Hours', 3, 1, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4a3a500f-78e2-94a5-69a9-6e882ffddf32',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days', 'Suppressions expiring in 30 days',
        'Approved suppressions that end within thirty days.', $cmd$SELECT s."Id" AS "Request",
        s."CaseKeyValue" AS "Key", s."ExpiryDate" AS "Expires",
        round(extract(epoch FROM (s."ExpiryDate" - (now() at time zone 'utc'))) / 86400)::integer AS "Days left",
        s."CreatedUser" AS "Requested by", s."DecidedUser" AS "Approved by", s."Reason" AS "Reason"
FROM "CaseSuppression" s WHERE s."StateId" = 2 AND s."ExpiryDate" >= (now() at time zone 'utc') AND s."ExpiryDate" <= (now() at time zone 'utc') + interval '30 days' ORDER BY s."ExpiryDate" LIMIT 500$cmd$,
        40, 1, 8, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Request', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Key', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Expires', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Days left', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Requested by', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Approved by', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.SuppressionsExpiringIn30Days'), 'Reason', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('fa24f5af-f693-7065-ee7f-ab4fee81442d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions', 'Wider impact of suppressions',
        'How many other transactions and keys each suppression also covers.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT s."Id" AS "Request", s."CaseKeyValue" AS "Key", CASE s."StateId"
                                                                      WHEN 1 THEN 'Pending'
                                                                      WHEN 2 THEN 'Approved'
                                                                      WHEN 3 THEN 'Rejected'
                                                                      ELSE 'Retracted' END AS "State",
        s."CountInCase" AS "Transactions in the case", s."WiderTransactions" AS "Other transactions covered",
        s."WiderKeys" AS "Other keys covered", CASE
                                                   WHEN s."WiderCapped" = 1 THEN 'Capped'
                                                   ELSE 'Complete' END AS "Count"
FROM "CaseSuppression" s CROSS JOIN w WHERE s."CreatedDate" >= w.f AND s."CreatedDate" < w.t ORDER BY s."WiderTransactions" DESC NULLS LAST LIMIT 500$cmd$,
        50, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Request', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Key', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'State', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Transactions in the case', 2, 4,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Other transactions covered', 2, 5,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Other keys covered', 2, 6, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.WiderImpactOfSuppressions'), 'Count', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f5d2d46a-dcd6-b786-67a9-f8ed4dc7d4a9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect', 'Overrides in force by rule and effect',
        'Overrides in force by rule and effect, with the soonest expiry.',
        $cmd$SELECT o."EntityAnalysisModelActivationRuleName" AS "Rule",
        CASE o."OverrideKind" WHEN 1 THEN 'Force' ELSE 'Suppress' END AS "Effect", count(*) AS "Overrides",
        min(o."DeleteExpiryDate") AS "Soonest expiry"
FROM "EntityAnalysisModelActivationRuleOverride" o WHERE (o."Deleted" = 0 OR o."Deleted" IS NULL) AND (o."DeleteExpiryDate" IS NULL OR o."DeleteExpiryDate" > (now() at time zone 'utc')) GROUP BY 1,
        2 ORDER BY 3 DESC LIMIT 500$cmd$, 60, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect'), 'Effect', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect'), 'Overrides', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesInForceByRuleAndEffect'), 'Soonest expiry', 4, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3beda4bf-1471-43c8-5076-459d7e6d7e27',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Cases.SuppressionsAndOverrides'),
        'Cases.SuppressionsAndOverrides.OverridesCreatedByMonth', 'Overrides created by month',
        'Overrides created in each month.', $cmd$WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms)
SELECT to_char(m.ms, 'YYYY-MM') AS "Month",
        count(o."Id") AS "Overrides" FROM m LEFT JOIN "EntityAnalysisModelActivationRuleOverride" o ON o."CreatedDate" >= m.ms AND o."CreatedDate" < m.ms + interval '1 month' GROUP BY m.ms ORDER BY m.ms$cmd$,
        70, 0, 6, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesCreatedByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Cases.SuppressionsAndOverrides.OverridesCreatedByMonth'), 'Overrides', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('6736dd5d-acd4-8ee1-b465-2fd034977c9b', 'Screening.SanctionsLists', 'Screening: Sanctions Lists',
        'The sanctions lists in detail: entries by source, import runs and rejected rows, stop tokens, hits by match distance and month and the screening configuration.',
        1, 12, 120, 120, 18, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a8ad5a7d-93a7-8c99-c688-c5952977477f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.From', 'From', 'How many days before today the period starts.', 4, '90', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('c5b2095c-d198-475f-2fef-175ee415cc4d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('201f5025-05f8-4fcb-c3c8-7e74c383650b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.ListedEntriesBySource', 'Listed entries by source',
        'How many entries each source holds.', $cmd$SELECT coalesce(s."Name", 'Unknown') AS "Source",
        count(*) AS "Entries" FROM "SanctionEntry" e LEFT JOIN "SanctionEntrySource" s ON s."Id" = e."SanctionEntrySourceId" WHERE (e."Deleted" = 0 OR e."Deleted" IS NULL) GROUP BY 1 ORDER BY 2 DESC$cmd$,
        10, 0, 4, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ListedEntriesBySource'), 'Source', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ListedEntriesBySource'), 'Entries', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('75977567-c1c7-3e6d-f196-6fccbca71834',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.EntriesAddedAndRemovedByImport', 'Entries added and removed by import',
        'Entries inserted, removed and rejected by each import.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', i."StartDate"), 'YYYY-MM-DD') AS "Import", sum(i."InsertedCount") AS "Inserted",
        sum(i."RemovedCount") AS "Removed", sum(i."RejectedCount") AS "Rejected"
FROM "SanctionEntryImport" i CROSS JOIN w WHERE i."StartDate" >= w.f AND i."StartDate" < w.t GROUP BY date_trunc('day', i."StartDate") ORDER BY date_trunc('day', i."StartDate")$cmd$,
        20, 0, 8, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.EntriesAddedAndRemovedByImport'), 'Import', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.EntriesAddedAndRemovedByImport'), 'Inserted', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.EntriesAddedAndRemovedByImport'), 'Removed', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.EntriesAddedAndRemovedByImport'), 'Rejected', 2, 4, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a1675ceb-1e59-04f1-d2cf-4e1c6b0063d1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.ImportRuns', 'Import runs',
        'Each sanctions list import with its counts, duration and outcome.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT s."Name" AS "Source", i."StartDate" AS "Started",
        round(extract(epoch FROM (i."EndDate" - i."StartDate")) / 60)::integer AS "Minutes",
        i."TotalRows" AS "Rows read", i."InsertedCount" AS "Inserted", i."RevivedCount" AS "Revived",
        i."UnchangedCount" AS "Unchanged", i."RemovedCount" AS "Removed", i."RejectedCount" AS "Rejected",
        CASE WHEN i."Successful" = 1 THEN 'Succeeded' ELSE 'Failed' END AS "Outcome", i."ErrorMessage" AS "Error"
FROM "SanctionEntryImport" i CROSS JOIN w LEFT JOIN "SanctionEntrySource" s ON s."Id" = i."SanctionEntrySourceId" WHERE i."StartDate" >= w.f AND i."StartDate" < w.t ORDER BY i."StartDate" DESC LIMIT 500$cmd$,
        30, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Source', 1, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Started', 4, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Minutes', 2, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Rows read', 2, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Inserted', 2, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Revived', 2, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Unchanged', 2, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Removed', 2, 8, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Rejected', 2, 9, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Outcome', 1, 10, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.ImportRuns'),
        'Error', 1, 11, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f8bcd6f9-1292-ecbd-0129-b0ff5bc27a12',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.RejectedRowsByReason', 'Rejected rows by reason',
        'Why list import rows were rejected.',
        $cmd$SELECT CASE r."ReasonId" WHEN 1 THEN 'Too few fields' WHEN 2 THEN 'No reference column' WHEN 3 THEN 'Could not be parsed' ELSE 'Other' END AS "Reason",
        count(*) AS "Rows" FROM "SanctionEntryRejection" r GROUP BY 1 ORDER BY 2 DESC$cmd$, 40, 0, 4, 3, NULL, NULL, 12,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRowsByReason'), 'Reason', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRowsByReason'), 'Rows', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b28c6ae8-1b63-ce8d-86d9-ef53351ccbca',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.RejectedRows', 'Rejected rows',
        'Individual rows rejected by imports with the reason.', $cmd$SELECT r."CreatedDate" AS "When",
        s."Name" AS "Source", r."RowNumber" AS "Row", CASE r."ReasonId"
                                                          WHEN 1 THEN 'Too few fields'
                                                          WHEN 2 THEN 'No reference column'
                                                          WHEN 3 THEN 'Could not be parsed'
                                                          ELSE 'Other' END AS "Reason", left(r."RawData", 80) AS
        "Start of the row"
        FROM "SanctionEntryRejection" r LEFT JOIN "SanctionEntrySource" s ON s."Id" = r."SanctionEntrySourceId" ORDER BY
        r."CreatedDate" DESC LIMIT 500$cmd$, 50, 1, 8, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRows'), 'When', 4, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRows'), 'Source', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRows'), 'Row', 2, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRows'), 'Reason', 1, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.RejectedRows'), 'Start of the row', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b6e9744d-998f-eeec-1837-f227cf2f9cdc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.StopTokens', 'Stop tokens', 'Words ignored when screening names, by category.',
        $cmd$SELECT t."Token" AS "Token",
        t."CategoryId" AS "Category" FROM "SanctionStopToken" t ORDER BY t."CategoryId", t."Token" LIMIT 500$cmd$, 60,
        1, 4, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.StopTokens'),
        'Token', 1, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Screening.SanctionsLists.StopTokens'),
        'Category', 2, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b344c844-1417-ca61-8eab-97402cc6b6d1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.HitsByMatchDistance', 'Hits by match distance',
        'Screening hits by how close the match was.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT 'Distance ' || (j.value)::text AS "Distance", count(*) AS "Hits" FROM "Archive" a CROSS JOIN w CROSS JOIN LATERAL jsonb_each(COALESCE(a."Json"->'sanction', '{}'::jsonb)) AS j(key, value)
WHERE a."CreatedDate" >= w.f AND a."CreatedDate" < w.t GROUP BY 1 ORDER BY 1$cmd$, 70, 0, 4, 3, NULL, NULL, 1, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.HitsByMatchDistance'), 'Distance', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.HitsByMatchDistance'), 'Hits', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e2696e15-61b4-3997-5ce8-88ff97a3186e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.HitsByMonth', 'Hits by month', 'Screening hits in each month.',
        $cmd$SELECT to_char(date_trunc('month', a."CreatedDate"), 'YYYY-MM') AS "Month", count(*) FILTER (WHERE a."Json"->'sanction' IS NOT NULL AND a."Json"->'sanction' <> '{}'::jsonb) AS "Hits"
FROM "Archive" a WHERE a."CreatedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months') GROUP BY date_trunc('month', a."CreatedDate") ORDER BY date_trunc('month', a."CreatedDate")$cmd$,
        80, 0, 8, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.HitsByMonth'), 'Month', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.HitsByMonth'), 'Hits', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a7ed95e4-6004-78f9-b416-4ced21e1dd9d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Screening.SanctionsLists'),
        'Screening.SanctionsLists.ScreeningConfiguration', 'Screening configuration',
        'How each screening is set up: field screened, algorithm and thresholds.', $cmd$SELECT s."Name" AS "Screening",
        s."MultipartStringDataName" AS "Field screened", s."Distance" AS "Distance",
        s."MatchAlgorithmId" AS "Algorithm", s."MinimumSimilarity" AS "Minimum similarity", s."CacheValue" AS "Cache",
        s."CacheInterval" AS "Cache interval",
        CASE WHEN s."Active" = 1 THEN 'Yes' ELSE 'No' END AS "Active",
        s."Version" AS "Version" FROM "EntityAnalysisModelSanction" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL) ORDER BY s."Name" LIMIT 500$cmd$,
        90, 1, 12, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Screening', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Field screened', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Distance', 5, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Algorithm', 5, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Minimum similarity', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Cache', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Cache interval', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Active', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Screening.SanctionsLists.ScreeningConfiguration'), 'Version', 2, 9, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('f4e5478d-f5c0-23d6-28ff-68b2c71d6027', 'Configuration.InventoryAndChangeAudit',
        'Configuration: Inventory and Change Audit',
        'What is configured and who changed it: configuration by model and kind, changes by user, the approvals register, items awaiting approval, locked configuration, counters and lists.',
        1, 12, 120, 120, 19, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1ae500ab-6831-4165-8bc1-38551264ad12',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.From', 'From', 'How many days before today the period starts.', 4, '90',
        0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3dd77e24-f56a-4018-f689-e10618c80821',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.To', 'To', 'How many days before today the period ends. 0 means today.',
        4, '0', 0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ddf0b416-066a-b2b1-4d79-4984b80d4831',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ConfigurationByModelAndKind', 'Configuration by model and kind',
        'How many configuration items of each kind each model holds.', $cmd$WITH ent AS (
    SELECT 'Activation rules' AS kind, r."EntityAnalysisModelId" AS model_id, 1 AS n FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Gateway rules', g."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelGatewayRule" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction rules', a."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelAbstractionRule" a WHERE (a."Deleted" = 0 OR a."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction calculations', c."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelAbstractionCalculation" c WHERE (c."Deleted" = 0 OR c."Deleted" IS NULL)
    UNION ALL SELECT 'TTL counters', t."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelTtlCounter" t WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL)
    UNION ALL SELECT 'Tags', g."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelTag" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL)
    UNION ALL SELECT 'Request fields', x."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelRequestXpath" x WHERE (x."Deleted" = 0 OR x."Deleted" IS NULL)
    UNION ALL SELECT 'Inline scripts', s."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelInlineScript" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL)
    UNION ALL SELECT 'Sanction screens', s."EntityAnalysisModelId", 1 FROM "EntityAnalysisModelSanction" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL)
)
SELECT coalesce(m."Name", 'Unknown') AS "Model", ent.kind AS "Kind",
        sum(ent.n) AS "Entities" FROM ent LEFT JOIN "EntityAnalysisModel" m ON m."Id" = ent.model_id GROUP BY 1,
        2 ORDER BY 1, 2$cmd$, 10, 0, 6, 3, NULL, NULL, 4, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ConfigurationByModelAndKind'), 'Model', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ConfigurationByModelAndKind'), 'Kind', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ConfigurationByModelAndKind'), 'Entities', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ae9d729a-5d4e-6c71-bd09-c2b12ac399ef',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ChangesByUserAndMonth', 'Changes by user and month',
        'Configuration changes each user made in each month.', $cmd$WITH chg AS (
    SELECT 'Activation rule' AS kind, v."Name" AS name, v."Version" AS version, v."CreatedUser" AS who, v."CreatedDate" AS at FROM "EntityAnalysisModelActivationRuleVersion" v
    UNION ALL SELECT 'Activation rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Gateway rule', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelGatewayRuleVersion" v
    UNION ALL SELECT 'Gateway rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelGatewayRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction rule', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelAbstractionRuleVersion" v
    UNION ALL SELECT 'Abstraction rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelAbstractionRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'TTL counter', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelTtlCounterVersion" v
    UNION ALL SELECT 'Tag', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelTagVersion" v
    UNION ALL SELECT 'Request field', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelRequestXpathVersion" v
    UNION ALL SELECT 'List', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelListVersion" v
    UNION ALL SELECT 'Model', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelVersion" v
)
SELECT coalesce(chg.who, 'Unknown') AS "User", to_char(date_trunc('month', chg.at), 'YYYY-MM') AS "Month", count(*) AS "Changes" FROM chg
WHERE chg.at >= date_trunc('month', (now() at time zone 'utc') - interval '11 months') GROUP BY 1,
        date_trunc('month', chg.at) ORDER BY date_trunc('month', chg.at), 1$cmd$, 20, 0, 6, 3, NULL, NULL, 15, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesByUserAndMonth'), 'User', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesByUserAndMonth'), 'Month', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesByUserAndMonth'), 'Changes', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('685d7055-ac5c-e1c3-7b8b-b732d3ba42f4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ChangeLog', 'Change log',
        'Recent configuration changes with who made them.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
        chg AS (
    SELECT 'Activation rule' AS kind, v."Name" AS name, v."Version" AS version, v."CreatedUser" AS who, v."CreatedDate" AS at FROM "EntityAnalysisModelActivationRuleVersion" v
    UNION ALL SELECT 'Activation rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Gateway rule', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelGatewayRuleVersion" v
    UNION ALL SELECT 'Gateway rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelGatewayRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction rule', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelAbstractionRuleVersion" v
    UNION ALL SELECT 'Abstraction rule', r."Name", r."Version", coalesce(r."UpdatedUser", r."CreatedUser"), coalesce(r."UpdatedDate", r."CreatedDate") FROM "EntityAnalysisModelAbstractionRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'TTL counter', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelTtlCounterVersion" v
    UNION ALL SELECT 'Tag', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelTagVersion" v
    UNION ALL SELECT 'Request field', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelRequestXpathVersion" v
    UNION ALL SELECT 'List', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelListVersion" v
    UNION ALL SELECT 'Model', v."Name", v."Version", v."CreatedUser", v."CreatedDate" FROM "EntityAnalysisModelVersion" v
)
SELECT chg.at AS "When", chg.kind AS "Kind", chg.name AS "Name", chg.version AS "Version",
        chg.who AS "By" FROM chg CROSS JOIN w WHERE chg.at >= w.f AND chg.at < w.t ORDER BY chg.at DESC LIMIT 1000$cmd$,
        30, 1, 12, 4, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangeLog'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangeLog'), 'Kind', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangeLog'), 'Name', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangeLog'), 'Version', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangeLog'), 'By', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6a1f2d5e-611e-50bc-c09b-deeb1b3359c9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ApprovalsRegister', 'Approvals register',
        'Approval decisions on configuration changes with the note.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT e."CreatedDate" AS "Decided", CASE e."EntityApprovalKindId"
                                                    WHEN 1 THEN 'Model'
                                                    WHEN 2 THEN 'List'
                                                    WHEN 3 THEN 'List value'
                                                    WHEN 4 THEN 'Dictionary'
                                                    WHEN 5 THEN 'Dictionary value'
                                                    WHEN 6 THEN 'Request field'
                                                    WHEN 7 THEN 'Inline script'
                                                    WHEN 8 THEN 'Inline function'
                                                    WHEN 9 THEN 'Gateway rule'
                                                    WHEN 10 THEN 'Sanction'
                                                    WHEN 11 THEN 'Abstraction rule'
                                                    WHEN 12 THEN 'Abstraction calculation'
                                                    WHEN 13 THEN 'TTL counter'
                                                    WHEN 14 THEN 'HTTP adaptation'
                                                    WHEN 15 THEN 'Exhaustive model'
                                                    WHEN 16 THEN 'Activation rule'
                                                    WHEN 17 THEN 'Tag'
                                                    WHEN 18 THEN 'Advanced analytics instance'
                                                    WHEN 19 THEN 'Response elevation range'
                                                    WHEN 20 THEN 'Graph recall'
                                                    WHEN 21 THEN 'Svirfd'
                                                    WHEN 22 THEN 'Override'
                                                    WHEN 23 THEN 'Rule override'
                                                    ELSE 'Other' END AS "Kind", e."EntityId" AS "Entity",
        e."EntityVersion" AS "Version", CASE e."StateId" WHEN 1 THEN 'Approved' ELSE 'Rejected' END AS "Decision",
        e."CreatedUser" AS "By", e."Note" AS "Note"
FROM "EntityApproval" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t ORDER BY e."CreatedDate" DESC LIMIT 1000$cmd$,
        40, 1, 12, 4, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Decided', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Kind', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Entity', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Version', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Decision', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'By', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ApprovalsRegister'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('6d9c62f0-f493-4c60-b74c-6bc57dd8ea51',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind', 'Awaiting approval by kind',
        'Changes waiting for approval and how long.', $cmd$SELECT p.kind AS "Kind", p.name AS "Name",
        p.version AS "Version", p.made_by AS "Made by",
        round(extract(epoch FROM ((now() at time zone 'utc') - p.made_at)) / 86400)::integer AS "Days waiting"
FROM (
    SELECT 'Activation rule' AS kind, 16 AS k, r."Id" AS id, r."Name" AS name, r."Version" AS version, r."CreatedUser" AS made_by, r."CreatedDate" AS made_at FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Gateway rule', 9, g."Id", g."Name", g."Version", g."CreatedUser", g."CreatedDate" FROM "EntityAnalysisModelGatewayRule" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction rule', 11, a."Id", a."Name", a."Version", a."CreatedUser", a."CreatedDate" FROM "EntityAnalysisModelAbstractionRule" a WHERE (a."Deleted" = 0 OR a."Deleted" IS NULL)
    UNION ALL SELECT 'TTL counter', 13, t."Id", t."Name", t."Version", t."CreatedUser", t."CreatedDate" FROM "EntityAnalysisModelTtlCounter" t WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL)
    UNION ALL SELECT 'Tag', 17, g."Id", g."Name", g."Version", g."CreatedUser", g."CreatedDate" FROM "EntityAnalysisModelTag" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL)
    UNION ALL SELECT 'List', 2, l."Id", l."Name", l."Version", l."CreatedUser", l."CreatedDate" FROM "EntityAnalysisModelList" l WHERE (l."Deleted" = 0 OR l."Deleted" IS NULL)
) p
WHERE NOT EXISTS (SELECT 1 FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = p.k AND e."EntityId" = p.id AND e."EntityVersion" = p.version AND e."StateId" = 1) ORDER BY 5 DESC NULLS LAST,
        1, 2 LIMIT 500$cmd$, 50, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind'), 'Kind', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind'), 'Name', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind'), 'Version', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind'), 'Made by', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.AwaitingApprovalByKind'), 'Days waiting', 2, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d5e981ad-99df-84b8-640a-033539865368',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges', 'Rejected and returned changes',
        'Changes that were rejected or returned to their maker.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT e."CreatedDate" AS "Decided", CASE e."EntityApprovalKindId"
                                                    WHEN 1 THEN 'Model'
                                                    WHEN 2 THEN 'List'
                                                    WHEN 3 THEN 'List value'
                                                    WHEN 4 THEN 'Dictionary'
                                                    WHEN 5 THEN 'Dictionary value'
                                                    WHEN 6 THEN 'Request field'
                                                    WHEN 7 THEN 'Inline script'
                                                    WHEN 8 THEN 'Inline function'
                                                    WHEN 9 THEN 'Gateway rule'
                                                    WHEN 10 THEN 'Sanction'
                                                    WHEN 11 THEN 'Abstraction rule'
                                                    WHEN 12 THEN 'Abstraction calculation'
                                                    WHEN 13 THEN 'TTL counter'
                                                    WHEN 14 THEN 'HTTP adaptation'
                                                    WHEN 15 THEN 'Exhaustive model'
                                                    WHEN 16 THEN 'Activation rule'
                                                    WHEN 17 THEN 'Tag'
                                                    WHEN 18 THEN 'Advanced analytics instance'
                                                    WHEN 19 THEN 'Response elevation range'
                                                    WHEN 20 THEN 'Graph recall'
                                                    WHEN 21 THEN 'Svirfd'
                                                    WHEN 22 THEN 'Override'
                                                    WHEN 23 THEN 'Rule override'
                                                    ELSE 'Other' END AS "Kind", e."EntityId" AS "Entity",
        e."EntityVersion" AS "Version", CASE e."StateId" WHEN 1 THEN 'Approved' ELSE 'Rejected' END AS "Decision",
        e."CreatedUser" AS "By", e."Note" AS "Note",
        e."ReturnedDate" AS "Returned", e."ReturnedUser" AS "Returned by"
FROM "EntityApproval" e CROSS JOIN w WHERE e."CreatedDate" >= w.f AND e."CreatedDate" < w.t AND (e."StateId" = 2 OR e."ReturnedDate" IS NOT NULL) ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$,
        60, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Decided', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Kind', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Entity', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Version', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Decision', 1, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'By', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Note', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Returned', 4, 8, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RejectedAndReturnedChanges'), 'Returned by', 1, 9, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4f5c407a-993a-d73a-0b86-5d9608bfc5c1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth', 'Rule approval turnaround by month',
        'The spread of time rules took to approve, by month.',
        $cmd$SELECT to_char(date_trunc('month', e."CreatedDate"), 'YYYY-MM') AS "Month",
        round(min(extract(epoch FROM (e."CreatedDate" - v."CreatedDate")) / 3600)::numeric, 1) AS "Minimum",
        round((percentile_cont(0.25) WITHIN GROUP (ORDER BY extract(epoch FROM (e."CreatedDate" - v."CreatedDate")) / 3600)):: numeric, 1) AS "First quartile",
        round((percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM (e."CreatedDate" - v."CreatedDate")) / 3600)):: numeric, 1) AS "Median",
        round((percentile_cont(0.75) WITHIN GROUP (ORDER BY extract(epoch FROM (e."CreatedDate" - v."CreatedDate")) / 3600)):: numeric, 1) AS "Third quartile",
        round(max(extract(epoch FROM (e."CreatedDate" - v."CreatedDate")) / 3600)::numeric, 1) AS "Maximum"
FROM "EntityApproval" e JOIN "EntityAnalysisModelActivationRuleVersion" v ON e."EntityApprovalKindId" = 16 AND v."EntityAnalysisModelActivationRuleId" = e."EntityId" AND v."Version" = e."EntityVersion"
WHERE e."StateId" IN (1, 2) AND e."CreatedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months') GROUP BY date_trunc('month', e."CreatedDate") ORDER BY date_trunc('month', e."CreatedDate")$cmd$,
        70, 1, 6, 3, NULL, NULL, 17, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'Month', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'Minimum', 3, 2, 11, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'First quartile', 3, 3,
        12, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'Median', 3, 4, 13, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'Third quartile', 3, 5,
        14, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RuleApprovalTurnaroundByMonth'), 'Maximum', 3, 6, 15, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('035b0960-faae-80ae-abc4-14f2d9cfef05',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker', 'Changes approved by their maker',
        'Changes where the maker also approved, which governance should prevent.',
        $cmd$SELECT e."CreatedDate" AS "Approved", r."Name" AS "Rule", e."EntityVersion" AS "Version", e."CreatedUser" AS "Maker and approver"
FROM "EntityApproval" e JOIN (SELECT r."Id" AS id, r."Name" AS "Name", r."Version" AS version, r."CreatedUser" AS maker FROM "EntityAnalysisModelActivationRule" r
                              UNION ALL SELECT v."EntityAnalysisModelActivationRuleId", v."Name", v."Version", v."CreatedUser" FROM "EntityAnalysisModelActivationRuleVersion" v) r
  ON e."EntityApprovalKindId" = 16 AND r.id = e."EntityId" AND r.version = e."EntityVersion" AND r.maker = e."CreatedUser" ORDER BY e."CreatedDate" DESC LIMIT 500$cmd$,
        80, 1, 6, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker'), 'Approved', 4, 1, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker'), 'Rule', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker'), 'Version', 2, 3, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ChangesApprovedByTheirMaker'), 'Maker and approver', 1, 4,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('09df605c-6bcf-13c4-341f-829c202b5924',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration', 'Inactive and locked configuration',
        'Configuration that is inactive or locked.', $cmd$SELECT x.kind AS "Kind", x.name AS "Name",
        CASE WHEN x.active = 0 THEN 'Inactive' ELSE 'Active' END AS "State",
        CASE WHEN x.locked = 1 THEN 'Locked' ELSE 'Unlocked' END AS "Lock", x.version AS "Version"
FROM (
    SELECT 'Activation rule' AS kind, r."Name" AS name, coalesce(r."Active", 0) AS active, coalesce(r."Locked", 0) AS locked, r."Version" AS version FROM "EntityAnalysisModelActivationRule" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL)
    UNION ALL SELECT 'Gateway rule', g."Name", coalesce(g."Active", 0), coalesce(g."Locked", 0), g."Version" FROM "EntityAnalysisModelGatewayRule" g WHERE (g."Deleted" = 0 OR g."Deleted" IS NULL)
    UNION ALL SELECT 'Abstraction rule', a."Name", coalesce(a."Active", 0), coalesce(a."Locked", 0), a."Version" FROM "EntityAnalysisModelAbstractionRule" a WHERE (a."Deleted" = 0 OR a."Deleted" IS NULL)
    UNION ALL SELECT 'TTL counter', t."Name", coalesce(t."Active", 0), coalesce(t."Locked", 0), t."Version" FROM "EntityAnalysisModelTtlCounter" t WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL)
) x WHERE x.active = 0 OR x.locked = 1 ORDER BY 1, 2 LIMIT 500$cmd$, 90, 1, 6, 2, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration'), 'Kind', 1, 1, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration'), 'Name', 1, 2, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration'), 'State', 1, 3, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration'), 'Lock', 1, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.InactiveAndLockedConfiguration'), 'Version', 2, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('ce9781d3-b0aa-c3bc-6a60-79e0fcd2c140',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting', 'Request fields and reporting',
        'The fields of the request payload and whether they are available to reports and search.',
        $cmd$SELECT x."Name" AS "Field", x."XPath" AS "Path", CASE x."DataTypeId"
                                                                  WHEN 1 THEN 'String'
                                                                  WHEN 2 THEN 'Integer'
                                                                  WHEN 3 THEN 'Float'
                                                                  WHEN 4 THEN 'Date'
                                                                  WHEN 5 THEN 'Boolean'
                                                                  ELSE 'Other' END AS "Type",
        CASE WHEN coalesce(x."ReportTable", 0) = 1 THEN 'Yes' ELSE 'No' END AS "Available to reports", CASE
                                                                                                           WHEN x."SearchKey" = 1
                                                                                                               THEN 'Yes'
                                                                                                           ELSE 'No' END AS "Search key"
FROM "EntityAnalysisModelRequestXpath" x WHERE (x."Deleted" = 0 OR x."Deleted" IS NULL) ORDER BY 4 DESC,
        1 LIMIT 500$cmd$, 100, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting'), 'Field', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting'), 'Path', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting'), 'Type', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting'), 'Available to reports', 1, 4,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.RequestFieldsAndReporting'), 'Search key', 1, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('72f4533d-4c45-01f0-b948-074f480b8ba8',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.TTLCounterInventory', 'TTL counter inventory',
        'Every time-to-live counter with its window and state.', $cmd$SELECT t."Name" AS "Counter",
        t."TtlCounterDataName" AS "Counts field", t."TtlCounterValue" AS "Window", t."TtlCounterInterval" AS "Interval",
        CASE WHEN t."OnlineAggregation" = 1 THEN 'Yes' ELSE 'No' END AS "Online aggregation",
        CASE WHEN t."Active" = 1 THEN 'Yes' ELSE 'No' END AS "Active",
        t."Version" AS "Version" FROM "EntityAnalysisModelTtlCounter" t WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL) ORDER BY t."Name" LIMIT 500$cmd$,
        110, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Counter', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Counts field', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Window', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Interval', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Online aggregation', 1, 5, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Active', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.TTLCounterInventory'), 'Version', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1851e9ca-126d-cf3e-da02-0d225cae5e9c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Configuration.InventoryAndChangeAudit'),
        'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring', 'Lists and values expiring',
        'Lists with values that expire in the next thirty days.', $cmd$SELECT l."Name" AS "List",
        count(v."Id") AS "Values",
        count(v."Id") FILTER (WHERE v."DeleteExpiryDate" IS NOT NULL AND v."DeleteExpiryDate" <= (now() at time zone 'utc') + interval '30 days') AS "Expiring in 30 days",
        min(v."DeleteExpiryDate") AS "Soonest expiry", CASE WHEN l."Active" = 1 THEN 'Yes' ELSE 'No' END AS "Active",
        l."Version" AS "Version"
FROM "EntityAnalysisModelList" l LEFT JOIN "EntityAnalysisModelListValue" v ON v."EntityAnalysisModelListId" = l."Id" AND (v."Deleted" = 0 OR v."Deleted" IS NULL)
WHERE (l."Deleted" = 0 OR l."Deleted" IS NULL) GROUP BY l."Id", l."Name", l."Active",
        l."Version" ORDER BY 1 LIMIT 500$cmd$, 120, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'List', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'Values', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'Expiring in 30 days', 2, 3,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'Soonest expiry', 4, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'Active', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Configuration.InventoryAndChangeAudit.ListsAndValuesExpiring'), 'Version', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('652e139d-7ef9-1de8-999b-c34390acab61', 'Models.MachineLearning', 'Models: Machine Learning',
        'The machine learning models: Exhaustive search models and their promoted model''s confusion matrix, ROC curve and variable correlation, and advanced analytics training runs and metrics.',
        1, 12, 120, 120, 20, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e1174ed0-594e-5d99-c5af-81aa100cc248',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.ExhaustiveModels', 'Exhaustive models',
        'Exhaustive search models with status, score and days since trained.', $cmd$SELECT x."Name" AS "Model",
        CASE x."StatusId"
            WHEN 16 THEN 'Finished'
            WHEN 19 THEN 'Stopped'
            WHEN 20 THEN 'No data'
            ELSE 'Status ' || x."StatusId" END AS "Status", x."Models" AS "Models tried",
        round(x."Score"::numeric, 3) AS "Score",
        x."CreatedDate" AS "Started", x."CompletedDate" AS "Completed",
        round(extract(epoch FROM ((now() at time zone 'utc') - x."CompletedDate")) / 86400)::integer AS "Days since trained"
FROM "ExhaustiveSearchInstance" x WHERE (x."Deleted" = 0 OR x."Deleted" IS NULL) ORDER BY x."Name" LIMIT 500$cmd$, 10,
        1, 12, 2, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Model', 1, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Status', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Models tried', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Score', 3, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Started', 4, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Completed', 4, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ExhaustiveModels'), 'Days since trained', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('cc53def4-3b28-62d8-0666-3afc3570916a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.PromotedModelConfusionMatrix', 'Promoted model confusion matrix',
        'Predicted against actual for the promoted model.', $cmd$SELECT v.actual AS "Actual",
        v.predicted AS "Predicted", v.n AS "Records"
FROM (SELECT pt."TruePositive" AS tp, pt."TrueNegative" AS tn, pt."FalsePositive" AS fp, pt."FalseNegative" AS fn
      FROM "ExhaustiveSearchInstancePromotedTrialInstance" pt WHERE (pt."Deleted" = 0 OR pt."Deleted" IS NULL) ORDER BY pt."Id" DESC LIMIT 1) p
CROSS JOIN LATERAL (VALUES ('Fraud', 'Fraud', p.tp), ('Fraud', 'Not fraud', p.fn), ('Not fraud', 'Fraud', p.fp), ('Not fraud', 'Not fraud', p.tn)) AS v(actual, predicted, n) ORDER BY v.actual,
        v.predicted$cmd$, 20, 0, 4, 3, NULL, NULL, 15, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.PromotedModelConfusionMatrix'), 'Actual', 1, 1, 24, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.PromotedModelConfusionMatrix'), 'Predicted', 1, 2, 25, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.PromotedModelConfusionMatrix'), 'Records', 2, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d6ebbb10-12ce-0660-45af-7ad6b361768b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.ROCCurveOfThePromotedModel', 'ROC curve of the promoted model',
        'The ROC curve of the promoted model.',
        $cmd$SELECT round((r."FalsePositive"::numeric / NULLIF(r."FalsePositive" + r."TrueNegative", 0)), 4) AS "False positive rate",
        round((r."TruePositive"::numeric / NULLIF(r."TruePositive" + r."FalseNegative", 0)), 4) AS "True positive rate"
FROM "ExhaustiveSearchInstancePromotedTrialInstanceRoc" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL) ORDER BY r."Threshold" LIMIT 2000$cmd$,
        30, 0, 4, 3, NULL, NULL, 13, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ROCCurveOfThePromotedModel'), 'False positive rate', 3, 1, 4, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ROCCurveOfThePromotedModel'), 'True positive rate', 3, 2, 5, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b0cf2de7-2dca-f5fd-f07a-9b991d41b4e6',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.VariableCorrelationWithTheOutcome', 'Variable correlation with the outcome',
        'How strongly each variable correlates with the outcome.', $cmd$SELECT v."Name" AS "Variable",
        round(v."Correlation"::numeric, 4) AS "Correlation", v."CorrelationAbsRank" AS "Rank" FROM "ExhaustiveSearchInstanceVariable" v
WHERE (v."Deleted" = 0 OR v."Deleted" IS NULL) AND v."Correlation" IS NOT NULL ORDER BY v."CorrelationAbsRank" LIMIT 25$cmd$,
        40, 1, 4, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "GridHidden", "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.VariableCorrelationWithTheOutcome'), 'Variable', 1, 1, 1, 1, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.VariableCorrelationWithTheOutcome'), 'Correlation', 3, 2, 2, 1, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.VariableCorrelationWithTheOutcome'), 'Rank', 2, 3, NULL, NULL, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('b93709d5-898c-6db5-de58-6fbd44472aea',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.ScoreOfEachTrialOverTheSearch', 'Score of each trial over the search',
        'The score of each trial over the search.',
        $cmd$SELECT row_number() OVER (ORDER BY t."CreatedDate", t."Id")::text AS "Trial", round(t."Score"::numeric, 4) AS "Score"
FROM "ExhaustiveSearchInstanceTrialInstance" t WHERE (t."Deleted" = 0 OR t."Deleted" IS NULL) AND t."Score" IS NOT NULL ORDER BY t."CreatedDate",
        t."Id" LIMIT 2000$cmd$, 50, 0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ScoreOfEachTrialOverTheSearch'), 'Trial', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.ScoreOfEachTrialOverTheSearch'), 'Score', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2ef96321-06f0-9d56-d61e-96002052b0b0',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.PredictedAgainstActual', 'Predicted against actual',
        'The predicted against the actual value of the promoted model.',
        $cmd$SELECT round(p."Predicted"::numeric, 4) AS "Predicted",
        p."Actual" AS "Actual" FROM "ExhaustiveSearchInstancePromotedTrialInstancePredictedActual" p WHERE (p."Deleted" = 0 OR p."Deleted" IS NULL) ORDER BY 1,
        2 LIMIT 2000$cmd$, 60, 0, 6, 3, NULL, NULL, 13, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.PredictedAgainstActual'), 'Predicted', 3, 1, 4, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.PredictedAgainstActual'), 'Actual', 3, 2, 5, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('336b297d-e0aa-de68-e402-d083a979900e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.AdvancedAnalyticsTrainingRuns', 'Advanced analytics training runs',
        'Every advanced analytics training run with status and progress.', $cmd$SELECT r."CreatedDate" AS "Created",
        r."CreatedUser" AS "By", r."KindId" AS "Kind", r."StatusId" AS "Status",
        round(r."Progress"::numeric, 2) AS "Progress", r."StartedDate" AS "Started", r."CompletedDate" AS "Completed",
        r."Error" AS "Error"
FROM "AdvancedAnalyticsTrainingRun" r WHERE (r."Deleted" = 0 OR r."Deleted" IS NULL) ORDER BY r."CreatedDate" DESC LIMIT 500$cmd$,
        70, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Created', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'By', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Kind', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Status', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Progress', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Started', 4, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Completed', 4, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsTrainingRuns'), 'Error', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3ecb28ab-0a0d-f39f-4b2e-b534f147b8f8',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.AdvancedAnalyticsMetricsByRun', 'Advanced analytics metrics by run',
        'The metrics of the chosen training run.', $cmd$SELECT m."Name" AS "Metric",
        round(avg(m."Value")::numeric, 4) AS "Value" FROM "AdvancedAnalyticsTrainingRunMetric" m GROUP BY 1 ORDER BY 1$cmd$,
        80, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsMetricsByRun'), 'Metric', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsMetricsByRun'), 'Value', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a4828cfd-00c4-66ec-28b4-f3bf20b4c128',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Models.MachineLearning'),
        'Models.MachineLearning.AdvancedAnalyticsVariableImportance', 'Advanced analytics variable importance',
        'The importance of each variable in the chosen training run.', $cmd$SELECT v."Name" AS "Variable",
        round(avg(v."Importance")::numeric, 4) AS "Importance" FROM "AdvancedAnalyticsTrainingRunVariable" v WHERE v."Importance" IS NOT NULL GROUP BY 1 ORDER BY 2 DESC LIMIT 25$cmd$,
        90, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsVariableImportance'), 'Variable', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Models.MachineLearning.AdvancedAnalyticsVariableImportance'), 'Importance', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('afe6110c-51c6-f51e-4c11-dd2d33a669cd', 'Network.Graph', 'Network: Graph',
        'The network analysis of linked entities: communities, patterns detected, the most connected nodes by PageRank, nodes near confirmed cases, edges and component sizes.',
        1, 12, 120, 120, 21, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f62c6e1f-0d8b-3641-07b1-b3935c704e5f',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.CommunitiesBySizeAndConfirmedRate', 'Communities by size and confirmed rate',
        'Communities by size against how often their cases were confirmed.', $cmd$SELECT c."Size" AS "Size",
        round((c."ConfirmedRate" * 100):: numeric, 1) AS "Confirmed rate %",
        c."ConfirmedCount" AS "Confirmed" FROM "GraphCommunity" c WHERE (c."Deleted" = 0 OR c."Deleted" IS NULL) AND c."ConfirmedRate" IS NOT NULL ORDER BY 1,
        2 LIMIT 2000$cmd$, 10, 0, 6, 3, NULL, NULL, 13, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.CommunitiesBySizeAndConfirmedRate'), 'Size', 2, 1, 4, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.CommunitiesBySizeAndConfirmedRate'), 'Confirmed rate %', 3, 2, 5, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.CommunitiesBySizeAndConfirmedRate'), 'Confirmed', 2, 3, 6, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2759f065-1005-65e7-7768-ced3a04288dc',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.CommunityLeagueTable', 'Community league table',
        'Communities ranked with density and confirmed rate.', $cmd$SELECT c."Label" AS "Community",
        c."Size" AS "Members", round(c."Density"::numeric, 3) AS "Density", c."ClosedCount" AS "Closed cases",
        c."ConfirmedCount" AS "Confirmed", round((c."ConfirmedRate" * 100):: numeric, 1) AS "Confirmed rate %",
        round(c."TenantRateRatio"::numeric, 2) AS "Against the whole tenant",
        c."ComputedDate" AS "Computed" FROM "GraphCommunity" c WHERE (c."Deleted" = 0 OR c."Deleted" IS NULL) ORDER BY c."ConfirmedRate" DESC NULLS LAST LIMIT 200$cmd$,
        20, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Community', 1, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Members', 2, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Density', 3, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Closed cases', 2, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Confirmed', 2, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Confirmed rate %', 3, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Against the whole tenant', 3, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.CommunityLeagueTable'),
        'Computed', 4, 8, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('54fcc294-fa0f-198c-ac32-c690ca23f127',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.PatternsByKindAndState', 'Patterns by kind and state', 'Detected patterns by kind and state.',
        $cmd$SELECT CASE p."KindId" WHEN 1 THEN 'Fan-out' WHEN 2 THEN 'Fan-in' WHEN 3 THEN 'Gather-scatter' WHEN 4 THEN 'Scatter-gather' WHEN 5 THEN 'Temporal cycle' WHEN 6 THEN 'Pass-through' WHEN 7 THEN 'Smurfing one' WHEN 8 THEN 'Smurfing two' WHEN 9 THEN 'Structuring window' ELSE 'Dense block' END AS "Pattern",
        CASE p."StateId" WHEN 1 THEN 'New' WHEN 2 THEN 'Seen' WHEN 3 THEN 'Dismissed' ELSE 'Cased' END AS "State",
        count(*) AS "Patterns" FROM "GraphPattern" p GROUP BY 1, 2 ORDER BY 1, 2$cmd$, 30, 0, 6, 3, NULL, NULL, 4, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.PatternsByKindAndState'), 'Pattern', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.PatternsByKindAndState'), 'State', 1, 2, 3, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.PatternsByKindAndState'), 'Patterns', 2, 3, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f80aad1c-8ff9-0caa-bfd5-3e9f17f25724',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.PatternsDetectedByWeek', 'Patterns detected by week', 'Patterns detected each week.',
        $cmd$SELECT to_char(date_trunc('week', p."FirstDetectedDate"), 'IYYY-"W"IW') AS "Week",
        count(*) AS "Patterns" FROM "GraphPattern" p WHERE p."FirstDetectedDate" >= (now() at time zone 'utc') - interval '84 days' GROUP BY date_trunc('week', p."FirstDetectedDate") ORDER BY date_trunc('week', p."FirstDetectedDate")$cmd$,
        40, 0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.PatternsDetectedByWeek'), 'Week', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.PatternsDetectedByWeek'), 'Patterns', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('9f0e6182-d955-ebc5-149e-c714971ef8f2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.PatternRegister', 'Pattern register', 'Each detected pattern with its score, members and case.',
        $cmd$SELECT p."FirstDetectedDate" AS "Detected", CASE p."KindId"
                                                             WHEN 1 THEN 'Fan-out'
                                                             WHEN 2 THEN 'Fan-in'
                                                             WHEN 3 THEN 'Gather-scatter'
                                                             WHEN 4 THEN 'Scatter-gather'
                                                             WHEN 5 THEN 'Temporal cycle'
                                                             WHEN 6 THEN 'Pass-through'
                                                             WHEN 7 THEN 'Smurfing one'
                                                             WHEN 8 THEN 'Smurfing two'
                                                             WHEN 9 THEN 'Structuring window'
                                                             ELSE 'Dense block' END AS "Pattern",
        round(p."Score"::numeric, 3) AS "Score", p."MemberCount" AS "Members",
        CASE p."StateId" WHEN 1 THEN 'New' WHEN 2 THEN 'Seen' WHEN 3 THEN 'Dismissed' ELSE 'Cased' END AS "State",
        p."CaseId" AS "Case", p."DecidedUser" AS "Decided by"
FROM "GraphPattern" p ORDER BY p."FirstDetectedDate" DESC LIMIT 500$cmd$, 50, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Detected', 4, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Pattern', 1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Score', 3, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Members', 2, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'State', 1, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Case', 2, 6, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.PatternRegister'),
        'Decided by', 1, 7, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('8cc6348d-bac6-c08d-cbb5-aad5231fcf60',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.MostConnectedNodesByPageRank', 'Most connected nodes by PageRank',
        'The most connected nodes ranked by PageRank with confirmed cases nearby.',
        $cmd$SELECT n."Key" AS "Kind of identifier", n."Value" AS "Identifier", n."Degree" AS "Connections",
        round(n."PageRank"::numeric, 6) AS "PageRank", n."ConfirmedWithin1" AS "Confirmed within 1 hop",
        n."ConfirmedWithin2" AS "Within 2", n."ConfirmedWithin3" AS "Within 3", CASE
                                                                                    WHEN n."Hub" = 1 THEN 'Yes'
                                                                                    ELSE 'No' END AS "Hub"
FROM "GraphNode" n ORDER BY n."PageRank" DESC NULLS LAST LIMIT 100$cmd$, 60, 1, 6, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Kind of identifier', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Identifier', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Connections', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'PageRank', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Confirmed within 1 hop', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Within 2', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Within 3', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.MostConnectedNodesByPageRank'), 'Hub', 1, 8, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('28c336fe-9b23-247a-da5c-ed55e39fc020',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'),
        'Network.Graph.NodesNearConfirmedCases', 'Nodes near confirmed cases', 'Nodes by distance to a confirmed case.',
        $cmd$SELECT v.label AS "Distance", v.n AS "Nodes" FROM (SELECT count(*) FILTER (WHERE n."ConfirmedWithin1" > 0) AS d1, count(*) FILTER (WHERE n."ConfirmedWithin2" > 0) AS d2, count(*) FILTER (WHERE n."ConfirmedWithin3" > 0) AS d3 FROM "GraphNode" n) x
CROSS JOIN LATERAL (VALUES ('Within 1 hop', x.d1), ('Within 2 hops', x.d2), ('Within 3 hops', x.d3)) AS v(label, n) ORDER BY v.label$cmd$,
        70, 0, 6, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.NodesNearConfirmedCases'), 'Distance', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Network.Graph.NodesNearConfirmedCases'), 'Nodes', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('442a4cb8-70f1-1828-39c2-b8e4c3b8b04d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'), 'Network.Graph.EdgesByKind',
        'Edges by kind', 'Edges by kind with their total amount.',
        $cmd$SELECT CASE e."KindId" WHEN 1 THEN 'Identity' WHEN 2 THEN 'Money flow' WHEN 3 THEN 'Ownership' WHEN 4 THEN 'Resolution' ELSE 'Case' END AS "Kind",
        count(*) AS "Edges",
        round(sum(e."AmountSum")::numeric, 0) AS "Amount" FROM "GraphEdge" e GROUP BY 1 ORDER BY 2 DESC$cmd$, 80, 1, 6,
        3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.EdgesByKind'), 'Kind',
        1, 1, 1, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.EdgesByKind'), 'Edges',
        2, 2, 2, 1, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.EdgesByKind'), 'Amount',
        3, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('3d403956-9048-d163-9795-b39158d5f9ad',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Network.Graph'), 'Network.Graph.ComponentSizes',
        'Component sizes', 'A histogram of connected component sizes.',
        $cmd$SELECT n."ComponentSize" AS "Component size" FROM "GraphNode" n WHERE n."ComponentSize" IS NOT NULL ORDER BY 1 LIMIT 5000$cmd$,
        90, 0, 6, 3, NULL, NULL, 14, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Network.Graph.ComponentSizes'),
        'Component size', 2, 1, 2, 1, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('e08ab804-d320-dc4e-f724-72a0f37840b0', 'Platform.HealthAndPerformance', 'Platform: Health and Performance',
        'How the platform is running: invocations, response time, time and memory by stage, queue balances, archiver timings and warnings, nodes and synchronisation, and reprocessing runs.',
        1, 12, 120, 120, 22, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('af5642ae-27b4-25df-d7de-62ada119bb1a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.From', 'From', 'How many days before today the period starts.', 4, '7', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('e71e853f-bc09-2842-cc68-46a228bed77d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0',
        0, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0d31b84c-8de0-2a86-55be-edc98456ad42',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.InvocationsByHour', 'Invocations by hour', 'Invocations and alerts each hour.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('hour', c."CreatedDate"), 'MM-DD HH24:00') AS "Hour", sum(c."ModelInvoke") AS "Invocations",
        sum(c."ResponseElevation") AS "Alerts"
FROM "EntityAnalysisModelProcessingCounter" c JOIN "EntityAnalysisModel" m ON m."Guid" = c."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE c."CreatedDate" >= w.f AND c."CreatedDate" < w.t GROUP BY date_trunc('hour', c."CreatedDate") ORDER BY date_trunc('hour', c."CreatedDate")$cmd$,
        10, 0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.InvocationsByHour'), 'Hour', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.InvocationsByHour'), 'Invocations', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.InvocationsByHour'), 'Alerts', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('94b1dae7-d68d-c96d-bc1a-345e43447e4c',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ResponseTime', 'Response time', 'Mean and slowest response time each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', c."CreatedDate"), 'YYYY-MM-DD') AS "Day",
        round((sum(c."ModelTotalResponseTime")::numeric / NULLIF(sum(c."ModelInvoke"), 0)), 0) AS "Mean microseconds",
        max(c."MaxResponseTimeMicroseconds") AS "Slowest microseconds"
FROM "EntityAnalysisModelProcessingCounter" c JOIN "EntityAnalysisModel" m ON m."Guid" = c."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE c."CreatedDate" >= w.f AND c."CreatedDate" < w.t GROUP BY date_trunc('day', c."CreatedDate") ORDER BY date_trunc('day', c."CreatedDate")$cmd$,
        20, 0, 6, 3, NULL, NULL, 16, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ResponseTime'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ResponseTime'), 'Mean microseconds', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ResponseTime'), 'Slowest microseconds', 2, 3, 27, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0b1ec137-f865-55d1-b0ff-77117fbb6eb4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.TimeSpentByStage', 'Time spent by stage',
        'Time spent in each processing stage by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', p."CreatedDate"), 'YYYY-MM-DD') AS "Day", CASE p."StageId"
                                                                                          WHEN 1 THEN 'Parse'
                                                                                          WHEN 2 THEN 'Extraction'
                                                                                          WHEN 3 THEN 'Gateway'
                                                                                          WHEN 4 THEN 'Abstraction'
                                                                                          WHEN 5 THEN 'Calculation'
                                                                                          WHEN 6 THEN 'Activation'
                                                                                          WHEN 7 THEN 'Response'
                                                                                          ELSE 'Stage ' || p."StageId" END AS "Stage",
        round(sum(p."TotalMicroseconds") / 1000000.0, 2) AS "Seconds"
FROM "EntityAnalysisModelStagePerformanceCounter" p JOIN "EntityAnalysisModel" m ON m."Guid" = p."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE p."CreatedDate" >= w.f AND p."CreatedDate" < w.t GROUP BY date_trunc('day', p."CreatedDate"),
        2 ORDER BY date_trunc('day', p."CreatedDate"), 2$cmd$, 30, 0, 6, 3, NULL, NULL, 4, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.TimeSpentByStage'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.TimeSpentByStage'), 'Stage', 1, 2, 3, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.TimeSpentByStage'), 'Seconds', 3, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bb0378fe-e400-868a-f5da-519e040b0362',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.AllocatedMemoryByStage', 'Allocated memory by stage',
        'Memory allocated by each processing stage.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT CASE p."StageId" WHEN 1 THEN 'Parse' WHEN 2 THEN 'Extraction' WHEN 3 THEN 'Gateway' WHEN 4 THEN 'Abstraction' WHEN 5 THEN 'Calculation' WHEN 6 THEN 'Activation' WHEN 7 THEN 'Response' ELSE 'Stage ' || p."StageId" END AS "Stage",
        round(sum(p."TotalAllocatedBytes") / 1048576.0, 1) AS "Megabytes"
FROM "EntityAnalysisModelResponseTimePipelineCounter" p JOIN "EntityAnalysisModel" m ON m."Guid" = p."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE p."CreatedDate" >= w.f AND p."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC$cmd$,
        40, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.AllocatedMemoryByStage'), 'Stage', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.AllocatedMemoryByStage'), 'Megabytes', 3, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4a7d131d-805a-3a7d-326c-b2684c9fa62d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.QueueBalances', 'Queue balances',
        'Archive and activation watcher queue balances each hour.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('hour', q."CreatedDate"), 'MM-DD HH24:00') AS "Hour", max(q."Archive") AS "Archive queue",
        max(q."ActivationWatcher") AS "Activation watcher queue"
FROM "EntityAnalysisModelAsynchronousQueueBalance" q JOIN "EntityAnalysisModel" m ON m."Guid" = q."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE q."CreatedDate" >= w.f AND q."CreatedDate" < w.t GROUP BY date_trunc('hour', q."CreatedDate") ORDER BY date_trunc('hour', q."CreatedDate")$cmd$,
        50, 0, 6, 3, NULL, NULL, 7, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.QueueBalances'), 'Hour', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.QueueBalances'), 'Archive queue', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.QueueBalances'), 'Activation watcher queue', 2, 3, 2, 2,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('2d43aee6-84bb-7699-260b-cb1ad0791e2d',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ImplicitAsynchronousTimeouts', 'Implicit asynchronous timeouts',
        'Invocations that timed out and went asynchronous.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', c."CreatedDate"), 'YYYY-MM-DD') AS "Day", sum(c."ImplicitAsyncTimeout") AS "Timeouts",
        sum(c."ImplicitAsyncInvoke") AS "Invocations that went asynchronous"
FROM "EntityAnalysisModelProcessingCounter" c JOIN "EntityAnalysisModel" m ON m."Guid" = c."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE c."CreatedDate" >= w.f AND c."CreatedDate" < w.t GROUP BY date_trunc('day', c."CreatedDate") ORDER BY date_trunc('day', c."CreatedDate")$cmd$,
        60, 0, 6, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ImplicitAsynchronousTimeouts'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ImplicitAsynchronousTimeouts'), 'Timeouts', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ImplicitAsynchronousTimeouts'),
        'Invocations that went asynchronous', 2, 3, 2, 2, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('142ec6cc-c791-d1b0-d763-491132f9d12e',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ArchiverStageTimings', 'Archiver stage timings',
        'Time spent in each archiver stage by day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', p."CreatedDate"), 'YYYY-MM-DD') AS "Day", CASE p."StageId"
                                                                                          WHEN 1 THEN 'Build JSON'
                                                                                          WHEN 2 THEN 'Case dispatch'
                                                                                          WHEN 3 THEN 'Database write'
                                                                                          WHEN 4 THEN 'Bulk copy'
                                                                                          ELSE 'Stage ' || p."StageId" END AS "Archiver stage",
        round(sum(p."TotalMicroseconds") / 1000000.0, 2) AS "Seconds" FROM "ArchiverStagePerformanceCounter" p JOIN "EntityAnalysisModel" m ON m."Guid" = p."EntityAnalysisModelGuid" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) CROSS JOIN w WHERE p."CreatedDate" >= w.f AND p."CreatedDate" < w.t GROUP BY date_trunc('day', p."CreatedDate"),
        2 ORDER BY date_trunc('day', p."CreatedDate"), 2$cmd$, 70, 0, 6, 3, NULL, NULL, 4, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverStageTimings'), 'Day', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverStageTimings'), 'Archiver stage', 1, 2, 3, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverStageTimings'), 'Seconds', 3, 3, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('aacc28d5-a2c8-0d84-8379-ab397bb2fed2',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings', 'Archiver and case creation warnings',
        'Warnings from the archiver and case creation.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT x.at AS "When", x.source AS "Source", x.detail AS "Detail", x.micros AS "Microseconds" FROM (
    SELECT a."OccurredDate" AS at, 'Archiver' AS source, a."EntityAnalysisModelName" AS detail, a."DurationMicroseconds" AS micros FROM "ArchiverWarning" a JOIN "EntityAnalysisModel" am ON am."Guid" = a."EntityAnalysisModelGuid" AND (am."Deleted" = 0 OR am."Deleted" IS NULL)
    UNION ALL SELECT c."OccurredDate", 'Case creation', coalesce(c."Destination", c."CaseKeyValue"), c."DurationMicroseconds" FROM "CaseCreationWarning" c WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" cm WHERE cm."TenantRegistryId" = c."TenantRegistryId" AND (cm."Deleted" = 0 OR cm."Deleted" IS NULL))
) x CROSS JOIN w WHERE x.at >= w.f AND x.at < w.t ORDER BY x.at DESC LIMIT 500$cmd$, 80, 1, 6, 3, NULL, NULL, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings'), 'Source', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings'), 'Detail', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ArchiverAndCaseCreationWarnings'), 'Microseconds', 2, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bc7e473d-0fe0-4922-2249-b57d3dde8756',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.NodesAndSynchronisation', 'Nodes and synchronisation',
        'Each node with its last heartbeat and last synchronisation.', $cmd$SELECT n."Instance" AS "Node",
        n."HeartbeatDate" AS "Last heartbeat", n."SynchronisedDate" AS "Last synchronised",
        round(extract(epoch FROM ((now() at time zone 'utc') - n."HeartbeatDate")) / 60)::integer AS "Minutes since heartbeat"
FROM "EntityAnalysisModelSynchronisationNodeStatusEntry" n WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = n."TenantRegistryId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)) ORDER BY n."HeartbeatDate" DESC LIMIT 200$cmd$,
        90, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.NodesAndSynchronisation'), 'Node', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.NodesAndSynchronisation'), 'Last heartbeat', 4, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.NodesAndSynchronisation'), 'Last synchronised', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.NodesAndSynchronisation'), 'Minutes since heartbeat', 2, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('efa08285-ada2-4e2e-ac3a-6f24511ef791',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.SynchronisationSchedule', 'Synchronisation schedule',
        'Synchronisations requested and when they are scheduled.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT s."CreatedDate" AS "Requested", s."CreatedUser" AS "By",
        s."ScheduleDate" AS "Scheduled for" FROM "EntityAnalysisModelSynchronisationSchedule" s CROSS JOIN w WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" m WHERE m."TenantRegistryId" = s."TenantRegistryId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL)) AND s."CreatedDate" >= w.f AND s."CreatedDate" < w.t ORDER BY s."CreatedDate" DESC LIMIT 200$cmd$,
        100, 1, 6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.SynchronisationSchedule'), 'Requested', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.SynchronisationSchedule'), 'By', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.SynchronisationSchedule'), 'Scheduled for', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('243547b6-9a36-de63-c3e0-94911a44b6b9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ReprocessingRuns', 'Reprocessing runs',
        'Reprocessing runs with the rows sampled, matched and processed.', $cmd$SELECT r."Name" AS "Reprocessing rule",
        i."CreatedDate" AS "Started", CASE i."StatusId"
                                          WHEN 0 THEN 'Not allocated'
                                          WHEN 1 THEN 'Allocated'
                                          WHEN 2 THEN 'Counting'
                                          WHEN 3 THEN 'Processing'
                                          WHEN 4 THEN 'Completed'
                                          ELSE 'Failed' END AS "Status",
        i."AvailableCount" AS "Available", i."SampledCount" AS "Sampled", i."MatchedCount" AS "Matched",
        i."ProcessedCount" AS "Processed", i."ErrorCount" AS "Errors"
FROM "EntityAnalysisModelReprocessingRuleInstance" i JOIN "EntityAnalysisModelReprocessingRule" r ON r."Id" = i."EntityAnalysisModelReprocessingRuleId" JOIN "EntityAnalysisModel" m ON m."Id" = r."EntityAnalysisModelId" AND (m."Deleted" = 0 OR m."Deleted" IS NULL) WHERE (i."Deleted" = 0 OR i."Deleted" IS NULL) ORDER BY i."CreatedDate" DESC LIMIT 200$cmd$,
        110, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Reprocessing rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Started', 4, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Status', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Available', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Sampled', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Matched', 2, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Processed', 2, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ReprocessingRuns'), 'Errors', 2, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('84bb2e6e-8b9a-512f-8d0f-c0fef06c4898',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.HealthAndPerformance'),
        'Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons',
        'Exports, imports, snapshots and comparisons', 'Exports, imports, snapshots and comparisons that were run.',
        $cmd$SELECT x.at AS "When", x.kind AS "Kind", x.by AS "By", CASE
                                                                        WHEN x.failed = 1 THEN 'Failed'
                                                                        WHEN x.done IS NULL THEN 'Running'
                                                                        ELSE 'Completed' END AS "Outcome" FROM (
    SELECT e."CreatedDate" AS at, 'Export' AS kind, e."CreatedUser" AS by, e."InError" AS failed, e."CompletedDate" AS done FROM "Export" e WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" em WHERE em."TenantRegistryId" = e."TenantRegistryId" AND (em."Deleted" = 0 OR em."Deleted" IS NULL))
    UNION ALL SELECT i."CreatedDate", 'Import', i."CreatedUser", i."InError", i."CompletedDate" FROM "Import" i WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" im WHERE im."TenantRegistryId" = i."TenantRegistryId" AND (im."Deleted" = 0 OR im."Deleted" IS NULL))
    UNION ALL SELECT s."CreatedDate", 'Snapshot', s."CreatedUser", s."InError", s."CompletedDate" FROM "PreservationSnapshot" s WHERE (s."Deleted" = 0 OR s."Deleted" IS NULL) AND EXISTS (SELECT 1 FROM "EntityAnalysisModel" sm WHERE sm."TenantRegistryId" = s."TenantRegistryId" AND (sm."Deleted" = 0 OR sm."Deleted" IS NULL))
    UNION ALL SELECT d."CreatedDate", 'Comparison', d."CreatedUser", d."InError", d."CompletedDate" FROM "PreservationDiff" d WHERE EXISTS (SELECT 1 FROM "EntityAnalysisModel" dm WHERE dm."TenantRegistryId" = d."TenantRegistryId" AND (dm."Deleted" = 0 OR dm."Deleted" IS NULL))
) x ORDER BY x.at DESC LIMIT 500$cmd$, 120, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator',
        0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons'), 'Kind', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons'), 'By', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.HealthAndPerformance.ExportsImportsSnapshotsAndComparisons'), 'Outcome', 1, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('04c59262-7d66-14ca-c691-e9379e42c976', 'Platform.ReportingUsage', 'Platform: Reporting Usage',
        'How the dashboards themselves are used: reports run by day and by user, datasources that fail, the slowest datasources and those never run.',
        1, 12, 120, 120, 23, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('bbc0fb9c-60f2-da9c-c62f-a092a7be9bee',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.From', 'From', 'How many days before today the period starts.', 4, '30', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryParameter" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                     "Description", "DataTypeId", "DefaultValue", "Required",
                                                     "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a59862ec-ffe1-fe54-8c7f-96a83e6ca4ef',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.To', 'To', 'How many days before today the period ends. 0 means today.', 4, '0', 0,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d6c25896-ed8c-91bc-09c4-a90671f4bbc4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.ReportsRunByDay', 'Reports run by day', 'Report runs each day.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT to_char(date_trunc('day', l."CreatedDate"), 'YYYY-MM-DD') AS "Day",
        count(*) AS "Runs" FROM "VisualisationRegistryDatasourceExecutionLog" l JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId" JOIN "VisualisationRegistry" rg ON rg."Id" = d."VisualisationRegistryId" CROSS JOIN w WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY date_trunc('day', l."CreatedDate") ORDER BY date_trunc('day', l."CreatedDate")$cmd$,
        10, 0, 8, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.ReportsRunByDay'), 'Day', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.ReportsRunByDay'), 'Runs', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('0e328cbf-105b-b5b9-8012-5bf9e6957cc4',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.ReportsRunByUser', 'Reports run by user', 'Report runs by each user.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT coalesce(l."CreatedUser", 'Unknown') AS "User",
        count(*) AS "Runs" FROM "VisualisationRegistryDatasourceExecutionLog" l JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId" JOIN "VisualisationRegistry" rg ON rg."Id" = d."VisualisationRegistryId" CROSS JOIN w WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY 1 ORDER BY 2 DESC LIMIT 25$cmd$,
        20, 0, 4, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.ReportsRunByUser'), 'User', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.ReportsRunByUser'), 'Runs', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('cb1342c0-f3e2-a938-5add-8a6b0bed2f35',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.FailuresByDatasource', 'Failures by datasource',
        'Datasources that failed and how often.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT d."Name" AS "Datasource", count(*) AS "Failures" FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId" AND (d."Deleted" = 0 OR d."Deleted" IS NULL) JOIN "VisualisationRegistry" rg ON rg."Id" = d."VisualisationRegistryId" AND (rg."Deleted" = 0 OR rg."Deleted" IS NULL)
WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t AND l."Error" IS NOT NULL AND l."Error" <> '' GROUP BY 1 ORDER BY 2 DESC LIMIT 25$cmd$,
        30, 0, 6, 3, NULL, NULL, 2, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.FailuresByDatasource'), 'Datasource', 1, 1, 1, 1,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.FailuresByDatasource'), 'Failures', 2, 2, 2, 1,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('68a35abf-1b69-f90c-d5be-8a699580f813',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.SlowestDatasources', 'Slowest datasources',
        'Datasources ranked by how long they take to run.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT r."Name" AS "Report", d."Name" AS "Datasource", count(*) AS "Runs",
        round(avg(l."ResponseTime")::numeric, 0) AS "Mean milliseconds",
        max(l."ResponseTime") AS "Slowest milliseconds", round(avg(l."Records")::numeric, 0) AS "Mean rows"
FROM "VisualisationRegistryDatasourceExecutionLog" l CROSS JOIN w JOIN "VisualisationRegistryDatasource" d ON d."Id" = l."VisualisationRegistryDatasourceId" AND (d."Deleted" = 0 OR d."Deleted" IS NULL) JOIN "VisualisationRegistry" rg ON rg."Id" = d."VisualisationRegistryId" AND (rg."Deleted" = 0 OR rg."Deleted" IS NULL) JOIN "VisualisationRegistry" r ON r."Id" = d."VisualisationRegistryId"
WHERE l."CreatedDate" >= w.f AND l."CreatedDate" < w.t GROUP BY r."Name", d."Name" ORDER BY 4 DESC LIMIT 50$cmd$, 40, 1,
        6, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Report', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Datasource', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Runs', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Mean milliseconds', 3, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Slowest milliseconds', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.SlowestDatasources'), 'Mean rows', 3, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('7dd6a1d6-2e00-7d7f-14f0-263a9c3f7b75',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Platform.ReportingUsage'),
        'Platform.ReportingUsage.DatasourcesNeverRunInTheWindow', 'Datasources never run in the window',
        'Datasources that were not run in the period.',
        $cmd$WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
SELECT r."Name" AS "Report", d."Name" AS "Datasource", d."CreatedDate" AS "Created" FROM "VisualisationRegistryDatasource" d JOIN "VisualisationRegistry" r ON r."Id" = d."VisualisationRegistryId" CROSS JOIN w
WHERE (d."Deleted" = 0 OR d."Deleted" IS NULL) AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
  AND NOT EXISTS (SELECT 1 FROM "VisualisationRegistryDatasourceExecutionLog" l WHERE l."VisualisationRegistryDatasourceId" = d."Id" AND l."CreatedDate" >= w.f AND l."CreatedDate" < w.t) ORDER BY 1,
        2 LIMIT 500$cmd$, 50, 1, 12, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.DatasourcesNeverRunInTheWindow'), 'Report', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.DatasourcesNeverRunInTheWindow'), 'Datasource', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Platform.ReportingUsage.DatasourcesNeverRunInTheWindow'), 'Created', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistry" ("Guid", "Key", "Name", "Description", "ContextKindId", "Columns",
                                            "ColumnWidth", "RowHeight", "SortOrder", "CreatedDate", "CreatedUser",
                                            "Deleted")
VALUES ('3ea1176d-b03d-dbd6-3931-a638e98c3fce', 'Case.WorkflowDashboard', 'Case: Workflow Dashboard',
        'The dashboard shown on a single case: the case at a glance, its service levels, where it is on the workflow, what opened it, what happened to it, notes, history of its key, other cases and network signals.',
        2, 12, 120, 110, 24, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('61f29f29-0710-3787-1e82-f509ee2bfbb1',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.CaseAtAGlance', 'Case at a glance',
        'The case with its status, workflow, age, lane, priority, assignee and deadline.', $cmd$SELECT c."Id" AS "Case",
        c."CaseKey" AS "Key", c."CaseKeyValue" AS "Value", coalesce(st."Name", 'Unknown') AS "Status",
        coalesce(wf."Name", 'Unknown') AS "Workflow",
        CASE WHEN c."ClosedStatusId" = 3 THEN 'Closed' ELSE 'Open' END AS "State",
        round(extract(epoch FROM (coalesce(c."ClosedDate", now() at time zone 'utc') - c."CreatedDate")) /
              3600)::integer AS "Age hours", CASE c."RiskLaneId"
                                                 WHEN 1 THEN 'Live money'
                                                 WHEN 2 THEN 'Mandatory'
                                                 WHEN 3 THEN 'Deadline near'
                                                 ELSE 'Standard' END AS "Lane", c."RiskPriority" AS "Priority",
        c."Rating" AS "Rating",
        coalesce(c."LockedUser", 'Unassigned') AS "Assignee", c."RiskNextDeadlineDate" AS "Deadline",
        CASE WHEN c."LegalHold" = 1 THEN 'Yes' ELSE 'No' END AS "Legal hold",
        CASE c."QaSampleStatusId" WHEN 2 THEN 'Sampled' ELSE 'Not sampled' END AS "Quality review",
        CASE c."ClosedReasonId"
            WHEN 1 THEN 'False positive: known activity'
            WHEN 2 THEN 'False positive: rule too broad'
            WHEN 3 THEN 'Duplicate'
            WHEN 4 THEN 'Insufficient evidence'
            WHEN 5 THEN 'Suspicion confirmed and reported'
            WHEN 6 THEN 'Fraud confirmed'
            WHEN 7 THEN 'Customer explained'
            WHEN 8 THEN 'Other'
            ELSE '' END AS "Close reason"
FROM "Case" c
LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL)
WHERE c."Id" = @Id$cmd$, 10, 0, 12, 2, NULL, NULL, 29, $tt$ < div class="grid grid-cols-4 gap-2">
  <template v-for="row in rows">
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Status</div><div class="stat-value text-xl">[@row.Status@]</div><div class="stat-desc"><span class="badge badge-sm [@row.State == 'Closed' ? 'badge-neutral' : 'badge-info'@]">[@row.State@]</span> [@row.Workflow@]</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">[@row.Key@]</div><div class="stat-value text-xl">[@row.Value@]</div><div class="stat-desc">case [@row.Case@]</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Age</div><div class="stat-value text-xl">[@row['Age hours']@] h</div><div class="stat-desc">as at page load</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Assignee</div><div class="stat-value text-xl">[@row.Assignee@]</div><div class="stat-desc">[@row['Quality review']@]</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Risk lane</div><div class="stat-value text-xl">[@row.Lane@]</div><div class="stat-desc">priority [@row.Priority@],
        rating[@row.Rating@] < / div > < / div >
            < div class="stat bg-base-200 rounded-box"><div class="stat-title">Deadline</div><div class="stat-value text-xl">[@row.Deadline | date@]</div><div class="stat-desc">next case deadline</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Legal hold</div><div class="stat-value text-xl">[@row['Legal hold']@]</div><div class="stat-desc">retention</div></div>
    <div class="stat bg-base-200 rounded-box"><div class="stat-title">Outcome</div><div class="stat-value text-xl">[@row['Close reason'] | default('Not closed')@]</div><div class="stat-desc">close reason</div></div>
  </template>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Case', 2, 1, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Key', 1, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Value', 1, 3, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Status', 1, 4, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Workflow', 1, 5, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'State', 1, 6, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Age hours', 2, 7, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Lane', 1, 8, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Priority', 2, 9, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Rating', 5, 10, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Assignee', 1, 11, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Deadline', 4, 12, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Legal hold', 1, 13, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Quality review', 1, 14, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.CaseAtAGlance'), 'Close reason', 1, 15, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('f87f380e-aa68-0482-8873-b93b80da7b10',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow', 'Service levels of the workflow',
        'Each service level of the workflow with time elapsed against target.', $cmd$WITH ev AS (
    SELECT min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" IN (2, 4, 16)) AS fv, min(e."CreatedDate") FILTER (WHERE e."CaseEventTypeId" IN (2, 3, 6, 14)) AS own
    FROM "CaseEvent" e WHERE e."CaseId" = @Id
),
        x AS (
    SELECT c."CreatedDate" AS created, c."ClosedDate" AS closed, wf."FirstViewTargetMinutes" AS t1, wf."OwnershipTargetMinutes" AS t2, wf."ResolutionTargetMinutes" AS t3, ev.fv, ev.own, (now() at time zone 'utc') AS nowt
    FROM "Case" c LEFT JOIN "CaseWorkflow" wf ON wf."Guid" = c."CaseWorkflowGuid" AND (wf."Deleted" = 0 OR wf."Deleted" IS NULL) CROSS JOIN ev WHERE c."Id" = @Id
),
        d AS (
    SELECT 1 AS ord, 'First view' AS label, x.t1 AS target, extract(epoch FROM (coalesce(x.fv, x.nowt) - x.created)) / 60 AS elapsed, CASE WHEN x.fv IS NULL THEN 'Waiting' ELSE 'Done' END AS reached FROM x
    UNION ALL SELECT 2, 'Ownership', x.t2, extract(epoch FROM (coalesce(x.own, x.nowt) - x.created)) / 60, CASE WHEN x.own IS NULL THEN 'Waiting' ELSE 'Done' END FROM x
    UNION ALL SELECT 3, 'Resolution', x.t3, extract(epoch FROM (coalesce(x.closed, x.nowt) - x.created)) / 60, CASE WHEN x.closed IS NULL THEN 'Open' ELSE 'Closed' END FROM x
),
        p AS (SELECT d.*, CASE WHEN d.target IS NULL OR d.target = 0 THEN 0 ELSE least(10, greatest(0, floor(d.elapsed / d.target * 10)::integer)) END AS blocks FROM d)
SELECT p.label AS "Measure", p.reached AS "Reached", round(p.elapsed::numeric, 0) AS "Elapsed minutes",
        p.target AS "Target minutes",
        CASE
            WHEN p.target IS NULL OR p.target = 0 THEN NULL
            ELSE round(100.0 * p.elapsed / p.target) END AS "Consumed %",
        CASE
            WHEN p.target IS NULL OR p.target = 0 THEN 'N'
            WHEN p.elapsed >= p.target THEN 'R'
            WHEN p.elapsed >= p.target * 0.8 THEN 'A'
            ELSE 'G' END AS "Rag",
        substr('██████████', 1, p.blocks) || substr('░░░░░░░░░░', 1, 10 - p.blocks) AS "Bar"
FROM p ORDER BY p.ord$cmd$, 20, 0, 6, 2, NULL, NULL, 29, $tt$ < table class="table table-sm w-full">
            <thead><tr><th>Measure</th><th>Elapsed</th><th>Target</th><th></th><th> Position </th></tr></thead>
            <tbody>
            <tr v- for ="row in rows">
            <td class="font-semibold">[@row.Measure@] <span class="text-xs">[@row.Reached@]</span></td>
            <td class="tabular-nums">[@row['Elapsed minutes'] | number (0)@] min </td>
            <td class="tabular-nums">[@row['Target minutes'] | default ('none')@]</td>
            <td class="font-mono">[@row.Bar@]</td>
            <td><span class="badge badge-sm [@row.Rag == 'R' ? 'badge-error' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'G' ? 'badge-success' : 'badge-neutral'@]">[@row.Rag == 'R' ? 'Breached' : row.Rag == 'A' ? 'At risk' : row.Rag == 'G' ? 'On track' : 'No target'@]</span></td>
            </tr>
            </tbody>
            </ table >$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Measure', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Reached', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Elapsed minutes', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Target minutes', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Consumed %', 3, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Rag', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.ServiceLevelsOfTheWorkflow'), 'Bar', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a76c1fb1-915d-43d2-067c-2577fe8916a9',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow', 'Where the case is on the workflow',
        'The workflow statuses with the current one marked.', $cmd$SELECT s."Name" AS "Status",
        CASE WHEN s."Guid" = c."CaseWorkflowStatusGuid" THEN 1 ELSE 0 END AS "Current",
        CASE s."OutcomeId" WHEN 1 THEN 'Confirmed' WHEN 2 THEN 'Not confirmed' ELSE '' END AS "Outcome",
        s."MaxDwellMinutes" AS "Dwell limit minutes"
FROM "Case" c JOIN "CaseWorkflow" w ON w."Guid" = c."CaseWorkflowGuid" JOIN "CaseWorkflowStatus" s ON s."CaseWorkflowId" = w."Id" AND (s."Deleted" = 0 OR s."Deleted" IS NULL) AND s."Active" = 1
WHERE c."Id" = @Id ORDER BY s."Id"$cmd$, 30, 0, 12, 1, NULL, NULL, 29, $tt$ < div class="flex flex-wrap gap-2 items-center">
  <div v-for="row in rows" class="card bg-base-200 p-2 min-w-0">
    <span class="badge [@row.Current == 1 ? 'badge-primary' : 'badge-outline'@]">[@row.Status@]</span>
    <span class="text-xs">[@row.Outcome@]</span>
    <span class="text-xs">[@row['Dwell limit minutes'] == null ? '' : 'dwell limit ' + row['Dwell limit minutes'] + ' min'@]</span>
  </div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow'), 'Status', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow'), 'Current', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow'), 'Outcome', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhereTheCaseIsOnTheWorkflow'), 'Dwell limit minutes', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('20825233-55b5-8084-5c1d-032166aeecab',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt', 'Time in the status and what escalates it',
        'How long the case has been in its status and what will escalate it.', $cmd$WITH lm AS (SELECT max(e."CreatedDate") AS at FROM "CaseEvent" e WHERE e."CaseId" = @Id AND e."CaseEventTypeId" IN (8, 9, 17))
SELECT st."Name" AS "Status", round(extract(epoch FROM (coalesce(c."ClosedDate", now() at time zone 'utc') -
                                                        coalesce(lm.at, c."CreatedDate"))) /
                                    60)::integer AS "Minutes in status", st."MaxDwellMinutes" AS "Dwell limit",
        CASE st."EscalationTriggerId"
            WHEN 1 THEN 'time in status'
            WHEN 2 THEN 'resolution target breached'
            WHEN 3 THEN 'risk lane at least urgent'
            WHEN 4 THEN 'priority at least the threshold'
            WHEN 5 THEN 'deadline overdue'
            ELSE 'no automatic escalation' END AS "Escalates on",
        st."EscalationThreshold" AS "Threshold", tg."Name" AS "Escalates to",
        CASE
            WHEN st."MaxDwellMinutes" IS NULL THEN 'N'
            WHEN extract(epoch FROM
                         (coalesce(c."ClosedDate", now() at time zone 'utc') - coalesce(lm.at, c."CreatedDate"))) /
                 60 >= st."MaxDwellMinutes" THEN 'R'
            WHEN extract(epoch FROM
                         (coalesce(c."ClosedDate", now() at time zone 'utc') - coalesce(lm.at, c."CreatedDate"))) /
                 60 >= st."MaxDwellMinutes" * 0.8 THEN 'A'
            ELSE 'G' END AS "Rag"
FROM "Case" c CROSS JOIN lm
LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = c."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
LEFT JOIN "CaseWorkflowStatus" tg ON tg."Guid" = st."EscalationTargetCaseWorkflowStatusGuid" AND (tg."Deleted" = 0 OR tg."Deleted" IS NULL)
WHERE c."Id" = @Id$cmd$, 40, 0, 6, 1, NULL, NULL, 29, $tt$ < div v-for="row in rows" class="stats bg-base-200 rounded-box w-full">
  <div class="stat"><div class="stat-title">In [@row.Status@] for</div><div class="stat-value text-xl">[@row['Minutes in status'] | number(0)@] min</div>
    <div class="stat-desc"><span class="badge badge-sm [@row.Rag == 'R' ? 'badge-error' : row.Rag == 'A' ? 'badge-warning' : row.Rag == 'G' ? 'badge-success' : 'badge-neutral'@]">[@row['Dwell limit'] == null ? 'no dwell limit' : 'limit ' + row['Dwell limit'] + ' min'@]</span></div></div>
  <div class="stat"><div class="stat-title">Escalates on</div><div class="stat-value text-base">[@row['Escalates on']@]</div>
    <div class="stat-desc">[@row['Escalates to'] == null ? '' : 'to ' + row['Escalates to']@] [@row.Threshold == null ? '' : '(threshold ' + row.Threshold + ')'@]</div></div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Status', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Minutes in status', 2, 2, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Dwell limit', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Escalates on', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Threshold', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Escalates to', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TimeInTheStatusAndWhatEscalatesIt'), 'Rag', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('847df962-2c73-7ea9-d134-97a7a87b2966',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.QueuePosition', 'Queue position', 'The place of the case in the queue of its status.',
        $cmd$WITH me AS (SELECT c."CaseWorkflowGuid" AS wf, c."CaseWorkflowStatusGuid" AS st, c."RiskPriority" AS pr, c."CreatedDate" AS cd FROM "Case" c WHERE c."Id" = @Id)
SELECT count(*) AS "Open in this status",
        count(*) FILTER (WHERE coalesce(p."RiskPriority", 0) > coalesce(me.pr, 0) OR (coalesce(p."RiskPriority", 0) = coalesce(me.pr, 0) AND p."CreatedDate" < me.cd)) + 1 AS "Position",
        round(extract(epoch FROM ((now() at time zone 'utc') - min(p."CreatedDate"))) /
              3600)::integer AS "Oldest hours", count(*) FILTER (WHERE p."LockedUser" IS NULL) AS "Unassigned"
FROM me JOIN "Case" p ON p."CaseWorkflowGuid" = me.wf AND p."CaseWorkflowStatusGuid" = me.st AND p."ClosedStatusId" IS DISTINCT FROM 3$cmd$,
        50, 0, 6, 1, NULL, NULL, 29, $tt$ < div class="stats bg-base-200 rounded-box w-full" v-for="row in rows">
  <div class="stat"><div class="stat-title">Open in this status</div><div class="stat-value text-xl">[@row['Open in this status']@]</div><div class="stat-desc">[@row.Unassigned@] unassigned</div></div>
  <div class="stat"><div class="stat-title">Position by risk</div><div class="stat-value text-xl">[@row.Position@]</div><div class="stat-desc">oldest waiting [@row['Oldest hours']@] h</div></div>
</div>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.QueuePosition'), 'Open in this status', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.QueuePosition'), 'Position', 2, 2, NULL, NULL, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.QueuePosition'), 'Oldest hours', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.QueuePosition'), 'Unassigned', 2, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('a7288bdf-a27f-5a03-e78e-4ae9588a1976',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.RuleThatOpenedTheCase', 'Rule that opened the case',
        'The rule that opened the case and its approval.', $cmd$SELECT r."Name" AS "Rule",
        r."ResponseElevation" AS "Response elevation", r."Version" AS "Version",
        CASE WHEN r."Shadow" = 1 THEN 'Shadow' WHEN r."Active" = 1 THEN 'Live' ELSE 'Inactive' END AS "State",
        ap."CreatedUser" AS "Approved by", ap."CreatedDate" AS "Approved on", r."ResponseElevationContent" AS "Advice"
FROM "Case" c JOIN "EntityAnalysisModelActivationRule" r ON r."Guid" = c."EntityAnalysisModelActivationRuleGuid"
LEFT JOIN LATERAL (SELECT e."CreatedUser", e."CreatedDate" FROM "EntityApproval" e WHERE e."EntityApprovalKindId" = 16 AND e."EntityId" = r."Id" AND e."StateId" = 1 ORDER BY e."CreatedDate" DESC LIMIT 1) ap ON true
WHERE c."Id" = @Id$cmd$, 60, 0, 6, 2, NULL, NULL, 29, $tt$ < dl class="grid grid-cols-2 gap-x-4 gap-y-1" v-for="row in rows">
  <dt class="text-xs uppercase">Rule</dt><dd class="font-semibold">[@row.Rule@] <span class="badge badge-sm [@row.State == 'Live' ? 'badge-success' : row.State == 'Shadow' ? 'badge-info' : 'badge-neutral'@]">[@row.State@]</span></dd>
  <dt class="text-xs uppercase">Version</dt><dd>[@row.Version@]</dd>
  <dt class="text-xs uppercase">Response elevation</dt><dd>[@row['Response elevation']@]</dd>
  <dt class="text-xs uppercase">Approved</dt><dd>[@row['Approved by'] | default('not approved')@] [@row['Approved on'] | date@]</dd>
  <dt class="text-xs uppercase">Advice</dt><dd>[@row.Advice | default('none')@]</dd>
</dl>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Rule', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Response elevation', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Version', 2, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'State', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Approved by', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Approved on', 4, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.RuleThatOpenedTheCase'), 'Advice', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('4562d333-eab0-b9fc-e03a-517cb28148df',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.TransactionThatOpenedTheCase', 'Transaction that opened the case',
        'The transaction that opened the case with its rules, tags and matches.',
        $cmd$SELECT a."EntryKeyValue" AS "Entry key", a."CreatedDate" AS "Received",
        a."ResponseElevation" AS "Response elevation", pr."Name" AS "Prevailing rule",
        (SELECT string_agg(k, ', ' ORDER BY k)
         FROM jsonb_object_keys(COALESCE(a."Json" - > 'activation', '{}'::jsonb)) AS k) AS "Rules fired",
        (SELECT string_agg(t, ', ' ORDER BY t)
         FROM jsonb_array_elements_text(CASE
                                            WHEN jsonb_typeof(a."Json" - > 'tag') = 'array' THEN a."Json" - > 'tag'
                                            ELSE '[]'::jsonb END) AS t) AS "Tags",
        (SELECT string_agg(j.key || ' (distance ' || j.value || ')', ', ')
         FROM jsonb_each_text(COALESCE(a."Json" - > 'sanction', '{}'::jsonb)) AS j) AS "Sanction matches"
            FROM "Case" c LEFT JOIN "Archive" a ON a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
            LEFT JOIN "EntityAnalysisModelActivationRule" pr ON pr."Id" = a."EntityAnalysisModelActivationRuleId"
            WHERE c."Id" = @Id ORDER BY a."Id" DESC LIMIT 1$cmd$, 70, 0, 6, 2, NULL, NULL, 29, $tt$ < dl class="grid grid-cols-2 gap-x-4 gap-y-1" v-for="row in rows">
  <dt class="text-xs uppercase">Entry key</dt><dd class="font-mono">[@row['Entry key'] | default('none')@]</dd>
  <dt class="text-xs uppercase">Received</dt><dd>[@row.Received | default('none')@]</dd>
  <dt class="text-xs uppercase">Response elevation</dt><dd>[@row['Response elevation'] | default('none')@]</dd>
  <dt class="text-xs uppercase">Prevailing rule</dt><dd>[@row['Prevailing rule'] | default('none')@]</dd>
  <dt class="text-xs uppercase">Rules fired</dt><dd>[@row['Rules fired'] | default('none')@]</dd>
  <dt class="text-xs uppercase">Tags</dt><dd>[@row.Tags | default('none')@]</dd>
  <dt class="text-xs uppercase">Sanctions</dt><dd>[@row['Sanction matches'] | default('no match')@]</dd>
</dl>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Entry key', 1, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Received', 4, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Response elevation', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Prevailing rule', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Rules fired', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Tags', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.TransactionThatOpenedTheCase'), 'Sanction matches', 1, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('da7e4d5c-a90a-2dce-0a80-60bfc1a56b4b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.WhatHappenedToTheCase', 'What happened to the case', 'Every event on the case.',
        $cmd$SELECT e."CreatedDate" AS "When", CASE e."CaseEventTypeId"
                                                   WHEN 1 THEN 'Automatic unlock'
                                                   WHEN 2 THEN 'Skim'
                                                   WHEN 3 THEN 'Automatic lock'
                                                   WHEN 4 THEN 'Full open'
                                                   WHEN 5 THEN 'Closed'
                                                   WHEN 6 THEN 'Manual lock'
                                                   WHEN 7 THEN 'Diary'
                                                   WHEN 8 THEN 'Workflow change'
                                                   WHEN 9 THEN 'Status change'
                                                   WHEN 10 THEN 'Diary date change'
                                                   WHEN 11 THEN 'Rating change'
                                                   WHEN 12 THEN 'Suspend closed'
                                                   WHEN 13 THEN 'Suspend open'
                                                   WHEN 14 THEN 'Allocation'
                                                   WHEN 15 THEN 'Expired case processed'
                                                   WHEN 16 THEN 'Peek'
                                                   WHEN 17 THEN 'Automatic escalation'
                                                   WHEN 18 THEN 'Lock broken'
                                                   WHEN 19 THEN 'Diary cleared'
                                                   WHEN 20 THEN 'Quality sample'
                                                   WHEN 21 THEN 'Checklist shown'
                                                   WHEN 22 THEN 'Checklist hidden'
                                                   WHEN 23 THEN 'Checklist item checked'
                                                   WHEN 24 THEN 'Checklist item unchecked'
                                                   WHEN 25 THEN 'Gate blocked'
                                                   WHEN 26 THEN 'Gate blocked'
                                                   WHEN 27 THEN 'Gate overridden'
                                                   WHEN 28 THEN 'SLA breached'
                                                   WHEN 29 THEN 'Triage recommended'
                                                   WHEN 30 THEN 'Triage accepted'
                                                   WHEN 31 THEN 'Triage overridden'
                                                   WHEN 32 THEN 'Legal hold placed'
                                                   WHEN 33 THEN 'Legal hold lifted'
                                                   WHEN 34 THEN 'Assessment recorded'
                                                   WHEN 35 THEN 'Assessment withdrawn'
                                                   WHEN 36 THEN 'Case linked'
                                                   WHEN 37 THEN 'Case unlinked'
                                                   ELSE 'Other' END AS "Activity",
        coalesce(e."CreatedUser", 'System') AS "By", e."Before" AS "Before", e."After" AS "After"
FROM "CaseEvent" e WHERE e."CaseId" = @Id AND e."CaseEventTypeId" NOT IN (4, 16) ORDER BY e."CreatedDate" DESC LIMIT 30$cmd$,
        80, 0, 6, 4, NULL, NULL, 29, $tt$ < ul class="list">
  <li class="list-row" v-for="row in rows">
    <div class="tabular-nums text-xs whitespace-nowrap">[@row.When | dateTime@]</div>
    <div><span class="font-semibold">[@row.Activity@]</span> <span class="text-xs">[@row.By@]</span></div>
  </li>
</ul>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhatHappenedToTheCase'), 'When', 4, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhatHappenedToTheCase'), 'Activity', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhatHappenedToTheCase'), 'By', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhatHappenedToTheCase'), 'Before', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.WhatHappenedToTheCase'), 'After', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('d14fba64-6cfa-d9c6-4c69-470fb072ba2b',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.Notes', 'Notes', 'The notes written on the case.',
        $cmd$SELECT n."CreatedDate" AS "When", n."CreatedUser" AS "By",
        CASE n."KindId" WHEN 2 THEN 'Narrative' WHEN 4 THEN 'Document' ELSE 'Note' END AS "Kind", n."Note" AS "Note",
        n."IsFinding" AS "Finding"
FROM "CaseNote" n WHERE n."CaseId" = @Id ORDER BY n."CreatedDate" DESC LIMIT 20$cmd$, 90, 0, 6, 2, NULL, NULL, 29,
        $tt$ < ul class="list">
  <li class="list-row" v-for="row in rows">
    <div class="text-xs whitespace-nowrap">[@row.When | dateTime@]<br/>[@row.By@]</div>
    <div><span class="badge badge-sm badge-outline">[@row.Kind@]</span> [@row.Note | truncate(240)@]</div>
  </li>
</ul>$tt$, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Case.WorkflowDashboard.Notes'),
        'When', 4, 1, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Case.WorkflowDashboard.Notes'), 'By',
        1, 2, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Case.WorkflowDashboard.Notes'),
        'Kind', 1, 3, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Case.WorkflowDashboard.Notes'),
        'Note', 1, 4, NULL, NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id" FROM "DefaultVisualisationRegistryDatasource" WHERE "Key" = 'Case.WorkflowDashboard.Notes'),
        'Finding', 5, 5, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('056fb043-042b-27c4-05d2-ea8f6b212440',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.HistoryOfThisKey', 'History of this key',
        'Transactions and alerts of the case''s key by month.', $cmd$WITH k0 AS (SELECT c."CaseKey" AS key, c."CaseKeyValue" AS val FROM "Case" c WHERE c."Id" = @Id)
SELECT to_char(date_trunc('month', a."CreatedDate"), 'YYYY-MM') AS "Month", count(*) AS "Transactions", count(*) FILTER (WHERE a."ActivationRuleCount" > 0) AS "Alerts"
FROM k0 JOIN "ArchiveKey" k ON k."ProcessingTypeId" = 1 AND k."Key" = k0.key AND k."KeyValueString" = k0.val
JOIN "Archive" a ON a."EntityAnalysisModelInstanceEntryGuid" = k."EntityAnalysisModelInstanceEntryGuid"
WHERE a."CreatedDate" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months') GROUP BY date_trunc('month', a."CreatedDate") ORDER BY date_trunc('month', a."CreatedDate")$cmd$,
        100, 0, 6, 3, NULL, NULL, 1, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.HistoryOfThisKey'), 'Month', 1, 1, 1, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.HistoryOfThisKey'), 'Transactions', 2, 2, 2, 1, now() at time zone 'utc',
        'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.HistoryOfThisKey'), 'Alerts', 2, 3, 2, 2, now() at time zone 'utc',
        'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('fb6b2201-dbf2-a0f4-a76a-b3f451d72f32',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.OtherCasesForThisKey', 'Other cases for this key', 'Other cases for the same key.',
        $cmd$SELECT o."Id" AS "Case", coalesce(st."Name", 'Unknown') AS "Status", o."CreatedDate" AS "Opened",
        CASE WHEN o."ClosedStatusId" = 3 THEN o."ClosedDate" END AS "Closed",
        CASE o."ClosedReasonId"
            WHEN 1 THEN 'False positive: known activity'
            WHEN 2 THEN 'False positive: rule too broad'
            WHEN 3 THEN 'Duplicate'
            WHEN 4 THEN 'Insufficient evidence'
            WHEN 5 THEN 'Reported'
            WHEN 6 THEN 'Fraud confirmed'
            WHEN 7 THEN 'Customer explained'
            WHEN 8 THEN 'Other'
            ELSE '' END AS "Outcome"
FROM "Case" c JOIN "Case" o ON o."CaseKey" = c."CaseKey" AND o."CaseKeyValue" = c."CaseKeyValue" AND o."Id" <> c."Id"
LEFT JOIN "CaseWorkflowStatus" st ON st."Guid" = o."CaseWorkflowStatusGuid" AND (st."Deleted" = 0 OR st."Deleted" IS NULL)
WHERE c."Id" = @Id ORDER BY o."CreatedDate" DESC LIMIT 100$cmd$, 120, 1, 8, 3, NULL, NULL, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.OtherCasesForThisKey'), 'Case', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.OtherCasesForThisKey'), 'Status', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.OtherCasesForThisKey'), 'Opened', 4, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.OtherCasesForThisKey'), 'Closed', 4, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.OtherCasesForThisKey'), 'Outcome', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('5d8b34eb-8160-34db-ea3e-9f1eac836c6a',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.NetworkSignalsForThisKey', 'Network signals for this key',
        'Graph signals for the case''s key.', $cmd$SELECT n."Degree" AS "Connections",
        n."ComponentSize" AS "Component size", round(n."PageRank"::numeric, 6) AS "PageRank",
        n."DistanceToConfirmed" AS "Distance to a confirmed case", n."ConfirmedWithin2" AS "Confirmed within 2 hops"
FROM "Case" c JOIN "GraphNode" n ON n."Key" = c."CaseKey" AND n."Value" = c."CaseKeyValue" WHERE c."Id" = @Id ORDER BY n."Id" LIMIT 1$cmd$,
        130, 1, 4, 3, NULL, NULL, NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.NetworkSignalsForThisKey'), 'Connections', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.NetworkSignalsForThisKey'), 'Component size', 2, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.NetworkSignalsForThisKey'), 'PageRank', 3, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.NetworkSignalsForThisKey'), 'Distance to a confirmed case', 5, 4, NULL,
        NULL, now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.NetworkSignalsForThisKey'), 'Confirmed within 2 hops', 2, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasource" ("Guid", "DefaultVisualisationRegistryId", "Key", "Name",
                                                      "Description", "Command", "Priority", "IncludeGrid", "ColumnSpan",
                                                      "RowSpan", "ColumnStart", "RowStart", "DisplayKindId",
                                                      "TemplateText", "CreatedDate", "CreatedUser", "Deleted")
VALUES ('1cf0ad95-e945-102f-6597-14a32ad4ee80',
        (SELECT "Id" FROM "DefaultVisualisationRegistry" WHERE "Key" = 'Case.WorkflowDashboard'),
        'Case.WorkflowDashboard.SuppressionsOnThisCase', 'Suppressions on this case',
        'Suppression requests on the case.', $cmd$SELECT s."Id" AS "Request", CASE s."StateId"
                                                                                  WHEN 1 THEN 'Pending'
                                                                                  WHEN 2 THEN 'Approved'
                                                                                  WHEN 3 THEN 'Rejected'
                                                                                  ELSE 'Retracted' END AS "State",
        s."OverrideKey" AS "Key", s."OverrideKeyValue" AS "Value",
        s."CreatedUser" AS "Requested by", s."DecidedUser" AS "Decided by", s."ExpiryDate" AS "Expires", s."Reason" AS "Reason"
FROM "CaseSuppression" s WHERE s."CaseId" = @Id ORDER BY s."CreatedDate" DESC LIMIT 500$cmd$, 140, 1, 12, 2, NULL, NULL,
        NULL, NULL, now() at time zone 'utc', 'Administrator', 0);

INSERT INTO "DefaultVisualisationRegistryDatasourceSeries" ("DefaultVisualisationRegistryDatasourceId", "Name",
                                                            "DataTypeId", "Ordinal", "RoleId", "RoleOrder",
                                                            "CreatedDate", "CreatedUser", "Deleted")
VALUES ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Request', 2, 1, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'State', 1, 2, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Key', 1, 3, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Value', 1, 4, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Requested by', 1, 5, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Decided by', 1, 6, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Expires', 4, 7, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0),
       ((SELECT "Id"
         FROM "DefaultVisualisationRegistryDatasource"
         WHERE "Key" = 'Case.WorkflowDashboard.SuppressionsOnThisCase'), 'Reason', 1, 8, NULL, NULL,
        now() at time zone 'utc', 'Administrator', 0);

END
$tmpl$;
