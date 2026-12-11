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
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Archiving
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveQueueWorkTests(QueuedOnlyModelScaffoldFixture fixture)
        : IClassFixture<QueuedOnlyModelScaffoldFixture>
    {
        [Fact]
        public async Task ABatchIsArchivedInOneTransactionWithBothDatesAndItsCasesAreQueuedAsync()
        {
            await using var run = await RunAsync(3);

            run.Guids.Should().HaveCount(3);
            (await Probe.ArchivedAsync(run.Guids)).Should().Be(0, "nothing consumes the queue yet");

            var batch = await run.TakeAsync(10);
            batch.Items.Should().HaveCount(3);
            await run.Work.ProcessAsync(batch);
            await run.Queue.AckAsync(batch, CancellationToken.None);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(3);
            (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(3);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
            (await Probe.ScalarAsync(
                    "SELECT count(DISTINCT xmin::text) + count(DISTINCT \"BatchedDate\") FROM \"Archive\" " +
                    "WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)", run.Guids.ToArray()))
                .Should().Be(2, "one statement in one transaction writes the batch");
            (await Probe.ScalarAsync(
                    "SELECT count(*) FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value) " +
                    "AND \"CreatedDate\" <= \"BatchedDate\" AND \"CreatedDate\" > (now() at time zone 'utc') - interval '5 minutes'",
                    run.Guids.ToArray())).Should().Be(3);
        }

        [Fact]
        public async Task ABatchRedeliveredAfterItsCommitArchivesNothingTwiceDeadLettersNothingAndQueuesTheCasesAgainAsync()
        {
            await using var run = await RunAsync(3);
            var batch = await run.TakeAsync(10);

            await run.Work.ProcessAsync(batch);
            await run.Work.ProcessAsync(batch);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(3);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
            (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(6);
        }

        [Fact]
        public async Task ABatchWithOneAlreadyArchivedTransactionArchivesTheRestAsync()
        {
            await using var run = await RunAsync(3);
            var first = await run.TakeAsync(1);
            await run.Work.ProcessAsync(first);
            await run.Queue.NackAsync(first, true, CancellationToken.None);

            var all = await run.TakeAsync(10);
            all.Items.Should().HaveCount(3);
            await run.Work.ProcessAsync(all);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(3);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
        }

        [Fact]
        public async Task ABatchHoldingTheSameTransactionTwiceArchivesItOnceAsync()
        {
            await using var run = await RunAsync(1);
            var first = await run.TakeAsync(1);
            await run.Queue.EnqueueAsync(run.Owner, first.Items[0], CancellationToken.None);
            await run.Queue.NackAsync(first, true, CancellationToken.None);

            var both = await run.TakeAsync(10);
            both.Items.Should().HaveCount(2);
            await run.Work.ProcessAsync(both);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(1);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
            (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(1);
        }

        [Fact]
        public async Task ABatchWithAValueTheDatabaseRejectsGoesWholeToTheDeadLetterTableAndLaterBatchesArchiveAsync()
        {
            await using var run = await RunAsync(2);
            var batch = await run.TakeAsync(10);
            batch.Items[0].EntityInstanceEntryId = "rejected\0value";

            foreach (var item in batch.Items)
            {
                await run.Queue.EnqueueAsync(run.Owner, item, CancellationToken.None);
            }

            await run.Queue.AckAsync(batch, CancellationToken.None);
            var poisoned = await run.TakeAsync(10);
            await run.Work.ProcessAsync(poisoned);
            await run.Queue.AckAsync(poisoned, CancellationToken.None);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(0);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(2);
            (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);

            var later = await Probe.InvokeAsync(fixture, run.Scaffold, 2);
            var next = await run.TakeAsync(10);
            await run.Work.ProcessAsync(next);

            (await Probe.ArchivedAsync(later)).Should().Be(2);
        }

        [Fact]
        public async Task ATransientFailureBetweenTheTwoCopiesCommitsNothingAndTheRetryArchivesAllAsync()
        {
            await using var run = await RunAsync(2);
            var batch = await run.TakeAsync(10);
            var name = $"transient_{Guid.NewGuid():N}";

            await Probe.ExecuteAsync(
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                "$$ BEGIN RAISE EXCEPTION 'transient' USING ERRCODE = '40001'; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"ArchiveKey\" FOR EACH ROW " +
                $"WHEN (NEW.\"EntityAnalysisModelInstanceEntryGuid\" = '{run.Guids[1]}') EXECUTE FUNCTION \"{name}\"()");

            try
            {
                var work = run.Work;
                var failing = async () => await work.ProcessAsync(batch);
                await failing.Should().ThrowAsync<Exception>();

                (await Probe.ArchivedAsync(run.Guids)).Should().Be(0, "the Archive copy rolls back with the keys");
                (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
                (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);
            }
            finally
            {
                await Probe.ExecuteAsync($"DROP TRIGGER \"{name}\" ON \"ArchiveKey\"; DROP FUNCTION \"{name}\"()");
            }

            await run.Work.ProcessAsync(batch);

            (await Probe.ArchivedAsync(run.Guids)).Should().Be(2);
        }

        [Fact]
        public async Task AHostKilledBetweenTheCommitAndTheAcknowledgementLeavesEveryTransactionArchivedExactlyOnceAsync()
        {
            await using var run = await RunAsync(3);
            var killed = TestRespMessageQueueHost.Create();

            try
            {
                using var connection = new RespMessageQueueConnection(killed.CacheService.ConnectionHolder,
                    new RespMessageQueueOptions
                    {
                        SerializerOptions = RespMessageQueueResolver.Options(true),
                        MaximumLength = 1000,
                        HeartbeatInterval = TimeSpan.FromHours(1),
                        HeartbeatExpiry = TimeSpan.FromSeconds(1),
                        SweepInterval = TimeSpan.FromHours(1)
                    }, TestLog.NoOp);

                var owner = run.Owner;
                var queue = new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(
                    RespMessageQueueName.Archive, connection, () => [owner]);

                var taken = await queue.TryDequeueAsync(owner, 10, CancellationToken.None);
                taken.Items.Should().HaveCount(3);
                await run.Work.ProcessAsync(taken);
                (await Probe.ArchivedAsync(run.Guids)).Should().Be(3);

                await Task.Delay(TimeSpan.FromSeconds(3));
                await run.Connection.SweepAsync();

                var redelivered = await run.TakeAsync(10);
                redelivered.Items.Should().HaveCount(3, "the sweep returns what the dead host had not acknowledged");
                await run.Work.ProcessAsync(redelivered);
                await run.Queue.AckAsync(redelivered, CancellationToken.None);

                (await Probe.ArchivedAsync(run.Guids)).Should().Be(3);
                (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
            }
            finally
            {
                await killed.DisposeAsync();
            }
        }

        [Fact]
        public async Task ASecondHostDrainsWhatTheFirstQueuedIncludingADeactivatedAndADeletedModelAsync()
        {
            var live = await fixture.CreateIsolatedAsync();
            var deactivated = await fixture.CreateIsolatedAsync();
            var deleted = await fixture.CreateIsolatedAsync();
            var guids = new List<Guid>();

            foreach (var scaffold in new[] { live, deactivated, deleted })
            {
                guids.AddRange(await Probe.InvokeAsync(fixture, scaffold, 2));
            }

            await Probe.ExecuteAsync(
                $"UPDATE \"EntityAnalysisModel\" SET \"Active\" = 0 WHERE \"Id\" = {deactivated.ModelId}; " +
                $"UPDATE \"EntityAnalysisModel\" SET \"Deleted\" = 1 WHERE \"Id\" = {deleted.ModelId}");

            try
            {
                (await Probe.ArchivedAsync(guids)).Should().Be(0);

                await using var second = await ModelEngineHost.StartAsync();

                await Probe.EventuallyAsync(async () => await Probe.ArchivedAsync(guids) == 6, "all are archived");
                await Probe.EventuallyAsync(async () => await Probe.CasesAsync(guids) == 6, "no case is lost");
                (await Probe.ArchivedAsync(guids)).Should().Be(6);
            }
            finally
            {
                await Probe.ExecuteAsync(
                    $"UPDATE \"EntityAnalysisModel\" SET \"Deleted\" = 0 WHERE \"Id\" = {deleted.ModelId}");
            }
        }

        [Fact]
        public async Task AFullQueueFailsTheInvocationAndQueuesNothingAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();

            await using var full = await ModelEngineHost.StartAsync(new Dictionary<string, string>
            {
                ["ArchiverPersistThreads"] = "0",
                ["CaseCreationThreads"] = "0",
                ["RespMessageQueueMaximumLength"] = "1"
            });
            await ModelSync.SyncAsync(full, scaffold);
            await using var api = await ModelInvokeHost.StartAsync(full);

            var first = await api.InvokeAsync(scaffold, Payloads.Example().With("TxnId", "full-1"));
            first.Status.Should().Be(200, first.Body);

            var second = await api.InvokeAsync(scaffold, Payloads.Example().With("TxnId", "full-2"));
            second.Status.Should().Be(500, second.Body);

            using var connection = RespMessageQueueConnectionFactory.Create(full.CacheService, full.Environment,
                TestLog.NoOp);
            var owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            var queue = new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                connection, () => [owner]);

            (await queue.CountAsync(owner, CancellationToken.None)).Should().Be(1);
        }

        [Fact]
        public async Task ATransactionHoldingTheSameKeyTwiceArchivesOneKeyRowWithTheLastValueAsync()
        {
            await using var run = await RunAsync(1);
            var batch = await run.TakeAsync(10);
            var entry = run.Guids[0];

            batch.Items[0].ArchiveKeys = [Key(entry, "Duplicated", "first"), Key(entry, "Duplicated", "last")];

            await run.Work.ProcessAsync(batch);

            (await Probe.ScalarAsync(
                    "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                    run.Guids.ToArray())).Should().Be(1);
            (await Probe.ScalarAsync(
                    "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value) " +
                    "AND \"KeyValueString\" = 'last'", run.Guids.ToArray())).Should().Be(1);
        }

        [Fact]
        public async Task ARedeliveredBatchLosesNoKeysAndWritesNoneTwiceAsync()
        {
            await using var run = await RunAsync(3);
            var batch = await run.TakeAsync(10);
            const string count =
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)";

            await run.Work.ProcessAsync(batch);
            var written = await Probe.ScalarAsync(count, run.Guids.ToArray());

            await run.Work.ProcessAsync(batch);

            written.Should().BeGreaterThan(0);
            (await Probe.ScalarAsync(count, run.Guids.ToArray())).Should().Be(written);
        }

        private static ArchiveKey Key(Guid entry, string name, string value)
        {
            return new ArchiveKey
            {
                EntityAnalysisModelInstanceEntryGuid = entry, ProcessingTypeId = 1, Key = name,
                KeyValueString = value, Version = 1
            };
        }

        private async Task<ArchiveQueueRun> RunAsync(int invocations)
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, invocations);

            return new ArchiveQueueRun(fixture, scaffold, guids);
        }
    }
}
