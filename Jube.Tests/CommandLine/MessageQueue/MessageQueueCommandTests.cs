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

namespace Jube.Test.CommandLine.MessageQueue
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Jube.Data.Poco;
    using Jube.Engine.BackgroundTasks.TaskStarters.Models;
    using Jube.Engine.EntityAnalysisModelInvoke.Models;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
    using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using Jube.Engine.Graph.Models;
    using Jube.Engine.Helpers.Models;
    using Jube.Engine.Helpers.RespMessageQueueSerialization;
    using Jube.RespMessageQueue;
    using Jube.RespMessageQueue.Models;
    using Jube.Test.Engine.Archiving;
    using Jube.Test.Infrastructure;
    using MessagePack;
    using Xunit;
    using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;
    using Seed = MessageQueueDeadLetterSeed;

    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class MessageQueueCommandTests(QueuedOnlyModelScaffoldFixture fixture)
        : IClassFixture<QueuedOnlyModelScaffoldFixture>
    {
        [Fact]
        public async Task OneHundredDeadLettersWithOneAlreadyArchivedReplayNinetyNineOnceAndLeaveOtherModelsAloneAsync()
        {
            await using var run = await RunAsync();
            var payloads = await PayloadsAsync(run, 100);
            var other = run.Owner with { EntityAnalysisModelGuid = Guid.NewGuid() };

            await run.Work.ProcessAsync(Batch(run.Owner, payloads[0]));
            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner,
                RespMessageQueueDeadLetterReason.SetAsideByOperator, [.. payloads.Select(Seed.Body)]);
            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, other,
                RespMessageQueueDeadLetterReason.SetAsideByOperator, Seed.Body(payloads[1]));

            var options = Seed.Options(RespMessageQueueName.Archive, run.Owner);
            var result = await Seed.ReplayAsync(fixture, options);

            result.Read.Should().Be(100);
            result.Replayed.Should().Be(99);
            result.AlreadyArchived.Should().Be(1);
            result.Cleared.Should().Be(100);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(99);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, other)).Should().HaveCount(1);

            var again = await Seed.ReplayAsync(fixture, options);

            again.Read.Should().Be(0);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(99);

            var batch = await run.TakeAsync(1000);
            await run.Work.ProcessAsync(batch);
            await run.Queue.AckAsync(batch, CancellationToken.None);

            (await Probe.ArchivedAsync(payloads.Select(s => s.EntityAnalysisModelInstanceEntryGuid)))
                .Should().Be(100);
        }

        [Theory]
        [InlineData(RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData(RespMessageQueueDeadLetterReason.DataRejected)]
        public async Task ABatchTheDatabaseRejectedIsReplayedOneAtATimeSoTheGoodAreArchivedAndTheBadStaysAsync(
            RespMessageQueueDeadLetterReason reason)
        {
            await using var run = await RunAsync();
            var payloads = await PayloadsAsync(run, 3);
            payloads[1].EntityInstanceEntryId = "rejected\0value";

            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner, reason,
                [.. payloads.Select(Seed.Body), Seed.Body(payloads[0])]);

            var options = Seed.Options(RespMessageQueueName.Archive, run.Owner);
            var result = await Seed.ReplayAsync(fixture, options);

            result.Replayed.Should().Be(2);
            result.RejectedAgain.Should().Be(1);
            result.Duplicates.Should().Be(1);
            result.Cleared.Should().Be(4);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);
            (await run.Cases.CountAsync(run.Owner, CancellationToken.None)).Should().Be(2);
            (await Probe.ArchivedAsync(payloads.Select(s => s.EntityAnalysisModelInstanceEntryGuid)))
                .Should().Be(2);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, run.Owner)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DataRejected);

            var again = await Seed.ReplayAsync(fixture, options);

            again.RejectedAgain.Should().Be(1);
            (await Probe.ArchivedAsync(payloads.Select(s => s.EntityAnalysisModelInstanceEntryGuid)))
                .Should().Be(2);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, run.Owner)).Should().HaveCount(1);
        }

        [Theory]
        [InlineData(RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData(RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData(RespMessageQueueDeadLetterReason.Undeserialisable)]
        [InlineData(RespMessageQueueDeadLetterReason.SetAsideByOperator)]
        [InlineData(RespMessageQueueDeadLetterReason.ModelRemoved)]
        [InlineData(RespMessageQueueDeadLetterReason.ArchiveRowNotFound)]
        [InlineData(RespMessageQueueDeadLetterReason.DestinationRejected)]
        [InlineData(RespMessageQueueDeadLetterReason.ProcessingFailed)]
        public async Task EveryReasonNeverCreatesASecondArchiveRowAsync(RespMessageQueueDeadLetterReason reason)
        {
            await using var run = await RunAsync();
            var payload = (await PayloadsAsync(run, 1))[0];

            await run.Work.ProcessAsync(Batch(run.Owner, payload));
            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner, reason, Seed.Body(payload),
                Seed.Body(payload));

            var result = await Seed.ReplayAsync(fixture,
                Seed.Options(RespMessageQueueName.Archive, run.Owner, reason));

            result.AlreadyArchived.Should().Be(2);
            result.Replayed.Should().Be(0);
            result.Cleared.Should().Be(2);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);
            (await Probe.ArchivedAsync([payload.EntityAnalysisModelInstanceEntryGuid])).Should().Be(1);
        }

        [Fact]
        public async Task ARepeatedDeadLetterIsPushedOnceAndOnlyTheChosenReasonIsTouchedAsync()
        {
            await using var run = await RunAsync();
            var payload = (await PayloadsAsync(run, 1))[0];

            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner,
                RespMessageQueueDeadLetterReason.SetAsideByOperator, Seed.Body(payload), Seed.Body(payload));
            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner,
                RespMessageQueueDeadLetterReason.DataRejected, Seed.Body(payload));

            var result = await Seed.ReplayAsync(fixture, Seed.Options(RespMessageQueueName.Archive, run.Owner,
                RespMessageQueueDeadLetterReason.SetAsideByOperator));

            result.Replayed.Should().Be(1);
            result.Duplicates.Should().Be(1);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(1);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, run.Owner)).Should()
                .Equal((short)RespMessageQueueDeadLetterReason.DataRejected);
        }

        [Fact]
        public async Task AMessageThatStillCannotBeReadIsKeptAsync()
        {
            await using var run = await RunAsync();
            await PayloadsAsync(run, 0);

            await Seed.WriteAsync(fixture, RespMessageQueueName.Archive, run.Owner,
                RespMessageQueueDeadLetterReason.Undeserialisable, [0xc1, 0xc1]);

            var result = await Seed.ReplayAsync(fixture, Seed.Options(RespMessageQueueName.Archive, run.Owner));

            result.KeptUnreadable.Should().Be(1);
            result.Cleared.Should().Be(0);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(0);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, run.Owner)).Should().HaveCount(1);
        }

        [Fact]
        public async Task AnInvocationOfADeletedModelIsKeptUntilTheModelIsRestoredAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            var message = new AsyncInvokeMessage
            {
                TenantRegistryId = scaffold.TenantRegistryId,
                EntityAnalysisModelGuid = scaffold.ModelGuid,
                EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid()
            };

            await Seed.WriteAsync(fixture, RespMessageQueueName.AsyncInvoke, owner,
                RespMessageQueueDeadLetterReason.ModelRemoved, Seed.Body(message));
            await Probe.ExecuteAsync(
                $"UPDATE \"EntityAnalysisModel\" SET \"Deleted\" = 1 WHERE \"Id\" = {scaffold.ModelId}");
            var options = Seed.Options(RespMessageQueueName.AsyncInvoke, owner);

            try
            {
                var kept = await Seed.ReplayAsync(fixture, options);

                kept.KeptModelRemoved.Should().Be(1);
                kept.Cleared.Should().Be(0);
            }
            finally
            {
                await Probe.ExecuteAsync(
                    $"UPDATE \"EntityAnalysisModel\" SET \"Deleted\" = 0 WHERE \"Id\" = {scaffold.ModelId}");
            }

            var replayed = await Seed.ReplayAsync(fixture, options);

            replayed.Replayed.Should().Be(1);
            (await TakeAsync<AsyncInvokeMessage>(RespMessageQueueName.AsyncInvoke, owner)).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(message.EntityAnalysisModelInstanceEntryGuid);
        }

        [Fact]
        public async Task ATagWhoseArchiveRowWasMissingStartsItsWaitAgainAsync()
        {
            var owner = new RespMessageQueueOwner(1_000_000 + Random.Shared.Next(1_000_000), null);
            var tag = new TagMessage
            {
                Tag = ["reviewed"], EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid(), UserName = "Administrator",
                EnqueuedDate = DateTime.UtcNow.AddDays(-3), AttemptedDate = DateTime.UtcNow.AddDays(-2)
            };

            await Seed.WriteAsync(fixture, RespMessageQueueName.Tag, owner,
                RespMessageQueueDeadLetterReason.ArchiveRowNotFound, Seed.Body(tag));

            var result = await Seed.ReplayAsync(fixture, Seed.Options(RespMessageQueueName.Tag, owner));

            result.Replayed.Should().Be(1);
            var queued = (await TakeAsync<TagMessage>(RespMessageQueueName.Tag, owner)).Should().ContainSingle().Which;
            queued.EnqueuedDate.Should().Be(default);
            queued.AttemptedDate.Should().BeNull();
            queued.Tag.Should().Equal("reviewed");
        }

        [Fact]
        public async Task ARefusedWebHookIsQueuedAgainAsItWasAsync()
        {
            var owner = new RespMessageQueueOwner(1_000_000 + Random.Shared.Next(1_000_000), Guid.NewGuid());
            var webhook = new Webhook { EntityAnalysisModelInstanceEntryGuid = Guid.NewGuid() };

            await Seed.WriteAsync(fixture, RespMessageQueueName.Webhook, owner,
                RespMessageQueueDeadLetterReason.DestinationRejected, Seed.Body(webhook));

            await Seed.ReplayAsync(fixture, Seed.Options(RespMessageQueueName.Webhook, owner));

            (await TakeAsync<Webhook>(RespMessageQueueName.Webhook, owner)).Should().ContainSingle().Which.Should()
                .BeEquivalentTo(webhook);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Webhook, owner)).Should().BeEmpty();
        }

        [Theory]
        [InlineData(RespMessageQueueName.Case)]
        [InlineData(RespMessageQueueName.ActivationWatcher)]
        [InlineData(RespMessageQueueName.Notification)]
        [InlineData(RespMessageQueueName.Process)]
        [InlineData(RespMessageQueueName.Graph)]
        public async Task EveryOtherQueueIsReplayedToItsOwnListAsync(RespMessageQueueName name)
        {
            var owner = new RespMessageQueueOwner(1_000_000 + Random.Shared.Next(1_000_000), Guid.NewGuid());
            var body = name switch
            {
                RespMessageQueueName.Case => Seed.Body(new CreateCase()),
                RespMessageQueueName.ActivationWatcher => Seed.Body(new ActivationWatcher()),
                RespMessageQueueName.Notification => Seed.Body(new Notification()),
                RespMessageQueueName.Process => Seed.Body(new ActivationProcess()),
                _ => Seed.Body(new GraphBuildMessage { EntryGuids = [Guid.NewGuid()] })
            };

            await Seed.WriteAsync(fixture, name, owner, RespMessageQueueDeadLetterReason.IntegrityViolation, body);

            var result = await Seed.ReplayAsync(fixture, Seed.Options(name, owner));

            result.Replayed.Should().Be(1);
            result.Cleared.Should().Be(1);
            (await new RespMessageQueue<object>(name, TestRespMessageQueues.Connection,
                () => [owner]).CountAsync(owner, CancellationToken.None)).Should().Be(1);
        }

        [Fact]
        public async Task SettingTheHeadAsideUnblocksTheListAndTheSetAsideCanBeReplayedAsync()
        {
            await using var run = await RunAsync();
            var payloads = await PayloadsAsync(run, 3);

            foreach (var payload in payloads)
            {
                await run.Queue.EnqueueAsync(run.Owner, payload, CancellationToken.None);
            }

            var moved = await Seed.SetAsideAsync(fixture,
                Seed.Options(RespMessageQueueName.Archive, run.Owner, messages: 2));

            moved.Should().Be(2);
            (await run.Queue.CountAsync(run.Owner, CancellationToken.None)).Should().Be(1);
            (await Seed.ReasonsAsync(fixture, RespMessageQueueName.Archive, run.Owner)).Should()
                .Equal(4, 4);
            (await Probe.ScalarAsync(
                "SELECT count(*) FROM \"RespMessageQueueDeadLetter\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                payloads.Take(2).Select(s => s.EntityAnalysisModelInstanceEntryGuid).ToArray())).Should().Be(2);

            var next = await run.TakeAsync(10);
            next.Items.Should().ContainSingle().Which.EntityAnalysisModelInstanceEntryGuid.Should()
                .Be(payloads[2].EntityAnalysisModelInstanceEntryGuid);
            await run.Work.ProcessAsync(next);
            await run.Queue.AckAsync(next, CancellationToken.None);

            await Seed.ReplayAsync(fixture, Seed.Options(RespMessageQueueName.Archive, run.Owner));
            var replayed = await run.TakeAsync(10);
            await run.Work.ProcessAsync(replayed);
            await run.Queue.AckAsync(replayed, CancellationToken.None);

            (await Probe.ArchivedAsync(payloads.Select(s => s.EntityAnalysisModelInstanceEntryGuid)))
                .Should().Be(3);
            (await Seed.SetAsideAsync(fixture, Seed.Options(RespMessageQueueName.Archive, run.Owner, messages: 5)))
                .Should().Be(0);
        }

        private static Task<List<T>> TakeAsync<T>(RespMessageQueueName name, RespMessageQueueOwner owner)
        {
            var queue = new RespMessageQueue<T>(name, TestRespMessageQueues.Connection,
                () => [owner]);

            return TestRespMessageQueues.TakeAllAsync(queue, owner);
        }

        private static RespMessageQueueBatch<EntityAnalysisModelInstanceEntryPayload> Batch(
            RespMessageQueueOwner owner, EntityAnalysisModelInstanceEntryPayload payload)
        {
            return new RespMessageQueueBatch<EntityAnalysisModelInstanceEntryPayload>(owner, string.Empty, [payload],
                [string.Empty], [Seed.Body(payload)], []);
        }

        private static async Task<List<EntityAnalysisModelInstanceEntryPayload>> PayloadsAsync(ArchiveQueueRun run,
            int count)
        {
            var batch = await run.TakeAsync(10);
            var original = Seed.Body(batch.Items.Single());
            await run.Queue.AckAsync(batch, CancellationToken.None);

            return
            [
                .. Enumerable.Range(0, count).Select(_ =>
                {
                    var payload = MessagePackSerializer.Deserialize<EntityAnalysisModelInstanceEntryPayload>(original,
                        RespMessageQueueResolver.Options(true));
                    var entryGuid = Guid.NewGuid();

                    payload.EntityAnalysisModelInstanceEntryGuid = entryGuid;
                    typeof(CreateCase).GetProperty(nameof(CreateCase.EntityAnalysisModelInstanceEntryGuid))!
                        .SetValue(payload.CreateCase, entryGuid);
                    payload.ArchiveKeys.ForEach(key => key.EntityAnalysisModelInstanceEntryGuid = entryGuid);

                    return payload;
                })
            ];
        }

        private async Task<ArchiveQueueRun> RunAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, 1);

            return new ArchiveQueueRun(fixture, scaffold, guids);
        }
    }
}