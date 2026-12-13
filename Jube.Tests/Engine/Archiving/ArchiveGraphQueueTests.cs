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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.Helpers;
using Jube.Service.Query.Graph;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Archiving
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveGraphQueueTests(QueuedOnlyModelScaffoldFixture fixture)
        : IClassFixture<QueuedOnlyModelScaffoldFixture>
    {
        [Fact]
        public async Task TheGraphQueueJobKeepsRunningWhereThereIsNoEngineAsync()
        {
            using var stop = new CancellationTokenSource();
            var jobs = new GraphJobs(fixture.Engine.Environment, fixture.Engine.Log,
                new Jube.BackgroundJobs.BackgroundJobRegistry());

            var consuming = jobs.StartBuildQueueAsync(stop.Token);

            consuming.IsCompleted.Should().BeFalse();
            await stop.CancelAsync();
#pragma warning disable VSTHRD003
            var act = () => consuming;
#pragma warning restore VSTHRD003
            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        [Fact]
        public async Task AnArchivedBatchIsQueuedOnceForTheGraphAndTheGraphJobConsumesItAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, 3);
            await using var run = new ArchiveQueueRun(fixture, scaffold, guids);
            var graph = fixture.Engine.Engine.Context.ConcurrentQueues.PendingGraphBuilds;
            var work = new ArchiveQueueWork(fixture.Engine.Environment, new JsonSerializationHelper(), run.Cases,
                new RespMessageQueueDeadLetterWriter(fixture.Engine.Environment, () => [], fixture.Engine.Log),
                _ => fixture.Engine.FindActiveModel(scaffold.ModelGuid)!, fixture.Engine.Log,
                pendingGraphBuilds: graph);
            var batch = await run.TakeAsync(10);
            var before = await graph.CountAsync(run.Owner, CancellationToken.None);

            await work.ProcessAsync(batch);
            await run.Queue.AckAsync(batch, CancellationToken.None);

            var queued = await graph.TryDequeueAsync(run.Owner, 100, CancellationToken.None);
            before.Should().Be(0);
            queued.Items.Should().ContainSingle().Which.EntryGuids.Should().BeSubsetOf(guids);
            await graph.NackAsync(queued, true, CancellationToken.None);

            using var stop = new CancellationTokenSource();
            var jobs = new GraphJobs(fixture.Engine.Environment, fixture.Engine.Log,
                new Jube.BackgroundJobs.BackgroundJobRegistry(), fixture.Engine.Engine);
            var consuming = jobs.StartBuildQueueAsync(stop.Token);

            await Probe.EventuallyAsync(
                async () => await graph.CountAsync(run.Owner, CancellationToken.None) == 0,
                "the graph job consumes the message");
            await stop.CancelAsync();
            // ReSharper disable once MethodSupportsCancellation
            await Task.WhenAny(consuming, Task.Delay(TimeSpan.FromSeconds(10)));
            consuming.IsCompleted.Should().BeTrue();
            (await Probe.DeadLettersAsync(scaffold.ModelGuid)).Should().Be(0);
        }
    }
}