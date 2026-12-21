/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Diagnostics;
using System.Globalization;
using Jube.AskJooby.SqlQuery.Models;
using Jube.AskJooby.Tools.SqlQuery.Interfaces;
using Jube.Data.Context;
using Jube.Data.Query.GetPostgresRelationStatisticsByNameQuery;
using Jube.Data.Query.GetPostgresStatementStatisticsByRelationQuery;
using Jube.Data.Query.GetPostgresTableCommentsByNameQuery;
using Jube.Data.Reporting;
using Jube.Data.Reporting.Check;
using Jube.Data.Repository;
using Jube.Schema.Lookup;
using log4net;
using Npgsql;

namespace Jube.Service.DynamicSql
{
    public sealed class AskJoobySqlQueryClient(
        string connectionString,
        DbContext dbContext,
        ILog log,
        string userName,
        Func<int[], bool> hasPermission,
        int? conversationId = null,
        string? reportConnectionString = null,
        bool requireValidation = false,
        double? maximumFullScanCost = null) : ISqlQueryClient
    {
        public static double DefaultMaximumFullScanCost { get; set; } = 10000;

        private readonly string executionConnectionString =
            string.IsNullOrWhiteSpace(reportConnectionString) ? connectionString : reportConnectionString;

        private const string DatabaseRejectedMessage =
            "The database rejected the statement. This means the validator missed something; the error text is never shown, only the SQLSTATE.";

        private const int MaximumReportedFindings = 5;

        private string ValidationScope =>
            conversationId.HasValue ? "conversation:" + conversationId.Value : "user:" + userName;

        private static readonly SqlQueryHistory noHistory = new(false, 0, 0, 0, 0, 0);

        public IReadOnlyList<string> ListQueryableTables()
        {
            return
            [
                .. DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId)
                    .Keys.OrderBy(name => name, StringComparer.Ordinal)
            ];
        }

        public string DescribeSchemaTable(string name)
        {
            return SchemaLookup.Shared.Table(name, AccessNote());
        }

        public string DescribeSchemaRelations(string name)
        {
            return SchemaLookup.Shared.Relations(name, AccessNote());
        }

        public string DescribeSchemaJoinPath(string from, string to)
        {
            return SchemaLookup.Shared.JoinPathText(from, to, AccessNote());
        }

        internal static Func<string, string?> AccessNote(IReadOnlyDictionary<string, string> allowed,
            IReadOnlySet<string> registered, Func<string, IReadOnlyList<int>> permissionsFor)
        {
            return table =>
            {
                if (allowed.ContainsKey(table))
                {
                    return "you may query it with RunSqlQuery";
                }

                return registered.Contains(table)
                    ? "registered for dynamic SQL, but you do not hold the permission it needs " +
                      $"({string.Join(", ", permissionsFor(table))}) or it needs a context you do not have; " +
                      "you cannot query it"
                    : "not offered to dynamic SQL: no access rule is registered for it, so RunSqlQuery cannot read it";
            };
        }

