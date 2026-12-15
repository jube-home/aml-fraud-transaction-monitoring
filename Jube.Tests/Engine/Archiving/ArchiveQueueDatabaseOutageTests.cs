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

using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Xunit;
using Xunit.Abstractions;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Engine.Archiving
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveQueueDatabaseOutageTests(
        DatabaseOutageModelScaffoldFixture fixture,
        ITestOutputHelper output) : IClassFixture<DatabaseOutageModelScaffoldFixture>
    {
        [Fact]
        public async Task InvocationsSucceedWhileTheDatabaseIsDownAndAllAreArchivedOnceWhenItReturnsAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var before = await Probe.InvokeAsync(fixture, scaffold, 1);
            await Probe.EventuallyAsync(async () => await Probe.CasesAsync(before) == 1, "the database is up");

            using var connection = RespMessageQueueConnectionFactory.Create(fixture.Engine.CacheService,
                fixture.Engine.Environment, TestLog.NoOp);
            var owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            var queue = new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                connection, () => [owner]);

            fixture.Proxy.Cut();
            System.Collections.Generic.List<System.Guid> during;

            try
            {
                during = await Probe.InvokeAsync(fixture, scaffold, 5);

                await Probe.EventuallyAsync(async () => await queue.CountAsync(owner, CancellationToken.None) == 5,
                    "the messages wait on the queue");
                await Task.Delay(5000);

                var depth = await queue.CountAsync(owner, CancellationToken.None);
                var archived = await Probe.ArchivedAsync(during);
                output.WriteLine($"database down: queue depth {depth}, archived {archived}");
                archived.Should().Be(0);
            }
            finally
            {
                fixture.Proxy.Restore();
            }

            await Probe.EventuallyAsync(async () => await Probe.CasesAsync(during) == 5, "no case is lost");

            var after = await Probe.ArchivedAsync(during);
            var remaining = await queue.CountAsync(owner, CancellationToken.None);
            var deadLetters = await Probe.DeadLettersAsync(scaffold.ModelGuid);
            output.WriteLine(
                $"database up: queue depth {remaining}, archived {after}, cases {await Probe.CasesAsync(during)}, dead letters {deadLetters}");

            after.Should().Be(5);
            remaining.Should().Be(0);
            deadLetters.Should().Be(0);
        }
    }
}