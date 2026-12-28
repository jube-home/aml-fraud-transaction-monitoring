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
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Exceptions;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue.Exceptions;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using EntityAnalysisModel = Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.EntityAnalysisModel;
using PipelineInvoke = Jube.Engine.EntityAnalysisModelInvoke.EntityAnalysisModelInvoke;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Unit")]
    public sealed class PipelineFailureContractAuditTests
    {
        private static readonly Dictionary<string, string> idempotent = new() { ["InvokeIdempotency"] = "True" };

        private static Task<Jube.Engine.EntityAnalysisModelInvoke.Context.Context> InvokeAsync(
            EntityAnalysisModel model, string body = AuditPipelineModel.Body)
        {
            // codeql[cs/local-not-disposed]
            return PipelineInvoke.InvokeAsync(model, new MemoryStream(Encoding.UTF8.GetBytes(body)),
                idempotencyKey: "ZzIdempotencyKey" + body.GetHashCode());
        }

        [RespFact]
        public async Task AStageFailureOnALiveSynchronousInvocationIsLoggedSwallowedAndLeavesTheRequestRetriableAsync()
        {
            var log = new TestLog();
            var evaluations = 0;
            var model = AuditPipelineModel.Create((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            }, log, out _, idempotent);
            model.ConcurrentQueues.PersistToDatabaseAsync = null;
            AuditPipelineModel.Publish(model);

            var failed = await InvokeAsync(model);

            using (new AssertionScope())
            {
                failed.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().BeNullOrEmpty();
                log.Entries.Should()
                    .ContainSingle(e => e.Level == "ERROR" && e.Message.Contains("NullReferenceException"));
            }

            model.ConcurrentQueues.PersistToDatabaseAsync = TestRespMessageQueues.Archive();
            var retried = await InvokeAsync(model);

            using var scope = new AssertionScope();
            evaluations.Should().Be(2);
            retried.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(failed.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid);
            retried.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
        }

        [RespFact]
        public async Task AFutureReferenceDateIsRejectedBeforeAnyStageRunsAndLeavesNothingBehindAsync()
        {
            var evaluations = 0;
            var model = AuditPipelineModel.Create((_, _, _, _, _) =>
            {
                evaluations++;

                return true;
            }, TestLog.NoOp, out var resp, idempotent);
            AuditPipelineModel.Publish(model);
            var future = AuditPipelineModel.Body.Replace("2024-06-15T12:00:00Z", "2999-06-15T12:00:00Z");

            var act = () => InvokeAsync(model, future);

            await act.Should().ThrowAsync<ReferenceDateInFutureException>();
            var again = () => InvokeAsync(model, future);
            await again.Should().ThrowAsync<ReferenceDateInFutureException>();

            using var scope = new AssertionScope();
            evaluations.Should().Be(0);
            (await resp.KeyExistsAsync("ReferenceDate:1")).Should().BeFalse();
        }

        [RespFact]
        public async Task AFailureOfAnInvocationFromTheAsynchronousQueueIsPermanentSoThePoisonMessageIsNotRetriedAsync()
        {
            var model = AuditPipelineModel.Create((_, _, _, _, _) => true, TestLog.NoOp, out _);
            model.ConcurrentQueues.PersistToDatabaseAsync = null;
            AuditPipelineModel.Publish(model);
            var context = PipelineInvoke.RebuildContext(model, new AsyncInvokeMessage
            {
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(),
                TenantRegistryId = 1,
                EntityAnalysisModelGuid = model.Instance.Guid,
                Request = Encoding.UTF8.GetBytes(AuditPipelineModel.Body),
                ReferenceDate = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc),
                CreatedDate = DateTime.UtcNow,
                IsSampled = true
            });

            var act = () => PipelineInvoke.InvokeAsync(context);

            var thrown = await act.Should().ThrowAsync<RespMessageQueuePermanentException>();
            thrown.Which.Reason.Should().Be(RespMessageQueueDeadLetterReason.ProcessingFailed);
        }

        [Fact]
        public Task AFailureDuringAReplayRowIsRethrownToTheReplayRunnerAsync()
        {
            var model = AuditPipelineModel.Create((_, _, _, _, _) => true, TestLog.NoOp, out _);
            model.Services.CacheService = null!;
            AuditPipelineModel.Publish(model);
            var row = new DictionaryNoBoxing<string>();
            row.Add("TxnId", "T-1");
            row.Add("TxnDateTime", new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            row.Add("AccountId", "GRP7-000123");

            var act = () => PipelineInvoke.InvokeAsync(model, row, 7);

            return act.Should().ThrowAsync<NullReferenceException>();
        }

        [RespFact]
        public async Task ACancellationRaisedInsideAStagePropagatesAndFailsTheIdempotencyClaimAsync()
        {
            var cancel = true;
            var model = AuditPipelineModel.Create((_, _, _, _, _) =>
            {
                // ReSharper disable once AccessToModifiedClosure
                if (cancel)
                {
                    throw new OperationCanceledException();
                }

                return true;
            }, TestLog.NoOp, out _, idempotent);
            AuditPipelineModel.Publish(model);

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<OperationCanceledException>();

            cancel = false;
            var retried = await InvokeAsync(model);

            retried.EntityAnalysisModelInstanceEntryPayload.ResponseBody.Should().NotBeNullOrEmpty();
            retried.ActivationClaims.Should().BeEmpty();
        }

        [RespFact]
        public async Task ATransportFailureAfterACaseClaimReleasesTheClaimSoARetryCanCreateTheCaseAsync()
        {
            await using var unreachable = new UnreachableRespMessageQueues();
            var rule = Guid.NewGuid();
            var model = AuditPipelineModel.Create((_, _, _, _, _) => true, TestLog.NoOp, out var resp,
                new Dictionary<string, string> { ["ActivationRuleIdempotency"] = "True" });
            model.Snapshot.ModelActivationRules.Add(new EntityAnalysisModelActivationRule
            {
                Id = 1,
                Guid = rule,
                Name = "Case",
                Visible = true,
                ActivationSample = 1,
                EnableCaseWorkflow = true,
                CaseWorkflowGuid = Guid.NewGuid(),
                CaseWorkflowStatusGuid = Guid.NewGuid(),
                ActivationRuleCompileDelegate = (_, _, _, _, _, _, _, _, _, _, _, _, _, _, _) => true
            });
            model.ConcurrentQueues.PersistToDatabaseAsync =
                unreachable.Queue<Jube.Engine.EntityAnalysisModelInvoke.Models.Payload
                    .EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryPayload>(
                    RespMessageQueueName.Archive);
            AuditPipelineModel.Publish(model);

            var act = () => InvokeAsync(model);

            await act.Should().ThrowAsync<RespMessageQueueException>();
            var members = await resp.SetMembersAsync($"ActivationCaseIdempotency:1:{model.Instance.Guid:N}:{rule:N}");

            members.Should().BeEmpty();
        }
    }
}