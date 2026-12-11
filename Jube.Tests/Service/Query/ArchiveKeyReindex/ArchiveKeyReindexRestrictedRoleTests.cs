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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyReindex.Models;
using Jube.Test.Infrastructure.ApplicationRole;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Service.Query.ArchiveKeyReindex
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReindexRestrictedRoleTests(DatabaseFixture fx)
    {
        [FactIfRestrictedApplicationRole]
        public async Task TheWholeWalkRunsAsTheRestrictedApplicationRoleWithNoDeleteGrantAsync()
        {
            await using var scenario = await ArchiveKeyReindexScenario.CreateAsync(fx);

            await scenario.ArchiveAsync(20, ArchiveKeyReindexScenario.Payload);

            var source = Guid.NewGuid();
            var instance = scenario.Instance("A");

            await scenario.NodeAsync(instance);
            await scenario.SnapshotAsync(instance, ArchiveKeyReindexScenario.Declare("AccountId", 1, source));

            await scenario.Reconciler().ReconcileAsync(DateTime.UtcNow, 0);

            var summary = await scenario.Job(new ArchiveKeyReindexOptions(7, 0, 0),
                fx.ApplicationConnectionString).WalkAsync("ZzTestRestrictedNode");

            var row = await scenario.RowAsync(source);

            fx.RunsAsRestrictedApplicationRole.Should().BeTrue();
            summary.Indexed.Should().Be(1);
            row.StatusId.Should().Be((short)ArchiveKeyReindexStatus.Indexed);
            row.ErrorCode.Should().BeNull();
            (await scenario.KeysAsync("AccountId")).Should().HaveCount(20);
        }
    }
}
