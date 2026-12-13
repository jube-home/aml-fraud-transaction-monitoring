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

using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Helpers;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Repository.Erasure;
using Jube.Engine.Erasure;
using Jube.Service.Reactivity;
using Jube.Service.Repository.Erasure;
using Jube.Test.CaseRisk;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using Jube.Test.Service.Repository.Erasure.Models;

namespace Jube.Test.Service.Repository.Erasure
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ErasureProcessResidueTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly DateTime now = DateTime.UtcNow;
        private readonly CaseRiskSeeder seeder = new(fx);
        private readonly List<Guid> entries = [];
        private readonly List<int> models = [];
        private readonly List<int> conversations = [];
        private readonly List<int> cases = [];
        private readonly List<int> definitions = [];
        private readonly string keyName = "ErPr" + Guid.NewGuid().ToString("N")[..8];
        private readonly RecordingErasureEngine engine = new();

        private string Requester => fx.Seed.UserWithPermissionNoApproval;
        private string Approver => fx.Seed.UserWithPermission;

        public Task InitializeAsync()
        {
            ProcessErasureEngineRegistry.Register(engine);

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            ProcessErasureEngineRegistry.Register(null);

            await using var dbContext = fx.GetDbContext();
            var businessKeys = cases.Select(s => s.ToString()).ToList();
            await dbContext.ErasureRequest.Where(w => w.KeyName == keyName).DeleteAsync();
            await dbContext.ProcessInstance.Where(w => businessKeys.Contains(w.BusinessKey)).DeleteAsync();
            await dbContext.ProcessDefinitionVersion.Where(w => definitions.Contains(w.ProcessDefinitionId))
                .DeleteAsync();
            await dbContext.ProcessDefinition.Where(w => definitions.Contains(w.Id)).DeleteAsync();
            await dbContext.ProcessStepLedger.Where(w => w.BusinessKey != null && businessKeys.Contains(w.BusinessKey))
                .DeleteAsync();
            await dbContext.ProcessOutbox.Where(w => businessKeys.Contains(w.BusinessKey)).DeleteAsync();
            await dbContext.ProcessEmission.Where(w => w.BusinessKey != null && businessKeys.Contains(w.BusinessKey))
                .DeleteAsync();
            await dbContext.CaseDecisionRequest.Where(w => cases.Contains(w.CaseId)).DeleteAsync();
            await dbContext.ProcessDecisionLog.Where(w => w.CaseId != null && cases.Contains(w.CaseId.Value))
                .DeleteAsync();
            var runs = await dbContext.AskJoobyRun.Where(w => conversations.Contains(w.AskJoobyConversationId!.Value))
                .Select(s => s.Id).ToListAsync();
            await dbContext.AskJoobyToolCall.Where(w => runs.Contains(w.AskJoobyRunId!.Value)).DeleteAsync();
            await dbContext.AskJoobyMessage.Where(w => conversations.Contains(w.AskJoobyConversationId!.Value))
                .DeleteAsync();
            await dbContext.AskJoobyRun.Where(w => runs.Contains(w.Id)).DeleteAsync();
            await dbContext.AskJoobyMemory.Where(w => conversations.Contains(w.AskJoobyConversationId!.Value))
                .DeleteAsync();
            await dbContext.AskJoobyDataCache.Where(w => conversations.Contains(w.AskJoobyConversationId!.Value))
                .DeleteAsync();
            await dbContext.AskJoobyConversation.Where(w => conversations.Contains(w.Id)).DeleteAsync();
            await dbContext.ArchiveKey.Where(w => entries.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                .DeleteAsync();
            await dbContext.Archive.Where(w => entries.Contains(w.EntityAnalysisModelInstanceEntryGuid)).DeleteAsync();
            await seeder.CleanAsync(dbContext);
            await dbContext.EntityAnalysisModel.Where(w => models.Contains(w.Id)).DeleteAsync();
        }

        private static async Task<int> TenantAsync(DbContext dbContext, string user) =>
            (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user))!.Value;

        private async Task<(Guid Entry, int CaseId)> SubjectCaseAsync(DbContext dbContext, int tenant, string value)
        {
            var model = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"ZzErPr{Guid.NewGuid():N}"[..30],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenant
            });
            models.Add(model);

            var guid = Guid.NewGuid();
            entries.Add(guid);
            await dbContext.InsertAsync(new Data.Poco.Archive
            {
                Json = "{\"payload\":{\"Name\":\"x\"}}",
                EntityAnalysisModelInstanceEntryGuid = guid,
                EntityAnalysisModelId = model,
                CreatedDate = now.AddDays(-10),
                ReferenceDate = now.AddDays(-10)
            });
            await dbContext.InsertAsync(new ArchiveKey
            {
                EntityAnalysisModelInstanceEntryGuid = guid,
                Key = keyName,
                ProcessingTypeId = 1,
                KeyValueString = value
            });

            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            var caseId = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral, 3, json: "{\"s\":1}");
            await dbContext.Case.Where(w => w.Id == caseId)
                .Set(s => s.EntityAnalysisModelInstanceEntryGuid, guid).UpdateAsync();
            cases.Add(caseId);

            return (guid, caseId);
        }

        private async Task<int> ConversationAsync(DbContext dbContext, int tenant)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyConversation
            {
                TenantRegistryId = tenant,
                Guid = Guid.NewGuid(),
                Title = "Review of the subject",
                CreatedDate = now,
                CreatedUser = Requester,
                Deleted = 0
            });
            conversations.Add(id);

            var run = await dbContext.InsertWithInt32IdentityAsync(new AskJoobyRun
            {
                AskJoobyConversationId = id,
                TenantRegistryId = tenant,
                AgentType = "Case",
                Task = "Look at Jane Doe",
                Result = "Jane Doe is risky",
                CreatedDate = now,
                CreatedUser = Requester
            });
            await dbContext.InsertAsync(new AskJoobyToolCall
            {
                AskJoobyRunId = run,
                ToolName = "t",
                Arguments = "{\"name\":\"Jane Doe\"}",
                Result = "{\"hit\":1}",
                CreatedDate = now
            });
            await dbContext.InsertAsync(new AskJoobyMessage
            {
                AskJoobyConversationId = id,
                RoleId = 1,
                Content = "Jane Doe account",
                CreatedDate = now,
                EntryTypeId = 1,
                Detail = "Jane Doe detail"
            });
            await dbContext.InsertAsync(new AskJoobyMemory
            {
                TenantRegistryId = tenant,
                ScopeId = 1,
                CreatedUser = Requester,
                Content = "Jane Doe fact",
                CreatedDate = now,
                AskJoobyConversationId = id
            });
            await new AskJoobyDataCacheRepository(dbContext, tenant, Requester).InsertAsync(
                Guid.NewGuid().ToString("N"), "[]", "[{\"n\":\"Jane\"}]", 1, "l", id, now.AddDays(1));

            return id;
        }

        private async Task<int> VersionAsync(DbContext dbContext, int tenant)
        {
            var definitionKey = "ErPr" + Guid.NewGuid().ToString("N")[..12];
            var definition = await dbContext.InsertWithInt32IdentityAsync(new ProcessDefinition
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenant,
                DefinitionKey = definitionKey,
                KindId = 1,
                Name = "ErasureResidue",
                CreatedDate = now,
                CreatedUser = Requester
            });
            definitions.Add(definition);

            return await dbContext.InsertWithInt32IdentityAsync(new ProcessDefinitionVersion
            {
                ProcessDefinitionId = definition,
                VersionNumber = 1,
                StatusId = 1,
                Content = "<x/>",
                ContentHash = Guid.NewGuid().ToString("N"),
                GuardVersion = 1,
                CreatedDate = now,
                CreatedUser = Requester,
                SubmittedUser = Requester
            });
        }

        private async Task<long> InstanceAsync(DbContext dbContext, int tenant, int caseId, string engineId)
        {
            var version = await VersionAsync(dbContext, tenant);

            return await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenant,
                DefinitionKey = "review",
                DefinitionVersionId = version,
                BusinessKey = caseId.ToString(),
                DedupKey = Guid.NewGuid().ToString("N"),
                EngineInstanceId = engineId,
                StartedUser = "analyst",
                CreatedDate = now,
                StateId = 3,
                EndedNote = "Jane Doe is the subject"
            });
        }

        private static Task LedgerAsync(DbContext dbContext, int tenant, int caseId, string engineId,
            int? conversationId)
        {
            return dbContext.InsertAsync(new ProcessStepLedger
            {
                TenantRegistryId = tenant,
                ExternalTaskId = Guid.NewGuid().ToString("N"),
                Topic = "jube.agent.Case",
                ProcessInstanceId = engineId,
                DefinitionKey = "review",
                BusinessKey = caseId.ToString(),
                StatusId = 2,
                Attempts = 1,
                StartedDate = now,
                Message = "Jane Doe message",
                ResultJson = conversationId is null
                    ? "{\"answer\":\"Jane Doe\"}"
                    : $"{{\"answer\":\"Jane Doe\",\"conversationId\":{conversationId}}}"
            });
        }

        private static Task DecisionLogAsync(DbContext dbContext, int tenant, int caseId)
        {
            return dbContext.InsertAsync(new ProcessDecisionLog
            {
                TenantRegistryId = tenant,
                CaseId = caseId,
                CaseKeyValue = "Jane",
                DecisionKey = "risk_band",
                DefinitionVersion = 1,
                InputsJson = "[{\"name\":\"customer\",\"value\":\"Jane Doe\"}]",
                OutputsJson = "[{\"ruleId\":\"r1\",\"name\":\"band\",\"value\":\"HIGH\"}]",
                MatchedRuleIdsJson = "[\"r1\"]",
                EvaluatedDate = now,
                CreatedDate = now
            });
        }

        private static async Task SidecarsAsync(DbContext dbContext, int tenant, int caseId, string engineId)
        {
            await dbContext.InsertAsync(new ProcessOutbox
            {
                TenantRegistryId = tenant,
                EventKindId = 1,
                BusinessKey = caseId.ToString(),
                VariablesJson = "{\"caseKeyValue\":\"Jane\"}",
                CorrelationId = Guid.NewGuid(),
                CreatedDate = now,
                StatusId = 1,
                NextAttemptDate = now
            });
            await DecisionLogAsync(dbContext, tenant, caseId);
            await dbContext.InsertAsync(new ProcessEmission
            {
                TenantRegistryId = tenant,
                EventKindId = 1,
                BusinessKey = caseId.ToString(),
                StatusId = 1,
                EventJson = "{\"variables\":{\"caseKeyValue\":\"Jane\"}}",
                CreatedDate = now
            });
            await dbContext.InsertAsync(new CaseDecisionRequest
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = tenant,
                CaseId = caseId,
                KindId = 1,
                StateId = 3,
                PayloadJson = "{\"reason\":\"Jane Doe\"}",
                FingerprintJson = "{\"a\":1}",
                Requester = "analyst",
                DecidedUser = "supervisor",
                DecisionReason = "Jane Doe agreed",
                CreatedDate = now
            });
        }

        private async Task<ErasureRequestDto> ApprovedAsync(DbContext dbContext, string value)
        {
            var requested = await (await ErasureService.CreateAsync(dbContext, Requester, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), 0)).RequestAsync(
                new ErasureRequestCreateDto { KeyName = keyName, KeyValue = value, Reason = "DSR-1" });

            return await (await ErasureService.CreateAsync(dbContext, Approver, TestLog.NoOp,
                    localizers, new NullServiceChangeBus(), 0))
                .ApproveAsync(new ErasureDecisionDto { Guid = requested.Guid });
        }

        [Fact]
        public async Task ErasureLeavesNoProcessResidueForTheSubjectAndTouchesNobodyElseAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, Requester);
            var foreignTenant = await TenantAsync(dbContext, fx.Seed.UserTenantB);

            var (_, subjectCase) = await SubjectCaseAsync(dbContext, tenant, "pr-1");
            var (_, otherCase) = await SubjectCaseAsync(dbContext, tenant, "pr-other");
            var conversation = await ConversationAsync(dbContext, tenant);
            var otherConversation = await ConversationAsync(dbContext, tenant);
            var foreignConversation = await ConversationAsync(dbContext, foreignTenant);

            await InstanceAsync(dbContext, tenant, subjectCase, "eng-subject");
            await LedgerAsync(dbContext, tenant, subjectCase, "eng-subject", conversation);
            await SidecarsAsync(dbContext, tenant, subjectCase, "eng-subject");

            await InstanceAsync(dbContext, tenant, otherCase, "eng-other");
            await LedgerAsync(dbContext, tenant, otherCase, "eng-other", otherConversation);
            await SidecarsAsync(dbContext, tenant, otherCase, "eng-other");

            await InstanceAsync(dbContext, foreignTenant, subjectCase, "eng-foreign");
            await LedgerAsync(dbContext, foreignTenant, subjectCase, "eng-foreign", foreignConversation);
            await DecisionLogAsync(dbContext, foreignTenant, subjectCase);

            await ApprovedAsync(dbContext, "pr-1");
            var run = await ErasureExecutor.RunAsync(dbContext, 0, now);
            run.Executed.Should().BeGreaterThanOrEqualTo(1);

            engine.Erased.Should().ContainSingle(c => c.Tenant == tenant && c.Ids.Contains("eng-subject"));
            engine.Erased.SelectMany(s => s.Ids).Should().NotContain(["eng-other", "eng-foreign"]);

            var key = subjectCase.ToString();
            (await dbContext.ProcessInstance.FirstAsync(w => w.TenantRegistryId == tenant && w.BusinessKey == key))
                .EndedNote.Should().BeNull();
            var ledger =
                await dbContext.ProcessStepLedger.FirstAsync(w => w.TenantRegistryId == tenant && w.BusinessKey == key);
            ledger.ResultJson.Should().BeNull();
            ledger.Message.Should().BeNull();
            (await dbContext.ProcessOutbox.FirstAsync(w => w.TenantRegistryId == tenant && w.BusinessKey == key))
                .Should().Match<ProcessOutbox>(m =>
                    m.VariablesJson == null && m.StatusId == 4 && m.ReasonCode == "Erased");
            (await dbContext.ProcessEmission.FirstAsync(w => w.TenantRegistryId == tenant && w.BusinessKey == key))
                .EventJson.Should().NotContain("Jane");
            (await dbContext.ProcessDecisionLog.AnyAsync(w => w.TenantRegistryId == tenant && w.CaseId == subjectCase))
                .Should().BeFalse("the decision log of the subject's case is deleted");
            (await dbContext.ProcessDecisionLog.CountAsync(w => w.TenantRegistryId == tenant && w.CaseId == otherCase))
                .Should().Be(1, "another subject's decision log is untouched");
            (await dbContext.ProcessDecisionLog.CountAsync(w =>
                    w.TenantRegistryId == foreignTenant && w.CaseId == subjectCase))
                .Should().Be(1, "another tenant's decision log is untouched");
            (await dbContext.CaseDecisionRequest.FirstAsync(w => w.CaseId == subjectCase))
                .Should().Match<CaseDecisionRequest>(m => !m.PayloadJson.Contains("Jane") && m.FingerprintJson == null
                    && m.DecisionReason == null);

            (await dbContext.AskJoobyConversation.FirstAsync(w => w.Id == conversation)).Title
                .Should().Be("Review of the subject", "Ask Jooby conversations are retained for regulatory compliance");
            (await dbContext.AskJoobyMessage.Where(w => w.AskJoobyConversationId == conversation).ToListAsync())
                .Should().OnlyContain(m => m.Content == "Jane Doe account" && m.Detail == "Jane Doe detail");
            var runs = await dbContext.AskJoobyRun.Where(w => w.AskJoobyConversationId == conversation).ToListAsync();
            runs.Should().NotBeEmpty().And
                .OnlyContain(m => m.Task == "Look at Jane Doe" && m.Result == "Jane Doe is risky");
            (await dbContext.AskJoobyToolCall.Where(w => runs.Select(r => r.Id).Contains(w.AskJoobyRunId!.Value))
                .ToListAsync()).Should().NotBeEmpty().And.OnlyContain(m => m.Arguments != null && m.Result != null);
            (await dbContext.AskJoobyMemory.AnyAsync(w => w.AskJoobyConversationId == conversation)).Should().BeTrue();
            (await dbContext.AskJoobyDataCache.AnyAsync(w => w.AskJoobyConversationId == conversation)).Should()
                .BeTrue();

            (await dbContext.ProcessInstance.FirstAsync(w =>
                    w.TenantRegistryId == tenant && w.BusinessKey == otherCase.ToString()))
                .EndedNote.Should().NotBeNull();
            (await dbContext.ProcessStepLedger.FirstAsync(w => w.BusinessKey == otherCase.ToString()))
                .ResultJson.Should().NotBeNull();
            (await dbContext.ProcessOutbox.FirstAsync(w => w.BusinessKey == otherCase.ToString()))
                .VariablesJson.Should().NotBeNull();
            (await dbContext.AskJoobyMessage.FirstAsync(w => w.AskJoobyConversationId == otherConversation))
                .Content.Should().NotBeNull();

            (await dbContext.ProcessInstance.FirstAsync(w =>
                    w.TenantRegistryId == foreignTenant && w.BusinessKey == key))
                .EndedNote.Should().NotBeNull();
            (await dbContext.ProcessStepLedger.FirstAsync(w =>
                    w.TenantRegistryId == foreignTenant && w.BusinessKey == key))
                .ResultJson.Should().NotBeNull();
            (await dbContext.AskJoobyMessage.FirstAsync(w => w.AskJoobyConversationId == foreignConversation))
                .Content.Should().NotBeNull();
            (await dbContext.AskJoobyMemory.AnyAsync(w => w.AskJoobyConversationId == foreignConversation)).Should()
                .BeTrue();
        }

        [Fact]
        public async Task AFailureInTheProcessEngineRollsTheWholeErasureBackAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, Requester);
            var (entry, subjectCase) = await SubjectCaseAsync(dbContext, tenant, "pr-fail");
            await InstanceAsync(dbContext, tenant, subjectCase, "eng-fail");
            await LedgerAsync(dbContext, tenant, subjectCase, "eng-fail", null);

            var approved = await ApprovedAsync(dbContext, "pr-fail");
            engine.Failure = new InvalidOperationException("The engine is down.");

            // ReSharper disable once AccessToDisposedClosure
            var attempt = () => ErasureExecutor.RunAsync(dbContext, 0, now);
            await attempt.Should().ThrowAsync<InvalidOperationException>();

            (await dbContext.Archive.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == entry)).Should().BeTrue();
            (await dbContext.ProcessStepLedger.FirstAsync(w => w.BusinessKey == subjectCase.ToString()))
                .ResultJson.Should().NotBeNull();
            (await new ErasureRequestRepository(dbContext, tenant).GetByGuidAsync(approved.Guid)).StateId
                .Should().Be((short)ErasureState.Approved);

            engine.Failure = null;
            (await ErasureExecutor.RunAsync(dbContext, 0, now)).Executed.Should().BeGreaterThanOrEqualTo(1);
            (await dbContext.Archive.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == entry)).Should().BeFalse();
        }

        [Fact]
        public async Task ASubjectWithEngineInstancesIsNotErasedWhenNoEngineIsRegisteredAsync()
        {
            ProcessErasureEngineRegistry.Register(null);

            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, Requester);
            var (entry, subjectCase) = await SubjectCaseAsync(dbContext, tenant, "pr-none");
            await InstanceAsync(dbContext, tenant, subjectCase, "eng-none");
            await ApprovedAsync(dbContext, "pr-none");

            // ReSharper disable once AccessToDisposedClosure
            var attempt = () => ErasureExecutor.RunAsync(dbContext, 0, now);
            await attempt.Should().ThrowAsync<InvalidOperationException>();

            (await dbContext.Archive.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == entry)).Should().BeTrue();
        }

        [Fact]
        public async Task AnErasureThatCannotBePerformedDoesNotStopTheApprovedErasuresBehindItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenant = await TenantAsync(dbContext, Requester);
            var (stuckEntry, stuckCase) = await SubjectCaseAsync(dbContext, tenant, "pr-stuck");
            await InstanceAsync(dbContext, tenant, stuckCase, "eng-stuck");
            var (behindEntry, _) = await SubjectCaseAsync(dbContext, tenant, "pr-behind");

            var stuck = await ApprovedAsync(dbContext, "pr-stuck");
            var behind = await ApprovedAsync(dbContext, "pr-behind");
            engine.Failure = new InvalidOperationException("The engine is down.");

            // ReSharper disable once AccessToDisposedClosure
            var attempt = () => ErasureExecutor.RunAsync(dbContext, 0, now);
            await attempt.Should().ThrowAsync<InvalidOperationException>();

            (await dbContext.Archive.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == behindEntry))
                .Should().BeFalse("the request behind the stuck one still runs");
            (await dbContext.Archive.AnyAsync(w => w.EntityAnalysisModelInstanceEntryGuid == stuckEntry))
                .Should().BeTrue();
            (await new ErasureRequestRepository(dbContext, tenant).GetByGuidAsync(behind.Guid)).StateId
                .Should().Be((short)ErasureState.Executed);
            (await new ErasureRequestRepository(dbContext, tenant).GetByGuidAsync(stuck.Guid)).StateId
                .Should().Be((short)ErasureState.Approved);
        }
    }
}