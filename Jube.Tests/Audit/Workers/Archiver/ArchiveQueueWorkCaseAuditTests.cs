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
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue.Models;
using Jube.Test.Engine.Archiving;
using Jube.Test.Infrastructure;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Audit.Workers.Archiver
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveQueueWorkCaseAuditTests(QueuedOnlyModelScaffoldFixture fixture)
        : IClassFixture<QueuedOnlyModelScaffoldFixture>
    {
        private static CreateCase NewCase(Guid entry, int tenantRegistryId) => new()
        {
            TenantRegistryId = tenantRegistryId,
            EntityAnalysisModelInstanceEntryGuid = entry,
            CaseWorkflowGuid = Guid.NewGuid(),
            CaseWorkflowStatusGuid = Guid.NewGuid(),
            CaseKey = "AccountId",
            CaseKeyValue = "ZzTestWp3Arch"
        };

        [Fact]
        public async Task AModelThatRaisesCasesButDoesNotArchiveStillQueuesItsCaseWithTheFullJsonAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, 1);
            await using var run = new ArchiveQueueRun(fixture, scaffold, guids);
            var batch = await run.TakeAsync(10);
            var payload = batch.Items.Single();
            payload.GetType().GetProperty(nameof(payload.EnableRdbmsArchive))!.SetValue(payload, false);
            payload.CreateCase = NewCase(guids[0], scaffold.TenantRegistryId);

            await run.Work.ProcessAsync(batch);
            await run.Queue.AckAsync(batch, CancellationToken.None);

            (await Probe.ArchivedAsync(guids)).Should().Be(0);
            var queued = (await TestRespMessageQueues.TakeAllAsync(run.Cases, run.Owner)).Should().ContainSingle()
                .Subject;
            queued.EntityAnalysisModelInstanceEntryGuid.Should().Be(guids[0]);
            queued.Json.Should().Be(Encoding.UTF8.GetString(
                BuildJsonResponses.BuildFullJson(payload, new JsonSerializationHelper().ArchiveJsonSerializer)));
        }

        [Fact]
        public async Task ACommittedTransactionNeverLosesItsCaseWhenTheCaseQueueIsFullAtFirstAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, 1);
            await using var run = new ArchiveQueueRun(fixture, scaffold, guids);
            var batch = await run.TakeAsync(10);
            batch.Items.Single().CreateCase = NewCase(guids[0], scaffold.TenantRegistryId);
            var bounded = TestRespMessageQueues.BoundedQueue<CreateCase>(RespMessageQueueName.Case, 1, run.Owner);
            await bounded.EnqueueAsync(run.Owner, NewCase(Guid.NewGuid(), scaffold.TenantRegistryId),
                CancellationToken.None);
            var log = new TestLog();
            var queueOwner = new EntityAnalysisModelQueueOwner
            {
                Id = scaffold.ModelId, Guid = scaffold.ModelGuid, TenantRegistryId = scaffold.TenantRegistryId
            };
            var work = new ArchiveQueueWork(fixture.Engine.Environment, new JsonSerializationHelper(), bounded,
                new RespMessageQueueDeadLetterWriter(fixture.Engine.Environment, () => [queueOwner], log),
                _ => fixture.Engine.FindActiveModel(scaffold.ModelGuid)!, log, TimeSpan.FromMilliseconds(20));

            var processing = work.ProcessAsync(batch);
            await Probe.EventuallyAsync(
                () => Task.FromResult(log.Entries.Any(e => e.Level == "ERROR" &&
                                                           e.Message.Contains(
                                                               "could not be queued (RespMessageQueueFullException)"))),
                "the full queue is reported");
            var blocker = TestRespMessageQueues.Queue<CreateCase>(RespMessageQueueName.Case, run.Owner);
            await TestRespMessageQueues.TakeAllAsync(blocker, run.Owner);
            await processing;

            (await Probe.ArchivedAsync(guids)).Should().Be(1);
            (await TestRespMessageQueues.TakeAllAsync(blocker, run.Owner)).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should().Be(guids[0]);
        }
    }
}
