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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Engine.Archiving;
using Jube.Test.Infrastructure;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Audit.Workers.Archiver
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveQueueWorkMatrixAuditTests(QueuedOnlyModelScaffoldFixture fixture)
        : IClassFixture<QueuedOnlyModelScaffoldFixture>
    {
        [RespFact]
        public async Task TwoConsumersOfOneArchiveMessageArchiveItInExactlyOneHostAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var guids = await Probe.InvokeAsync(fixture, scaffold, 1);
            await using var run = new ArchiveQueueRun(fixture, scaffold, guids);
            var batch = await run.TakeAsync(10);
            var payload = batch.Items.Single();
            await run.Queue.NackAsync(batch, false, System.Threading.CancellationToken.None);

            var batchesWithWork = await WorkersTwoConsumers.DrainOneMessageAsync(
                Jube.RespMessageQueue.Models.RespMessageQueueName.Archive, run.Owner, payload, 10,
                run.Work.ProcessAsync, RespMessageQueueResolver.Options(true));

            batchesWithWork.Should().Be(1);
            (await Probe.ArchivedAsync(guids)).Should().Be(1);
            (await Probe.ScalarAsync(
                "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                guids.ToArray())).Should().BeGreaterThan(0);
            (await Probe.DeadLettersAsync(run.Owner.EntityAnalysisModelGuid)).Should().Be(0);
        }
    }
}
