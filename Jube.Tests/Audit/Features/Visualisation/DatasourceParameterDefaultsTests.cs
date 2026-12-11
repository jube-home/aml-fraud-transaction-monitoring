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
using Jube.Data.Reporting;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Features.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DatasourceParameterDefaultsTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly VisualisationHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        [Fact]
        public async Task EachParameterTypeDefaultsToItsZeroValueUnderTheUnderscoredNameAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "Defaults",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Text", 1, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Int", 2, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Float", 3, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Date", 4, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Other", 9, user);

            var defaults = await DatasourceParameterDefaults.LoadAsync(dbContext, tenantId, registryId, false,
                CancellationToken.None);

            defaults.Keys.Should().BeEquivalentTo("ZzTest_Text", "ZzTest_Int", "ZzTest_Float", "ZzTest_Date",
                "ZzTest_Other");
            defaults["ZzTest_Text"].Should().Be("");
            defaults["ZzTest_Int"].Should().BeOfType<int>().Which.Should().Be(0);
            defaults["ZzTest_Float"].Should().BeOfType<double>().Which.Should().Be(0d);
            defaults["ZzTest_Date"].Should().Be(default(DateTime));
            defaults["ZzTest_Other"].Should().Be("");
        }

        [Fact]
        public async Task AFlagParameterDefaultsToAByteZeroWhereMasterSuppliedTrueAndAFlagComparisonStillSavesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "Flag",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest Flag", 5, user);

            var defaults = await DatasourceParameterDefaults.LoadAsync(dbContext, tenantId, registryId, false,
                CancellationToken.None);

            defaults["ZzTest_Flag"].Should().BeOfType<byte>().Which.Should().Be(0);

            var service = await harness.BuildServiceAsync(dbContext, user);
            var saved = await service.InsertAsync(VisualisationHarness.NewDto(registryId,
                $"{DatabaseFixture.Prefix}Flag{Guid.NewGuid():N}"[..40], "select 1 as \"A\" where @ZzTest_Flag = 1"));
            harness.Track(saved.Id);

            saved.Id.Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task AskingForAnotherTenantsRegistryYieldsNoDefaultsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantA, _) = await harness.CreateTenantWithPermissionAsync(dbContext, "DefA",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var (tenantB, userB) = await harness.CreateTenantWithPermissionAsync(dbContext, "DefB",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryB = await harness.CreateRegistryAsync(dbContext, tenantB, userB);
            await harness.CreateParameterAsync(dbContext, registryB, "ZzTest Secret", 1, userB);

            var defaults = await DatasourceParameterDefaults.LoadAsync(dbContext, tenantA, registryB, false,
                CancellationToken.None);

            defaults.Should().BeEmpty();
        }

        [Fact]
        public async Task TwoParametersWhoseNamesCollapseToOneKeyKeepTheFirstDefaultAndDoNotThrowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (tenantId, user) = await harness.CreateTenantWithPermissionAsync(dbContext, "Collide",
                [VisualisationHarness.DatasourcePermissionSpec]);
            var registryId = await harness.CreateRegistryAsync(dbContext, tenantId, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest A B", 2, user);
            await harness.CreateParameterAsync(dbContext, registryId, "ZzTest_A_B", 1, user);

            var defaults = await DatasourceParameterDefaults.LoadAsync(dbContext, tenantId, registryId, false,
                CancellationToken.None);

            defaults.Keys.Should().ContainSingle().Which.Should().Be("ZzTest_A_B");
            defaults["ZzTest_A_B"].Should().BeOfType<int>().Which.Should().Be(0);
        }
    }
}
