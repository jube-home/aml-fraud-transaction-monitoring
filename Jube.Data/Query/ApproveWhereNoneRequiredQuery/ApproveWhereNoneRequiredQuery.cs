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

namespace Jube.Data.Query.ApproveWhereNoneRequiredQuery
{
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using EntityApproval;
    using LinqToDB.Data;
    using Repository.Models;

    public class ApproveWhereNoneRequiredQuery(DbContext dbContext)
    {
        public const string SystemMaker = "System";

        public async Task<int> ExecuteAsync(int entityAnalysisModelId, ApprovalRequirements requirements,
            CancellationToken token = default)
        {
            var approved = 0;

            if (IsNoneRequired(requirements, EntityApprovalKind.EntityAnalysisModel))
            {
                approved += await ExecuteSqlAsync(EntityApprovalKind.EntityAnalysisModel, "EntityAnalysisModel",
                    string.Empty, "r", entityAnalysisModelId, token).ConfigureAwait(false);
            }

            foreach (var (table, kind) in EntityApprovalKindTables.ByModelId)
            {
                if (IsNoneRequired(requirements, kind))
                {
                    approved += await ExecuteSqlAsync(kind, table,
                        "join \"EntityAnalysisModel\" m on m.\"Id\" = r.\"EntityAnalysisModelId\"", "m",
                        entityAnalysisModelId, token).ConfigureAwait(false);
                }
            }

            foreach (var (table, kind) in EntityApprovalKindTables.ByModelGuid)
            {
                if (IsNoneRequired(requirements, kind))
                {
                    approved += await ExecuteSqlAsync(kind, table,
                        "join \"EntityAnalysisModel\" m on m.\"Guid\" = r.\"EntityAnalysisModelGuid\" " +
                        "and coalesce(m.\"Deleted\", 0) = 0", "m",
                        entityAnalysisModelId, token).ConfigureAwait(false);
                }
            }

            foreach (var (table, parent) in EntityApprovalKindTables.ByParent)
            {
                if (IsNoneRequired(requirements, parent.Kind))
                {
                    approved += await ExecuteSqlAsync(parent.Kind, table,
                        $"join \"{parent.Parent}\" p on p.\"Id\" = r.\"{parent.ParentId}\" " +
                        "join \"EntityAnalysisModel\" m on m.\"Guid\" = p.\"EntityAnalysisModelGuid\" " +
                        "and coalesce(m.\"Deleted\", 0) = 0", "m",
                        entityAnalysisModelId, token).ConfigureAwait(false);
                }
            }

            return approved;
        }

        private static bool IsNoneRequired(ApprovalRequirements requirements, EntityApprovalKind kind)
        {
            return requirements.For(kind) == ApprovalRequirements.Minimum;
        }

        private Task<int> ExecuteSqlAsync(EntityApprovalKind kind, string table, string joins, string model,
            int entityAnalysisModelId, CancellationToken token)
        {
            return dbContext.ExecuteAsync($"""
                                           insert into "EntityApproval" ("TenantRegistryId","EntityApprovalKindId",
                                               "EntityId","EntityVersion","StateId","CreatedDate","CreatedUser","Guid",
                                               "RequiredApprovals")
                                           select {model}."TenantRegistryId", {(int)kind}, r."Id", coalesce(r."Version",1),
                                               {(int)EntityApprovalState.Approved}, now() at time zone 'utc',
                                               coalesce(case when coalesce(r."Deleted",0) = 1 then r."DeletedUser" end,
                                                   r."CreatedUser", '{SystemMaker}'),
                                               gen_random_uuid(), {ApprovalRequirements.Minimum}
                                           from "{table}" r
                                           {joins}
                                           where {model}."Id" = @modelId
                                             and {model}."TenantRegistryId" is not null
                                             and not exists (
                                                 select 1 from "EntityApproval" a
                                                 where a."EntityApprovalKindId" = {(int)kind}
                                                   and a."EntityId" = r."Id"
                                                   and a."EntityVersion" = coalesce(r."Version",1)
                                                   and a."Deleted" = 0)
                                             and (coalesce(r."Deleted",0) = 0 or exists (
                                                 select 1 from "EntityApproval" a
                                                 where a."EntityApprovalKindId" = {(int)kind}
                                                   and a."EntityId" = r."Id"
                                                   and a."EntityVersion" < coalesce(r."Version",1)
                                                   and a."Deleted" = 0))
                                           on conflict do nothing;
                                           """, token, new DataParameter("modelId", entityAnalysisModelId));
        }
    }
}
