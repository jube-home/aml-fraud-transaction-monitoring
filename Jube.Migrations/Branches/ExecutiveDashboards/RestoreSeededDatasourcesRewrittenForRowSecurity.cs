/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

namespace Jube.Migrations.Branches.ExecutiveDashboards
{
    using System.Collections.Generic;
    using FluentMigrator;

    [Migration(2026112215000000)]
    public class RestoreSeededDatasourcesRewrittenForRowSecurity : Migration
    {
        public sealed record Restoration(string Registry, string Datasource, string WorkaroundSignature, string Original);

        public static readonly IReadOnlyList<Restoration> Restorations =
        [
            new("Executive: SLA and Bottlenecks", "Response times against targets", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
                        cs AS (
                            SELECT c.""Id"", c.""CreatedDate"", c.""ClosedDate"", (c.""ClosedStatusId"" = 3) AS closed, c.""ClosedReasonId"", c.""ClosedUser"", c.""CaseKeyValue"", c.""LockedUser"",
                                   c.""EntityAnalysisModelActivationRuleGuid"" AS rule_guid, c.""EntityAnalysisModelInstanceEntryGuid"" AS entry_guid, c.""CaseWorkflowStatusGuid"" AS status_guid,
                                   wf.""ResolutionTargetMinutes"" AS resolution_target, wf.""FirstViewTargetMinutes"" AS first_view_target, wf.""OwnershipTargetMinutes"" AS ownership_target,
                                   (c.""ClosedReasonId"" IN (5, 6) OR st.""OutcomeId"" = 1) AS confirmed,
                                   (c.""ClosedReasonId"" IN (1, 2) OR st.""OutcomeId"" = 2) AS fp,
                                   st.""Name"" AS status_name
                            FROM ""Case"" c
                            LEFT JOIN ""CaseWorkflow"" wf ON wf.""Guid"" = c.""CaseWorkflowGuid"" AND (wf.""Deleted"" = 0 OR wf.""Deleted"" IS NULL)
                            LEFT JOIN ""CaseWorkflowStatus"" st ON st.""Guid"" = c.""CaseWorkflowStatusGuid"" AND (st.""Deleted"" = 0 OR st.""Deleted"" IS NULL)
                        ),
                        ev AS (
                            SELECT e.""CaseId"", min(e.""CreatedDate"") FILTER (WHERE e.""CaseEventTypeId"" = 4) AS first_view,
                                   min(e.""CreatedDate"") FILTER (WHERE e.""CaseEventTypeId"" IN (6, 14)) AS owned
                            FROM ""CaseEvent"" e WHERE e.""CaseEventTypeId"" IN (4, 6, 14) GROUP BY e.""CaseId""
                        ),
                        x AS (
                            SELECT extract(epoch FROM (ev.first_view - cs.""CreatedDate"")) / 60 AS fv, extract(epoch FROM (ev.owned - cs.""CreatedDate"")) / 60 AS ow,
                                   CASE WHEN cs.closed THEN extract(epoch FROM (cs.""ClosedDate"" - cs.""CreatedDate"")) / 60 END AS res,
                                   cs.first_view_target, cs.ownership_target, cs.resolution_target
                            FROM cs JOIN ev ON ev.""CaseId"" = cs.""Id"" CROSS JOIN w WHERE cs.""CreatedDate"" >= w.f AND cs.""CreatedDate"" < w.t
                        )
                        SELECT t.label AS ""Measure"", round(t.val::numeric, 0) AS ""Minutes"", round(t.target::numeric, 0) AS ""Target""
                        FROM (
                            SELECT 1 AS o, 'First view, median' AS label, percentile_cont(0.5) WITHIN GROUP (ORDER BY fv) AS val, avg(first_view_target) AS target FROM x
                            UNION ALL SELECT 2, 'First view, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY fv), avg(first_view_target) FROM x
                            UNION ALL SELECT 3, 'Ownership, median', percentile_cont(0.5) WITHIN GROUP (ORDER BY ow), avg(ownership_target) FROM x
                            UNION ALL SELECT 4, 'Ownership, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY ow), avg(ownership_target) FROM x
                            UNION ALL SELECT 5, 'Resolution, median', percentile_cont(0.5) WITHIN GROUP (ORDER BY res), avg(resolution_target) FROM x
                            UNION ALL SELECT 6, 'Resolution, 90th percentile', percentile_cont(0.9) WITHIN GROUP (ORDER BY res), avg(resolution_target) FROM x
                        ) t WHERE t.val IS NOT NULL ORDER BY t.o"),
            new("Executive: SLA and Bottlenecks", "Targets missed by month", null,
@"WITH m AS (SELECT generate_series(date_trunc('month', now() at time zone 'utc') - interval '11 months', date_trunc('month', now() at time zone 'utc'), interval '1 month') AS ms),
                        cs AS (
                            SELECT c.""Id"", c.""CreatedDate"", c.""ClosedDate"", (c.""ClosedStatusId"" = 3) AS closed, c.""ClosedReasonId"", c.""ClosedUser"", c.""CaseKeyValue"", c.""LockedUser"",
                                   c.""EntityAnalysisModelActivationRuleGuid"" AS rule_guid, c.""EntityAnalysisModelInstanceEntryGuid"" AS entry_guid, c.""CaseWorkflowStatusGuid"" AS status_guid,
                                   wf.""ResolutionTargetMinutes"" AS resolution_target, wf.""FirstViewTargetMinutes"" AS first_view_target, wf.""OwnershipTargetMinutes"" AS ownership_target,
                                   (c.""ClosedReasonId"" IN (5, 6) OR st.""OutcomeId"" = 1) AS confirmed,
                                   (c.""ClosedReasonId"" IN (1, 2) OR st.""OutcomeId"" = 2) AS fp,
                                   st.""Name"" AS status_name
                            FROM ""Case"" c
                            LEFT JOIN ""CaseWorkflow"" wf ON wf.""Guid"" = c.""CaseWorkflowGuid"" AND (wf.""Deleted"" = 0 OR wf.""Deleted"" IS NULL)
                            LEFT JOIN ""CaseWorkflowStatus"" st ON st.""Guid"" = c.""CaseWorkflowStatusGuid"" AND (st.""Deleted"" = 0 OR st.""Deleted"" IS NULL)
                        ),
                        ev AS (
                            SELECT e.""CaseId"", min(e.""CreatedDate"") FILTER (WHERE e.""CaseEventTypeId"" = 4) AS first_view,
                                   min(e.""CreatedDate"") FILTER (WHERE e.""CaseEventTypeId"" IN (6, 14)) AS owned
                            FROM ""CaseEvent"" e WHERE e.""CaseEventTypeId"" IN (4, 6, 14) GROUP BY e.""CaseId""
                        ),
                        x AS (
                            SELECT cs.""CreatedDate"", extract(epoch FROM (ev.first_view - cs.""CreatedDate"")) / 60 > cs.first_view_target AS b_fv,
                                   extract(epoch FROM (ev.owned - cs.""CreatedDate"")) / 60 > cs.ownership_target AS b_ow,
                                   CASE WHEN cs.closed THEN extract(epoch FROM (cs.""ClosedDate"" - cs.""CreatedDate"")) / 60 > cs.resolution_target
                                        ELSE extract(epoch FROM ((now() at time zone 'utc') - cs.""CreatedDate"")) / 60 > cs.resolution_target END AS b_res
                            FROM cs LEFT JOIN ev ON ev.""CaseId"" = cs.""Id""
                        )
                        SELECT to_char(m.ms, 'YYYY-MM') AS ""Month"", d.dimension AS ""Target missed"",
                               count(*) FILTER (WHERE (d.dimension = 'First view' AND x.b_fv) OR (d.dimension = 'Ownership' AND x.b_ow) OR (d.dimension = 'Resolution' AND x.b_res)) AS ""Cases""
                        FROM m CROSS JOIN (VALUES ('First view'), ('Ownership'), ('Resolution')) AS d(dimension)
                        JOIN x ON x.""CreatedDate"" >= m.ms AND x.""CreatedDate"" < m.ms + interval '1 month'
                        GROUP BY m.ms, d.dimension ORDER BY m.ms, d.dimension"),
            new("Executive: SLA and Bottlenecks", "Time in each status", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
                        mv AS (
                            SELECT e.""CaseId"", e.""CreatedDate"", e.""Before"",
                                   e.""CreatedDate"" - coalesce(lag(e.""CreatedDate"") OVER (PARTITION BY e.""CaseId"" ORDER BY e.""CreatedDate""), c.""CreatedDate"") AS dwell
                            FROM ""CaseEvent"" e JOIN ""Case"" c ON c.""Id"" = e.""CaseId""
                            WHERE e.""CaseEventTypeId"" IN (9, 17)
                        ),
                        st AS (SELECT s.""Guid""::text AS guid, s.""Name"" FROM ""CaseWorkflowStatus"" s WHERE (s.""Deleted"" = 0 OR s.""Deleted"" IS NULL))
                        SELECT st.""Name"" AS ""Status"",
                               round(min(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS ""Minimum"",
                               round((percentile_cont(0.25) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""First quartile"",
                               round((percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""Median"",
                               round((percentile_cont(0.75) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""Third quartile"",
                               round(max(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS ""Maximum""
                        FROM mv CROSS JOIN w JOIN st ON st.guid = mv.""Before""
                        WHERE mv.""CreatedDate"" >= w.f AND mv.""CreatedDate"" < w.t
                        GROUP BY st.""Name"" ORDER BY st.""Name"""),
            new("Executive: Audit Readiness", "Readiness checks", null,
@"WITH cs AS (
                            SELECT c.""Id"", c.""CreatedDate"", c.""ClosedDate"", (c.""ClosedStatusId"" = 3) AS closed, c.""ClosedReasonId"", c.""ClosedUser"", c.""CaseKeyValue"", c.""LockedUser"",
                                   c.""EntityAnalysisModelActivationRuleGuid"" AS rule_guid, c.""EntityAnalysisModelInstanceEntryGuid"" AS entry_guid, c.""CaseWorkflowStatusGuid"" AS status_guid,
                                   wf.""ResolutionTargetMinutes"" AS resolution_target, wf.""FirstViewTargetMinutes"" AS first_view_target, wf.""OwnershipTargetMinutes"" AS ownership_target,
                                   (c.""ClosedReasonId"" IN (5, 6) OR st.""OutcomeId"" = 1) AS confirmed,
                                   (c.""ClosedReasonId"" IN (1, 2) OR st.""OutcomeId"" = 2) AS fp,
                                   st.""Name"" AS status_name
                            FROM ""Case"" c
                            LEFT JOIN ""CaseWorkflow"" wf ON wf.""Guid"" = c.""CaseWorkflowGuid"" AND (wf.""Deleted"" = 0 OR wf.""Deleted"" IS NULL)
                            LEFT JOIN ""CaseWorkflowStatus"" st ON st.""Guid"" = c.""CaseWorkflowStatusGuid"" AND (st.""Deleted"" = 0 OR st.""Deleted"" IS NULL)
                        ),
                        silent AS (
                            SELECT count(*) AS n FROM ""Archive"" a
                            JOIN ""EntityAnalysisModelActivationRule"" r ON r.""Id"" = a.""EntityAnalysisModelActivationRuleId"" AND r.""EnableCaseWorkflow"" = 1 AND (r.""Deleted"" = 0 OR r.""Deleted"" IS NULL)
                            WHERE a.""ActivationRuleCount"" > 0 AND a.""CreatedDate"" >= (now() at time zone 'utc') - interval '90 days'
                              AND NOT EXISTS (SELECT 1 FROM ""Case"" c WHERE c.""EntityAnalysisModelInstanceEntryGuid"" = a.""EntityAnalysisModelInstanceEntryGuid"")
                        ),
                        noreason AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND cs.""ClosedReasonId"" IS NULL),
                        nonote AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND NOT EXISTS (SELECT 1 FROM ""CaseNote"" n WHERE n.""CaseId"" = cs.""Id"")),
                        auto AS (SELECT count(*) AS n FROM cs WHERE cs.closed AND cs.""ClosedUser"" IN ('Automation', 'System')),
                        pend AS (
                            SELECT count(*) AS n FROM ""EntityAnalysisModelActivationRule"" r
                            WHERE (r.""Deleted"" = 0 OR r.""Deleted"" IS NULL) AND r.""Active"" = 1
                              AND NOT EXISTS (SELECT 1 FROM ""EntityApproval"" e WHERE e.""EntityApprovalKindId"" = 16 AND e.""EntityId"" = r.""Id"" AND e.""EntityVersion"" = r.""Version"" AND e.""StateId"" = 1)
                        ),
                        self AS (
                            SELECT count(*) AS n FROM ""EntityApproval"" e
                            JOIN (SELECT r.""Id"" AS id, r.""Version"" AS version, r.""CreatedUser"" AS maker FROM ""EntityAnalysisModelActivationRule"" r
                                  UNION ALL SELECT v.""EntityAnalysisModelActivationRuleId"", v.""Version"", v.""CreatedUser"" FROM ""EntityAnalysisModelActivationRuleVersion"" v) rv
                              ON e.""EntityApprovalKindId"" = 16 AND rv.id = e.""EntityId"" AND rv.version = e.""EntityVersion"" AND rv.maker = e.""CreatedUser""
                        ),
                        kpi AS (
                            SELECT 1 AS ord, 'Alerts from case-opening rules with no case' AS label, silent.n::numeric AS cur, NULL::numeric AS prior, 'n' AS kind, CASE WHEN silent.n = 0 THEN 'G' ELSE 'R' END AS rag, 'last 90 days; should be zero' AS note FROM silent
                            UNION ALL SELECT 2, 'Closed cases with no close reason', noreason.n::numeric, NULL, 'n', CASE WHEN noreason.n = 0 THEN 'G' WHEN noreason.n > 5 THEN 'R' ELSE 'A' END, 'should be zero' FROM noreason
                            UNION ALL SELECT 3, 'Closed cases with no note', nonote.n::numeric, NULL, 'n', CASE WHEN nonote.n = 0 THEN 'G' WHEN nonote.n > 50 THEN 'R' ELSE 'A' END, 'no rationale recorded' FROM nonote
                            UNION ALL SELECT 4, 'Cases closed by automation', auto.n::numeric, NULL, 'n', CASE WHEN auto.n = 0 THEN 'G' ELSE 'A' END, 'closed without an analyst' FROM auto
                            UNION ALL SELECT 5, 'Live rules without an approval', pend.n::numeric, NULL, 'n', CASE WHEN pend.n = 0 THEN 'G' ELSE 'R' END, 'current version not signed off' FROM pend
                            UNION ALL SELECT 6, 'Rule changes approved by their maker', self.n::numeric, NULL, 'n', CASE WHEN self.n = 0 THEN 'G' ELSE 'R' END, 'separation of duties; should be zero' FROM self
                            UNION ALL SELECT 7, 'Days of transactions archived', extract(epoch FROM (max(a.""CreatedDate"") - min(a.""CreatedDate""))) / 86400, NULL, 'n', 'N', 'oldest to newest' FROM ""Archive"" a
                            UNION ALL SELECT 8, 'Locks broken', count(*)::numeric, NULL, 'n', 'N', 'a supervisor took a case from its holder' FROM ""CaseEvent"" e WHERE e.""CaseEventTypeId"" = 18
                        )
                        SELECT k.ord AS ""Ord"", k.label AS ""Label"",
                               coalesce(CASE k.kind WHEN 'p' THEN to_char(k.cur * 100, 'FM990.0') || '%' WHEN 'd' THEN to_char(k.cur, 'FM990.0') WHEN 'q' THEN to_char(k.cur, 'FM990.000') WHEN 'm' THEN to_char(k.cur, 'FM999,999,990.00') ELSE to_char(k.cur, 'FM999,999,990') END, '—') AS ""Display"",
                               CASE WHEN k.prior IS NULL OR k.prior = 0 THEN '▬' WHEN k.cur > k.prior * 1.005 THEN '▲' WHEN k.cur < k.prior * 0.995 THEN '▼' ELSE '▬' END AS ""Arrow"",
                               CASE WHEN k.prior IS NULL OR k.prior = 0 THEN 'no prior' ELSE to_char(abs(k.cur - k.prior) / k.prior * 100, 'FM999,990') || '% vs prior' END AS ""Change"",
                               k.rag AS ""Rag"", k.note AS ""Note""
                        FROM kpi k ORDER BY k.ord"),
            new("Executive: Audit Readiness", "Alerts and the cases opened from them", null,
@"SELECT coalesce(r.""Name"", 'Unknown') AS ""Rule"", CASE WHEN r.""EnableCaseWorkflow"" = 1 THEN 'Opens cases' ELSE 'Does not open cases' END AS ""Configured"",
                               count(*) AS ""Alerts"", count(c.""Id"") AS ""Alerts with a case"", count(*) - count(c.""Id"") AS ""Alerts without a case"",
                               CASE WHEN r.""EnableCaseWorkflow"" = 1 AND count(*) > count(c.""Id"") THEN 'Investigate' WHEN r.""EnableCaseWorkflow"" = 1 THEN 'Complete' ELSE 'By design' END AS ""Finding""
                        FROM ""Archive"" a
                        JOIN ""EntityAnalysisModelActivationRule"" r ON r.""Id"" = a.""EntityAnalysisModelActivationRuleId""
                        LEFT JOIN ""Case"" c ON c.""EntityAnalysisModelInstanceEntryGuid"" = a.""EntityAnalysisModelInstanceEntryGuid""
                        WHERE a.""ActivationRuleCount"" > 0 AND a.""CreatedDate"" >= (now() at time zone 'utc') - interval '90 days'
                        GROUP BY r.""Name"", r.""EnableCaseWorkflow"" ORDER BY 5 DESC, 1"),
            new("Executive: Audit Readiness", "Cases sampled for quality review by month", "cs.\"QaSampleStatusId\" = 2",
@"WITH cs AS (
                            SELECT c.""Id"", c.""CreatedDate"", c.""ClosedDate"", (c.""ClosedStatusId"" = 3) AS closed, c.""ClosedReasonId"", c.""ClosedUser"", c.""CaseKeyValue"", c.""LockedUser"",
                                   c.""EntityAnalysisModelActivationRuleGuid"" AS rule_guid, c.""EntityAnalysisModelInstanceEntryGuid"" AS entry_guid, c.""CaseWorkflowStatusGuid"" AS status_guid,
                                   wf.""ResolutionTargetMinutes"" AS resolution_target, wf.""FirstViewTargetMinutes"" AS first_view_target, wf.""OwnershipTargetMinutes"" AS ownership_target,
                                   (c.""ClosedReasonId"" IN (5, 6) OR st.""OutcomeId"" = 1) AS confirmed,
                                   (c.""ClosedReasonId"" IN (1, 2) OR st.""OutcomeId"" = 2) AS fp,
                                   st.""Name"" AS status_name
                            FROM ""Case"" c
                            LEFT JOIN ""CaseWorkflow"" wf ON wf.""Guid"" = c.""CaseWorkflowGuid"" AND (wf.""Deleted"" = 0 OR wf.""Deleted"" IS NULL)
                            LEFT JOIN ""CaseWorkflowStatus"" st ON st.""Guid"" = c.""CaseWorkflowStatusGuid"" AND (st.""Deleted"" = 0 OR st.""Deleted"" IS NULL)
                        )
                        SELECT to_char(date_trunc('month', cs.""ClosedDate""), 'YYYY-MM') AS ""Month"", count(*) AS ""Closed"",
                               count(*) FILTER (WHERE EXISTS (SELECT 1 FROM ""Case"" c WHERE c.""Id"" = cs.""Id"" AND c.""QaSampleStatusId"" = 2)) AS ""Sampled for review"",
                               round(100.0 * count(*) FILTER (WHERE EXISTS (SELECT 1 FROM ""Case"" c WHERE c.""Id"" = cs.""Id"" AND c.""QaSampleStatusId"" = 2)) / count(*), 1) AS ""Sampled %""
                        FROM cs WHERE cs.closed AND cs.""ClosedDate"" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months')
                        GROUP BY date_trunc('month', cs.""ClosedDate"") ORDER BY date_trunc('month', cs.""ClosedDate"")"),
            new("Rules: Shadow and Tuning Evidence", "Below the line: just under the threshold", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT k.""KeyValueFloat"" AS ""Value""
                        FROM ""ArchiveKey"" k JOIN ""Archive"" a ON a.""EntityAnalysisModelInstanceEntryGuid"" = k.""EntityAnalysisModelInstanceEntryGuid"" CROSS JOIN w
                        WHERE k.""ProcessingTypeId"" = 1 AND k.""Key"" = @Key AND a.""CreatedDate"" >= w.f AND a.""CreatedDate"" < w.t AND a.""ActivationRuleCount"" = 0
                          AND k.""KeyValueFloat"" >= @Threshold * (1 - @Band_Percent / 100.0) AND k.""KeyValueFloat"" < @Threshold LIMIT 5000"),
            new("Rules: Shadow and Tuning Evidence", "Near misses by day", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w)
                        SELECT to_char(date_trunc('day', a.""CreatedDate""), 'YYYY-MM-DD') AS ""Day"", count(*) AS ""Near misses""
                        FROM ""ArchiveKey"" k JOIN ""Archive"" a ON a.""EntityAnalysisModelInstanceEntryGuid"" = k.""EntityAnalysisModelInstanceEntryGuid"" CROSS JOIN w
                        WHERE k.""ProcessingTypeId"" = 1 AND k.""Key"" = @Key AND a.""CreatedDate"" >= w.f AND a.""CreatedDate"" < w.t AND a.""ActivationRuleCount"" = 0
                          AND k.""KeyValueFloat"" >= @Threshold * (1 - @Band_Percent / 100.0) AND k.""KeyValueFloat"" < @Threshold
                        GROUP BY date_trunc('day', a.""CreatedDate"") ORDER BY date_trunc('day', a.""CreatedDate"")"),
            new("Monitoring: Entities", "Transactions for one entity", null,
@"SELECT a.""CreatedDate"" AS ""When"", a.""Json""->'payload'->>'TxnId' AS ""Transaction"", a.""Json""->'payload'->>'AmountEUR' AS ""Amount"", a.""Json""->'payload'->>'BillingCountry' AS ""Country"",
                               a.""Json""->'payload'->>'ChannelId' AS ""Channel"", a.""ActivationRuleCount"" AS ""Rules fired"", a.""Json""->>'prevailingEntityAnalysisModelActivationRuleName' AS ""Prevailing rule"", a.""ResponseElevation"" AS ""Response elevation""
                        FROM ""Archive"" a JOIN ""ArchiveKey"" k ON k.""EntityAnalysisModelInstanceEntryGuid"" = a.""EntityAnalysisModelInstanceEntryGuid"" AND k.""ProcessingTypeId"" = 1 AND k.""Key"" = 'AccountId' AND k.""KeyValueString"" = @Key_Value
                        ORDER BY a.""CreatedDate"" DESC LIMIT 500"),
            new("Monitoring: Entities", "Alerts for one entity by month", null,
@"SELECT to_char(date_trunc('month', a.""CreatedDate""), 'YYYY-MM') AS ""Month"", count(*) AS ""Alerts""
                        FROM ""Archive"" a JOIN ""ArchiveKey"" k ON k.""EntityAnalysisModelInstanceEntryGuid"" = a.""EntityAnalysisModelInstanceEntryGuid"" AND k.""ProcessingTypeId"" = 1 AND k.""Key"" = 'AccountId' AND k.""KeyValueString"" = @Key_Value
                        WHERE a.""ActivationRuleCount"" > 0 GROUP BY date_trunc('month', a.""CreatedDate"") ORDER BY date_trunc('month', a.""CreatedDate"")"),
            new("Monitoring: Entities", "Entities first seen by day", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
                        first_seen AS (
                            SELECT k.""KeyValueString"" AS entity, min(a.""CreatedDate"") AS first_at
                            FROM ""ArchiveKey"" k JOIN ""Archive"" a ON a.""EntityAnalysisModelInstanceEntryGuid"" = k.""EntityAnalysisModelInstanceEntryGuid""
                            WHERE k.""ProcessingTypeId"" = 1 AND k.""Key"" = 'AccountId' AND a.""CreatedDate"" >= (now() at time zone 'utc') - interval '365 days' GROUP BY 1
                        )
                        SELECT to_char(date_trunc('day', f.first_at), 'YYYY-MM-DD') AS ""Day"", count(*) AS ""New entities"" FROM first_seen f CROSS JOIN w WHERE f.first_at >= w.f AND f.first_at < w.t GROUP BY date_trunc('day', f.first_at) ORDER BY date_trunc('day', f.first_at)"),
            new("Cases: Registers", "Open case register", "FROM cs c WHERE c.\"ClosedStatusId\" <> 3",
@"WITH cs AS (
                            SELECT c.""Id"", c.""CreatedDate"", c.""ClosedDate"", (c.""ClosedStatusId"" = 3) AS closed, c.""ClosedReasonId"", c.""ClosedUser"", c.""CaseKeyValue"", c.""LockedUser"",
                                   c.""EntityAnalysisModelActivationRuleGuid"" AS rule_guid, c.""EntityAnalysisModelInstanceEntryGuid"" AS entry_guid, c.""CaseWorkflowStatusGuid"" AS status_guid,
                                   wf.""ResolutionTargetMinutes"" AS resolution_target, wf.""FirstViewTargetMinutes"" AS first_view_target, wf.""OwnershipTargetMinutes"" AS ownership_target,
                                   (c.""ClosedReasonId"" IN (5, 6) OR st.""OutcomeId"" = 1) AS confirmed,
                                   (c.""ClosedReasonId"" IN (1, 2) OR st.""OutcomeId"" = 2) AS fp,
                                   st.""Name"" AS status_name
                            FROM ""Case"" c
                            LEFT JOIN ""CaseWorkflow"" wf ON wf.""Guid"" = c.""CaseWorkflowGuid"" AND (wf.""Deleted"" = 0 OR wf.""Deleted"" IS NULL)
                            LEFT JOIN ""CaseWorkflowStatus"" st ON st.""Guid"" = c.""CaseWorkflowStatusGuid"" AND (st.""Deleted"" = 0 OR st.""Deleted"" IS NULL)
                        )
                        SELECT c.""Id"" AS ""Case"", c.""CaseKeyValue"" AS ""Key"", coalesce(cs.status_name, 'Unknown') AS ""Status"", c.""CreatedDate"" AS ""Opened"",
                               round(extract(epoch FROM ((now() at time zone 'utc') - c.""CreatedDate"")) / 3600)::integer AS ""Age hours"", coalesce(c.""LockedUser"", 'Unassigned') AS ""Assignee"",
                               CASE c.""RiskLaneId"" WHEN 1 THEN 'Live money' WHEN 2 THEN 'Mandatory' WHEN 3 THEN 'Deadline near' ELSE 'Standard' END AS ""Lane"", c.""RiskPriority"" AS ""Priority"", c.""Rating"" AS ""Rating"",
                               c.""RiskNextDeadlineDate"" AS ""Deadline"", CASE WHEN c.""LegalHold"" = 1 THEN 'Yes' ELSE 'No' END AS ""Legal hold""
                        FROM ""Case"" c JOIN cs ON cs.""Id"" = c.""Id"" WHERE c.""ClosedStatusId"" <> 3 ORDER BY c.""RiskPriority"" DESC NULLS LAST, c.""CreatedDate"" LIMIT 1000"),
            new("Cases: Flow and Handoffs", "Time in each status", null,
@"WITH w AS (SELECT @From::timestamp AS f, @To::timestamp + interval '1 day' AS t),
                        pw AS (SELECT w.f - (w.t - w.f) AS f, w.f AS t FROM w),
                        mv AS (
                            SELECT e.""CaseId"", e.""CreatedDate"", e.""Before"",
                                   e.""CreatedDate"" - coalesce(lag(e.""CreatedDate"") OVER (PARTITION BY e.""CaseId"" ORDER BY e.""CreatedDate""), c.""CreatedDate"") AS dwell
                            FROM ""CaseEvent"" e JOIN ""Case"" c ON c.""Id"" = e.""CaseId"" WHERE e.""CaseEventTypeId"" IN (9, 17)
                        ),
                        st AS (SELECT s.""Guid""::text AS guid, s.""Name"", s.""Priority"" FROM ""CaseWorkflowStatus"" s WHERE (s.""Deleted"" = 0 OR s.""Deleted"" IS NULL))
                        SELECT st.""Name"" AS ""Status"", round(min(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS ""Minimum"", round((percentile_cont(0.25) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""First quartile"",
                               round((percentile_cont(0.5) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""Median"", round((percentile_cont(0.75) WITHIN GROUP (ORDER BY extract(epoch FROM mv.dwell) / 60))::numeric, 0) AS ""Third quartile"",
                               round(max(extract(epoch FROM mv.dwell) / 60)::numeric, 0) AS ""Maximum""
                        FROM mv CROSS JOIN w JOIN st ON st.guid = mv.""Before"" WHERE mv.""CreatedDate"" >= w.f AND mv.""CreatedDate"" < w.t GROUP BY st.""Name"" ORDER BY st.""Name"""),
            new("Case: Workflow Dashboard", "History of this key", null,
@"WITH k0 AS (SELECT c.""CaseKey"" AS key, c.""CaseKeyValue"" AS val FROM ""Case"" c WHERE c.""Id"" = @Id)
                        SELECT to_char(date_trunc('month', a.""CreatedDate""), 'YYYY-MM') AS ""Month"", count(*) AS ""Transactions"", count(*) FILTER (WHERE a.""ActivationRuleCount"" > 0) AS ""Alerts""
                        FROM k0 JOIN ""ArchiveKey"" k ON k.""ProcessingTypeId"" = 1 AND k.""Key"" = k0.key AND k.""KeyValueString"" = k0.val
                        JOIN ""Archive"" a ON a.""EntityAnalysisModelInstanceEntryGuid"" = k.""EntityAnalysisModelInstanceEntryGuid""
                        WHERE a.""CreatedDate"" >= date_trunc('month', (now() at time zone 'utc') - interval '11 months') GROUP BY date_trunc('month', a.""CreatedDate"") ORDER BY date_trunc('month', a.""CreatedDate"")"),
        ];

        public override void Up()
        {
            foreach (var restoration in Restorations)
            {
                Execute.Sql(BuildSql(restoration));
            }
        }

        public override void Down()
        {
        }

        public static string BuildSql(Restoration restoration)
        {
            var workaround = "position('MATERIALIZED' IN d.\"Command\") > 0";

            if (restoration.WorkaroundSignature != null)
            {
                workaround += " OR position(" + Literal(restoration.WorkaroundSignature) + " IN d.\"Command\") > 0";
            }

            return "UPDATE \"VisualisationRegistryDatasource\" d SET \"Command\" = $jube_command$" +
                   restoration.Original + "$jube_command$ FROM \"VisualisationRegistry\" r " +
                   "WHERE r.\"Id\" = d.\"VisualisationRegistryId\" AND r.\"Name\" = " + Literal(restoration.Registry) +
                   " AND d.\"Name\" = " + Literal(restoration.Datasource) +
                   " AND coalesce(d.\"Version\", 1) = 1 AND d.\"UpdatedUser\" IS NULL" +
                   " AND (" + workaround + ")" +
                   " AND d.\"Command\" <> $jube_command$" + restoration.Original + "$jube_command$";
        }

        private static string Literal(string value)
        {
            return "'" + value.Replace("'", "''") + "'";
        }
    }
}
