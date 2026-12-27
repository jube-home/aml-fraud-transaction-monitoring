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

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using LinqToDB;
using LinqToDB.Data;

namespace Jube.Data.Query.GetModelHoldTransactionsQuery
{
    public class GetModelHoldTransactionsQuery(DbContext dbContext)
    {
        public const int DefaultLimit = 100;

        public Task<List<GetModelHoldTransactionsQueryDto>> ExecuteAsync(int entityAnalysisModelId,
            int tenantRegistryId, int? stateId, DateTime? from, DateTime? to, long? afterId,
            Guid? entityAnalysisModelInstanceEntryGuid = null, bool? overdue = null, string entryKeyValue = null,
            int? rangeId = null, bool? requested = null, string awaitingApprovalBy = null, bool mayApproveOwn = false,
            int approvalsRequired = ApprovalRequirements.Default, int limit = DefaultLimit,
            CancellationToken token = default)
        {
            var parameters = new List<DataParameter>
            {
                new("model", entityAnalysisModelId, DataType.Int32),
                new("tenant", tenantRegistryId, DataType.Int32),
                new("limit", limit, DataType.Int32)
            };

            var conditions = "";

            if (stateId.HasValue)
            {
                conditions += "AND a.\"Json\" @> @state::jsonb ";
                parameters.Add(new DataParameter("state", $"{{\"hold\":{{\"stateId\":{stateId.Value}}}}}"));
            }

            if (rangeId.HasValue)
            {
                conditions += "AND a.\"Json\" @> @range::jsonb ";
                parameters.Add(new DataParameter("range", $"{{\"hold\":{{\"rangeId\":{rangeId.Value}}}}}"));
            }

            if (from is { } fromValue)
            {
                conditions += "AND a.\"ReferenceDate\" >= @from ";
                parameters.Add(new DataParameter("from", fromValue, DataType.DateTime2));
            }

            if (to is { } toValue)
            {
                conditions += "AND a.\"ReferenceDate\" <= @to ";
                parameters.Add(new DataParameter("to", toValue, DataType.DateTime2));
            }

            if (entryKeyValue != null)
            {
                conditions += "AND a.\"EntryKeyValue\" = @key ";
                parameters.Add(new DataParameter("key", entryKeyValue, DataType.NVarChar));
            }

            if (afterId.HasValue)
            {
                conditions += "AND (a.\"ReferenceDate\", a.\"Id\") > (SELECT c.\"ReferenceDate\", c.\"Id\" " +
                              "FROM \"Archive\" c WHERE c.\"Id\" = @after AND c.\"EntityAnalysisModelId\" = @model) ";
                parameters.Add(new DataParameter("after", afterId.Value, DataType.Int64));
            }

            if (entityAnalysisModelInstanceEntryGuid.HasValue)
            {
                conditions += "AND a.\"EntityAnalysisModelInstanceEntryGuid\" = @entry ";
                parameters.Add(new DataParameter("entry", entityAnalysisModelInstanceEntryGuid.Value,
                    DataType.Guid));
            }

            if (awaitingApprovalBy != null)
            {
                const string decision = "FROM \"EntityApproval\" e WHERE e.\"TenantRegistryId\" = @tenant " +
                                        "AND e.\"EntityApprovalKindId\" = @kind AND e.\"EntityId\" = d.\"Id\" " +
                                        "AND e.\"EntityVersion\" = coalesce(d.\"Version\", 1) AND e.\"Deleted\" = 0 ";
                conditions +=
                    "AND EXISTS (SELECT 1 FROM \"EntityAnalysisModelHoldDecision\" d " +
                    "WHERE d.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" " +
                    "AND d.\"EntityAnalysisModelId\" = @model AND d.\"Deleted\" = 0 " +
                    "AND (a.\"Json\"->'hold'->'decision'->>'requestId') IS DISTINCT FROM d.\"Id\"::text " +
                    (mayApproveOwn ? "" : "AND lower(coalesce(d.\"CreatedUser\", '')) <> lower(@approver) ") +
                    "AND NOT EXISTS (SELECT 1 " + decision + "AND (e.\"StateId\" = @rejected " +
                    "OR (e.\"StateId\" = @approved AND lower(e.\"CreatedUser\") = lower(@approver)))) " +
                    "AND (SELECT count(DISTINCT lower(coalesce(e.\"CreatedUser\", ''))) " + decision +
                    "AND e.\"StateId\" = @approved) < @required) " +
                    "AND a.\"Json\" @> '{\"hold\":{\"stateId\":1}}'::jsonb ";
                parameters.Add(new DataParameter("approver", awaitingApprovalBy, DataType.NVarChar));
                parameters.Add(new DataParameter("kind", (int)EntityApprovalKind.EntityAnalysisModelHoldDecision,
                    DataType.Int32));
                parameters.Add(new DataParameter("approved", (int)EntityApprovalState.Approved, DataType.Int32));
                parameters.Add(new DataParameter("rejected", (int)EntityApprovalState.Rejected, DataType.Int32));
                parameters.Add(new DataParameter("required", Math.Max(1, approvalsRequired), DataType.Int32));
            }

            if (requested.HasValue)
            {
                conditions += (requested.Value ? "AND " : "AND NOT ") +
                              "EXISTS (SELECT 1 FROM \"EntityAnalysisModelHoldDecision\" d " +
                              "WHERE d.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\" " +
                              "AND d.\"Deleted\" = 0) ";
            }

            if (overdue.HasValue)
            {
                const string due = "(a.\"Json\"->'hold'->>'dueDate')::timestamp";
                const string isOverdue = "coalesce(a.\"Json\" @> '{\"hold\":{\"stateId\":1}}'::jsonb AND " + due +
                                         " < @now, false)";
                conditions += overdue.Value ? $"AND {isOverdue} " : $"AND NOT {isOverdue} ";
                parameters.Add(new DataParameter("now", DateTime.UtcNow, DataType.DateTime2));
            }

            var sql = "SELECT a.\"Id\", a.\"EntityAnalysisModelInstanceEntryGuid\", a.\"ReferenceDate\", " +
                      "a.\"EntryKeyValue\", a.\"Json\"::text AS \"Json\" " +
                      "FROM \"Archive\" a " +
                      "INNER JOIN \"EntityAnalysisModel\" m ON m.\"Id\" = a.\"EntityAnalysisModelId\" " +
                      "WHERE a.\"EntityAnalysisModelId\" = @model AND m.\"TenantRegistryId\" = @tenant " +
                      "AND a.\"Json\" ? 'hold' " + conditions +
                      "ORDER BY a.\"ReferenceDate\", a.\"Id\" LIMIT @limit";

            return dbContext.QueryToListAsync<GetModelHoldTransactionsQueryDto>(sql, token, [.. parameters]);
        }
    }
}