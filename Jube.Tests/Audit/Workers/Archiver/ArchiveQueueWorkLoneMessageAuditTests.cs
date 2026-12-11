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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;
using Probe = Jube.Test.Engine.Archiving.ArchiveQueueProbe;

namespace Jube.Test.Audit.Workers.Archiver
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveQueueWorkLoneMessageAuditTests(ModelScaffoldFixture fixture)
        : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task ALoneTransactionIsArchivedWithItsKeysWithoutWaitingForABatchToFillAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();

            var guids = await Probe.InvokeAsync(fixture, scaffold, 1);

            await Probe.EventuallyAsync(async () => await Probe.ArchivedAsync(guids) == 1,
                "a lone transaction is archived without further traffic");
            await Probe.EventuallyAsync(async () => await Probe.ScalarAsync(
                    "SELECT count(*) FROM \"ArchiveKey\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                    guids.ToArray()) > 0, "its archive keys are written with it");
            (await Probe.DeadLettersAsync(scaffold.ModelGuid)).Should().Be(0);
        }
    }
}