        private Func<string, string?> AccessNote()
        {
            return AccessNote(DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId),
                DynamicSqlTableAccess.RegisteredTables.ToHashSet(StringComparer.OrdinalIgnoreCase),
                DynamicSqlTableAccess.RequiredPermissionsFor);
        }

        public async Task<IReadOnlyDictionary<string, string>> TableCommentsAsync(IReadOnlyList<string> tables,
            CancellationToken token = default)
        {
            var allowedTables = DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId);

            var permitted = tables.Where(allowedTables.ContainsKey).ToList();

            if (permitted.Count == 0)
            {
                return new Dictionary<string, string>();
            }

            var rows = await new GetPostgresTableCommentsByNameQuery(connectionString)
                .ExecuteAsync(permitted, token).ConfigureAwait(false);

            return rows.ToDictionary(row => row.TableName, row => row.Comment);
        }

        public async Task<SqlValidation> ValidateAsync(string sql, CancellationToken token = default)
        {
            try
            {
                var findings = await PreflightAsync(sql, token).ConfigureAwait(false);

                if (findings.Count > 0)
                {
                    return new SqlValidation(false, DescribeFindings(findings), null);
                }

                await ExplainLinesAsync(sql, token).ConfigureAwait(false);

                SqlValidationLedger.Record(ValidationScope, sql);

                return new SqlValidation(true, null, null);
            }
            catch (PostgresException ex)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(PostgresErrorDescriber.IsStatementTimeout(ex)
                            ? $"AskJoobySqlQueryClient: statement timeout after {Postgres.StatementTimeoutSeconds} s while validating, this is not a validator gap user={userName} sqlstate={ex.SqlState}"
                            : $"AskJoobySqlQueryClient: validator gap, the database rejected a statement the checker passed user={userName} sqlstate={ex.SqlState}",
                        ex);
                }

                return new SqlValidation(false, DatabaseRejectedMessage, ex.SqlState);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobySqlQueryClient: SQL validation failed user={userName}", ex);
                }

                return new SqlValidation(false,
                    ex is InvalidOperationException or ArgumentException ? ex.Message : DatabaseRejectedMessage, null);
            }
        }

        public async Task<SqlPlanSummary> ExplainAsync(string sql, CancellationToken token = default)
        {
            await AssertPreflightAsync(sql, token).ConfigureAwait(false);

            return SqlPlanParser.Parse(await ExplainLinesAsync(sql, token).ConfigureAwait(false));
        }

        public async Task<IReadOnlyList<SqlTableStatistic>> TableStatisticsAsync(string sql,
            CancellationToken token = default)
        {
            var relations = PermittedRelations(sql);

            if (relations.Count == 0)
            {
                return [];
            }

            var rows = await new GetPostgresRelationStatisticsByNameQuery(connectionString)
                .ExecuteAsync(relations, token).ConfigureAwait(false);

            return
            [
                .. rows.Select(row => new SqlTableStatistic(row.RelationName, row.EstimatedRows, row.IndexScans,
                    row.SequentialScans))
            ];
        }

        public async Task<SqlQueryHistory> QueryHistoryAsync(string sql, CancellationToken token = default)
        {
            var relations = PermittedRelations(sql);

            if (relations.Count == 0)
            {
                return noHistory;
            }

            var row = await new GetPostgresStatementStatisticsByRelationQuery(connectionString)
                .ExecuteAsync(relations, token).ConfigureAwait(false);

            if (row is null || row.Calls == 0)
            {
                return noHistory;
            }

            var blocks = row.SharedBlocksHit + row.SharedBlocksRead;

            return new SqlQueryHistory(
                true,
                row.Calls,
                row.TotalExecutionMilliseconds / row.Calls,
                row.MaximumExecutionMilliseconds,
                row.Rows / row.Calls,
                blocks <= 0 ? 100 : row.SharedBlocksHit / blocks * 100);
        }

        public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteAsync(string sql,
            CancellationToken token = default)
        {
            var stopwatch = Stopwatch.StartNew();
            string? rewrittenSql = null;

            try
            {
                await AssertPreflightAsync(sql, token).ConfigureAwait(false);

                await AssertNoCostlyFullScanAsync(sql, token).ConfigureAwait(false);

                if (requireValidation && !SqlValidationLedger.Has(ValidationScope, sql))
                {
                    var validation = await ValidateAsync(sql, token).ConfigureAwait(false);

                    if (!validation.IsValid)
                    {
                        throw new InvalidOperationException(validation.SqlState is null
                            ? validation.Error
                            : $"{validation.Error} [{validation.SqlState}]");
                    }
                }

                var allowedTables =
                    DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId);

                rewrittenSql = PostgresSqlValidator.RewriteTableReferences(sql, allowedTables);

                using var postgres = new Postgres(executionConnectionString, log, consumer: "AskJooby");

                var rows = await postgres
                    .ExecuteAlreadyTokenSwitchedAsync(rewrittenSql, token)
                    .ConfigureAwait(false);

                stopwatch.Stop();

                await TryLogAsync(rewrittenSql, true, rows.Count, stopwatch.ElapsedMilliseconds, null, token)
                    .ConfigureAwait(false);

                return
                [
                    .. rows.Select(IReadOnlyDictionary<string, object?> (row) => row.ToDictionary(
                        pair => pair.Key, object? (pair) => pair.Value))
                ];
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();

                if (log.IsInfoEnabled)
                {
                    log.Info(
                        $"AskJoobySqlQueryClient: the caller cancelled the query after {stopwatch.ElapsedMilliseconds} ms user={userName}");
                }

                await TryLogAsync(rewrittenSql ?? sql, false, null, stopwatch.ElapsedMilliseconds,
                        "Cancelled by the caller.", CancellationToken.None)
                    .ConfigureAwait(false);

                throw;
            }
            catch (Exception ex)
            {
                stopwatch.Stop();

                var timedOut = ex is PostgresException && PostgresErrorDescriber.IsStatementTimeout(ex);

                var detail = ex is PostgresException rejected
                    ? $"{DatabaseRejectedMessage} [{rejected.SqlState}]"
                    : ex.Message;

                await TryLogAsync(rewrittenSql ?? sql, false, null, stopwatch.ElapsedMilliseconds,
                        timedOut
                            ? $"Statement timeout after {Postgres.StatementTimeoutSeconds} s. {detail}"
                            : detail, token)
                    .ConfigureAwait(false);

                if (ex is not PostgresException postgresException)
                {
                    throw;
                }

                if (log.IsWarnEnabled)
                {
                    log.Warn(timedOut
                            ? $"AskJoobySqlQueryClient: statement timeout after {Postgres.StatementTimeoutSeconds} s, this is not a validator gap user={userName} sqlstate={postgresException.SqlState}"
                            : $"AskJoobySqlQueryClient: validator gap, the database rejected an executed statement user={userName} sqlstate={postgresException.SqlState}",
                        ex);
                }

                throw new InvalidOperationException(
                    $"{DatabaseRejectedMessage} [{postgresException.SqlState}]");
            }
        }

        private async Task AssertNoCostlyFullScanAsync(string sql, CancellationToken token)
        {
            var limit = maximumFullScanCost ?? DefaultMaximumFullScanCost;

            if (limit <= 0)
            {
                return;
            }

            var plan = SqlPlanParser.Parse(await ExplainLinesAsync(sql, token).ConfigureAwait(false));

            if (plan.TotalCost <= limit || SqlPlanParser.SequentialScanCost(plan.PlanLines) <= limit)
            {
                return;
            }

            throw new InvalidOperationException(string.Create(CultureInfo.InvariantCulture,
                $"The query was not run: it reads every row of {string.Join(", ", plan.SequentialScans)}, at a plan cost of {plan.TotalCost:0} against a limit of {limit:0}. Filter on an indexed column, or add a LIMIT without sorting or grouping, and try again."));
        }

        private Task<IReadOnlyList<SqlFinding>> PreflightAsync(string sql, CancellationToken token)
        {
            var allowedTables =
                DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId);

            return SqlPreflight.CheckAsync(sql, executionConnectionString, allowedTables, null, token);
        }

        private async Task AssertPreflightAsync(string sql, CancellationToken token)
        {
            var findings = await PreflightAsync(sql, token).ConfigureAwait(false);

            if (findings.Count > 0)
            {
                throw new InvalidOperationException(DescribeFindings(findings));
            }
        }

        private static string DescribeFindings(IReadOnlyList<SqlFinding> findings)
        {
            var lines = findings.Take(MaximumReportedFindings).Select(SqlFindingText.RenderEnglish).ToList();

            return findings.Count > MaximumReportedFindings
                ? string.Join(" ", lines) + $" ({findings.Count - MaximumReportedFindings} more finding(s) not shown.)"
                : string.Join(" ", lines);
        }

        private IReadOnlyList<string> PermittedRelations(string sql)
        {
            var allowedTables =
                DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId);

            return [.. PostgresSqlValidator.CollectTableReferences(sql).Where(allowedTables.ContainsKey)];
        }

        private async Task<IReadOnlyList<string>> ExplainLinesAsync(string sql, CancellationToken token)
        {
            var allowedTables =
                DynamicSqlTableAccess.BuildAllowedTables(userName, hasPermission, conversationId);

            using var postgres = new Postgres(executionConnectionString, log, consumer: "AskJoobyExplain");

            return await postgres.ExplainWithTableTokenSwitchAsync(sql, allowedTables, token).ConfigureAwait(false);
        }

        private async Task TryLogAsync(string sqlToLog, bool succeeded, int? rowCount, long durationMs,
            string? errorMessage, CancellationToken token)
        {
            try
            {
                await new DynamicSqlQueryLogRepository(dbContext)
                    .InsertAsync(sqlToLog, conversationId, userName, succeeded, rowCount, durationMs, errorMessage,
                        token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobySqlQueryClient: failed to write query log for user={userName}", ex);
                }
            }
        }
    }
}