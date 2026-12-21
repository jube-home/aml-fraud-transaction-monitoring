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
using Jube.Dto.Repository.Case;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using EngineJsonSerializationHelper = Jube.Engine.Helpers.JsonSerializationHelper;
using JubeDynamicEnvironment = Jube.DynamicEnvironment.DynamicEnvironment;

namespace Jube.Test.Audit.Features.Support
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    internal sealed class CaseHarness(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly EngineJsonSerializationHelper jsonSerializationHelper = new();

        private static readonly JubeDynamicEnvironment dynamicEnvironment = TestDynamicEnvironment.Create(
            new Dictionary<string, string>
            {
                ["ConnectionString"] = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                       ?? Environment.GetEnvironmentVariable("ConnectionString")
                                       ?? "Host=localhost;Port=5432;Database=postgres;Username=postgres;Password=x;",
                ["JUBE_HOOK_ALLOWED_CIDRS"] = "127.0.0.0/8"
            });

        private readonly List<long> createdArchiveIds = [];
        private readonly List<int> createdCaseIds = [];
        private readonly List<int> createdCaseWorkflowIds = [];
        private readonly List<int> createdCaseWorkflowStatusIds = [];
        private readonly List<int> createdModelIds = [];

        public DatabaseFixture Fixture => fx;

        public Task<CaseService> BuildServiceAsync(DbContext dbContext, string userName,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return CaseService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                serviceChangeBus ?? new NullServiceChangeBus(), dynamicEnvironment, jsonSerializationHelper,
                TestLog.NoOp);
        }

        public async Task<int> CreateModelAsync(DbContext dbContext, string createdUser)
        {
            var saved = await new EntityAnalysisModelRepository(dbContext, createdUser).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0
                }).ConfigureAwait(false);

            createdModelIds.Add(saved.Id);

            return saved.Id;
        }

        public async Task<(Guid WorkflowGuid, Guid StatusGuid, int ModelId)> CreateWorkflowWithRoleAsync(
            DbContext dbContext, string userName)
        {
            var modelId = await CreateModelAsync(dbContext, userName).ConfigureAwait(false);
            await RoleOfAsync(dbContext, userName).ConfigureAwait(false);
            var workflowGuid = Guid.NewGuid();

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.CaseWorkflow
            {
                Name = $"{DatabaseFixture.Prefix}Workflow{Guid.NewGuid():N}"[..40],
                Guid = workflowGuid,
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                CreatedUser = userName,
                CreatedDate = DateTime.UtcNow
            }).ConfigureAwait(false);
            createdCaseWorkflowIds.Add(workflowId);

            await GrantWorkflowAsync(dbContext, workflowGuid, userName).ConfigureAwait(false);

            var statusGuid = await AddStatusAsync(dbContext, workflowGuid, userName).ConfigureAwait(false);

            return (workflowGuid, statusGuid, modelId);
        }

        public static Task<Guid> RoleOfAsync(DbContext dbContext, string userName)
        {
            return dbContext.UserRegistry.Where(u => u.Name == userName).Select(u => u.RoleRegistryGuid)
                .FirstAsync();
        }

        public async Task GrantWorkflowAsync(DbContext dbContext, Guid workflowGuid, string userName)
        {
            await dbContext.InsertAsync(new Data.Poco.CaseWorkflowRole
            {
                CaseWorkflowGuid = workflowGuid,
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = await RoleOfAsync(dbContext, userName).ConfigureAwait(false),
                CreatedUser = userName,
                CreatedDate = DateTime.UtcNow,
                Deleted = 0
            }).ConfigureAwait(false);
        }

        public async Task GrantStatusAsync(DbContext dbContext, Guid statusGuid, string userName)
        {
            await dbContext.InsertAsync(new Data.Poco.CaseWorkflowStatusRole
            {
                CaseWorkflowStatusGuid = statusGuid,
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = await RoleOfAsync(dbContext, userName).ConfigureAwait(false),
                CreatedUser = userName,
                CreatedDate = DateTime.UtcNow,
                Deleted = 0
            }).ConfigureAwait(false);
        }

        public async Task<Guid> AddStatusAsync(DbContext dbContext, Guid workflowGuid, string userName,
            byte priority = 1)
        {
            var workflowId = await dbContext.CaseWorkflow.Where(w => w.Guid == workflowGuid).Select(w => w.Id)
                .FirstAsync().ConfigureAwait(false);
            var statusGuid = Guid.NewGuid();

            createdCaseWorkflowStatusIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                new Data.Poco.CaseWorkflowStatus
                {
                    Name = $"{DatabaseFixture.Prefix}Status{Guid.NewGuid():N}"[..40],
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
                }).ConfigureAwait(false));

            await GrantStatusAsync(dbContext, statusGuid, userName).ConfigureAwait(false);

            return statusGuid;
        }

        public async Task CreateArchiveAsync(DbContext dbContext, int modelId, string caseKey, string caseKeyValue,
            DateTime? createdDate = null)
        {
            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt64IdentityAsync(new Data.Poco.Archive
            {
                Json = new JObject { ["payload"] = new JObject { [caseKey] = caseKeyValue } }
                    .ToString(Newtonsoft.Json.Formatting.None),
                EntityAnalysisModelInstanceEntryGuid = guid,
                EntityAnalysisModelId = modelId,
                CreatedDate = createdDate ?? DateTime.UtcNow
            }).ConfigureAwait(false);

            createdArchiveIds.Add(id);
            await ArchiveKeySeed.KeysAsync(dbContext, modelId, guid, new JObject { [caseKey] = caseKeyValue })
                .ConfigureAwait(false);
        }

        public async Task<(long Id, Guid EntryGuid)> CreateArchiveJsonAsync(DbContext dbContext, int modelId,
            JObject payload, string marker, DateTime createdDate)
        {
            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt64IdentityAsync(new Data.Poco.Archive
            {
                Json = new JObject { ["payload"] = payload, ["marker"] = marker }
                    .ToString(Newtonsoft.Json.Formatting.None),
                EntityAnalysisModelInstanceEntryGuid = guid,
                EntityAnalysisModelId = modelId,
                CreatedDate = createdDate
            }).ConfigureAwait(false);

            createdArchiveIds.Add(id);
            await ArchiveKeySeed.KeysAsync(dbContext, modelId, guid, payload).ConfigureAwait(false);

            return (id, guid);
        }

        public async Task<CaseDto> CreateCaseAsync(DbContext dbContext, string userName, Guid workflowGuid,
            Guid statusGuid, int modelId)
        {
            const string caseKey = "account";
            var caseKeyValue = $"acc-{Guid.NewGuid():N}"[..20];
            await CreateArchiveAsync(dbContext, modelId, caseKey, caseKeyValue).ConfigureAwait(false);

            var service = await BuildServiceAsync(dbContext, userName).ConfigureAwait(false);

            var created = (await service.CreateFromCaseKeyValueAsync(new CreateCaseDto
            {
                CaseWorkflowGuid = workflowGuid,
                CaseWorkflowStatusGuid = statusGuid,
                CaseKey = caseKey,
                CaseKeyValue = caseKeyValue
            }).ConfigureAwait(false)).Required();

            createdCaseIds.Add(created.Id);

            return created;
        }

        public static CaseDto Change(CaseDto created, Action<CaseDto> mutate)
        {
            var dto = new CaseDto
            {
                Id = created.Id,
                CaseWorkflowStatusGuid = created.CaseWorkflowStatusGuid,
                ClosedStatusId = created.ClosedStatusId,
                Locked = created.Locked,
                LockedUser = created.LockedUser,
                Diary = created.Diary,
                DiaryDate = created.DiaryDate,
                Rating = created.Rating,
                Payload = "{}"
            };

            mutate(dto);

            return dto;
        }

        public async Task CleanupAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.GetTable<Data.Poco.CaseEvent>()
                .Where(w => w.CaseId != null && createdCaseIds.Contains(w.CaseId.Value)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.CaseWorkflowDispatch>()
                .Where(w => w.CaseId != null && createdCaseIds.Contains(w.CaseId.Value)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.CaseStatusTransition>()
                .Where(w => createdCaseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.Case.Where(w => createdCaseIds.Contains(w.Id)).DeleteAsync();

            await dbContext.GetTable<Data.Poco.CaseWorkflowStatusRole>()
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.CaseWorkflowStatus.Where(s => createdCaseWorkflowStatusIds.Contains(s.Id))
                    .Select(s => s.Guid).Contains(w.CaseWorkflowStatusGuid)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.CaseWorkflowRole>()
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.CaseWorkflow.Where(s => createdCaseWorkflowIds.Contains(s.Id))
                    .Select(s => s.Guid).Contains(w.CaseWorkflowGuid)).DeleteAsync();

            await dbContext.CaseWorkflowStatus.Where(w => createdCaseWorkflowStatusIds.Contains(w.Id)).DeleteAsync();
            await dbContext.CaseWorkflow.Where(w => createdCaseWorkflowIds.Contains(w.Id)).DeleteAsync();
            await ArchiveKeySeed.CleanupAsync(dbContext, createdModelIds, createdArchiveIds);
            await dbContext.Archive.Where(w => createdArchiveIds.Contains(w.Id)).DeleteAsync();

            await dbContext.GetTable<Data.Poco.EntityAnalysisModelVersion>()
                .Where(w => createdModelIds.Contains(w.EntityAnalysisModelId)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => createdModelIds.Contains(w.Id)).DeleteAsync();
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global