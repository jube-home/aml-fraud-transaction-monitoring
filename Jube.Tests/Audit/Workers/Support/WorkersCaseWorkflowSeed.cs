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
using System.Linq;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Test.Audit.Workers.Support
{
    internal sealed class WorkersCaseWorkflowSeed : IAsyncDisposable
    {
        private readonly DatabaseFixture fx;
        private readonly string userName;
        private readonly List<int> modelIds = [];
        private readonly List<int> workflowIds = [];
        private readonly List<int> statusIds = [];
        private readonly List<Guid> workflowGuids = [];

        private WorkersCaseWorkflowSeed(DatabaseFixture fx, string userName, int tenantRegistryId)
        {
            this.fx = fx;
            this.userName = userName;
            TenantRegistryId = tenantRegistryId;
        }

        public int TenantRegistryId { get; }

        public static async Task<WorkersCaseWorkflowSeed> CreateAsync(DatabaseFixture fx)
        {
            await using var dbContext = fx.GetDbContext();
            var user = fx.Seed.UserWithPermission;
            var tenant = (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user))!.Value;

            return new WorkersCaseWorkflowSeed(fx, user, tenant);
        }

        public async Task<WorkersCaseWorkflow> AddWorkflowAsync(params byte[] priorities)
        {
            await using var dbContext = fx.GetDbContext();

            var model = await new EntityAnalysisModelRepository(dbContext, userName).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Wp3Model{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0
                });
            modelIds.Add(model.Id);

            var workflowGuid = Guid.NewGuid();
            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.CaseWorkflow
            {
                Name = $"{DatabaseFixture.Prefix}Wp3Workflow{Guid.NewGuid():N}"[..40],
                Guid = workflowGuid,
                EntityAnalysisModelId = model.Id,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedUser = userName,
                CreatedDate = DateTime.UtcNow
            });
            workflowIds.Add(workflowId);
            workflowGuids.Add(workflowGuid);

            var statuses = new List<Guid>();

            foreach (var priority in priorities)
            {
                var statusGuid = Guid.NewGuid();
                statusIds.Add(await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.CaseWorkflowStatus
                {
                    Name = $"{DatabaseFixture.Prefix}Wp3Status{Guid.NewGuid():N}"[..40],
                    Guid = statusGuid,
                    CaseWorkflowId = workflowId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Priority = priority,
                    EnableNotification = 0,
                    EnableHttpEndpoint = 0,
                    CreatedUser = userName,
                    CreatedDate = DateTime.UtcNow
                }));
                statuses.Add(statusGuid);
            }

            return new WorkersCaseWorkflow(workflowGuid, statuses);
        }

        public CreateCase NewCreateCase(Guid entry, WorkersCaseWorkflow workflow, int statusIndex,
            string caseKeyValue, string json = "{\"a\":1}", string caseKey = "AccountId", bool suspendBypass = false,
            DateTime? suspendBypassDate = null, Guid? activationRuleGuid = null)
        {
            return new CreateCase
            {
                TenantRegistryId = TenantRegistryId,
                EntityAnalysisModelInstanceEntryGuid = entry,
                CaseWorkflowGuid = workflow.Guid,
                CaseWorkflowStatusGuid = workflow.Statuses[statusIndex],
                EntityAnalysisModelActivationRuleGuid = activationRuleGuid,
                CaseKey = caseKey,
                CaseKeyValue = caseKeyValue,
                SuspendBypass = suspendBypass,
                SuspendBypassDate = suspendBypassDate ?? DateTime.UtcNow,
                Json = json
            };
        }

        public async ValueTask DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var cases = dbContext.Case.Where(c => workflowGuids.Contains(c.CaseWorkflowGuid)).Select(c => c.Id);
            var caseIds = await cases.ToListAsync();

            if (caseIds.Count > 0)
            {
                foreach (var table in await ReferencingTablesAsync(dbContext))
                {
                    await dbContext.ExecuteAsync(
                        $"DELETE FROM \"{table.Table}\" WHERE \"{table.Column}\" = ANY(@ids)",
                        new DataParameter("ids", caseIds.ToArray()));
                }
            }

            await dbContext.Case.Where(c => workflowGuids.Contains(c.CaseWorkflowGuid)).DeleteAsync();
            await dbContext.CaseWorkflowStatus.Where(s => statusIds.Contains(s.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => workflowIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(m => modelIds.Contains(m.Id)).DeleteAsync();
        }

        private static async Task<List<(string Table, string Column)>> ReferencingTablesAsync(DbContext dbContext)
        {
            const string sql = "SELECT c.conrelid::regclass::text AS t, a.attname AS col " +
                               "FROM pg_constraint c JOIN pg_attribute a ON a.attrelid = c.conrelid " +
                               "AND a.attnum = c.conkey[1] " +
                               "WHERE c.confrelid = '\"Case\"'::regclass AND c.contype = 'f'";

            var rows = await dbContext.QueryToListAsync<ReferencingColumn>(sql);

            return [.. rows.Select(r => (r.T.Trim('"'), r.Col))];
        }

        private sealed class ReferencingColumn
        {
            public string T { get; set; } = string.Empty;
            public string Col { get; set; } = string.Empty;
        }
    }
}
