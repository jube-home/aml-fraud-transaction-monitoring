/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Query.GetDefaultProvisionStateQuery;
using Jube.Dto.Options;
using Jube.Service.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultVisualisationQueryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task TheTemplateKeysListIncludesTheFixtureKeysInTheOrderOfTheirSortAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var keys = await DefaultProvisionService.TemplateKeysAsync(dbContext, DefaultArea.Visualisation);

            keys.Should().Contain(scenario.Templates.Select(s => s.Key));
            keys.ToList().IndexOf(scenario.Alpha.Key).Should().BeLessThan(keys.ToList().IndexOf(scenario.Beta.Key));
        }

        [Fact]
        public async Task ThePreviewOfATenantThatHasNothingCountsEveryTemplateAsMissingAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var preview = await new GetDefaultProvisionStateQuery(dbContext).ExecuteAsync(scenario.A.TenantId,
                DefaultArea.Visualisation);

            preview.Templates.Should().Be(scenario.TemplateCount);
            preview.Missing.Should().Be(scenario.TemplateCount);
            preview.Pristine.Should().Be(0);
            preview.Edited.Should().Be(0);
        }

        [Fact]
        public async Task ThePreviewNamesTheEditedDefaultsAndChangesNothingAsync()
        {
            await using (var provision = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(provision, scenario.A.User)).ProvisionAsync(1);
            }

            var copy = await scenario.CopyOfAsync(scenario.A.TenantId, scenario.Alpha);
            await scenario.ExecuteAsync(
                "UPDATE \"VisualisationRegistry\" SET \"Version\" = 2, \"UpdatedDate\" = now() at time zone 'utc' WHERE \"Id\" = @id",
                ("id", copy.Id));
            await using var dbContext = fx.GetDbContext();

            var first = await new GetDefaultProvisionStateQuery(dbContext).ExecuteAsync(scenario.A.TenantId,
                DefaultArea.Visualisation);
            var second = await new GetDefaultProvisionStateQuery(dbContext).ExecuteAsync(scenario.A.TenantId,
                DefaultArea.Visualisation);

            first.Edited.Should().Be(1);
            first.EditedNames.Should().Contain(copy.Name);
            second.Edited.Should().Be(first.Edited);
            (await scenario.CopiesAsync(scenario.A.TenantId)).Should().HaveCount(scenario.Templates.Count);
        }

        [Fact]
        public async Task ThePreviewOfOneTenantNeverCountsAnotherTenantsCopiesAsync()
        {
            await using (var provision = fx.GetDbContext())
            {
                await (await scenario.ServiceAsync(provision, scenario.B.User)).ProvisionAsync(1);
            }

            await using var dbContext = fx.GetDbContext();

            var preview = await new GetDefaultProvisionStateQuery(dbContext).ExecuteAsync(scenario.A.TenantId,
                DefaultArea.Visualisation);

            preview.Pristine.Should().Be(0);
            preview.Missing.Should().Be(scenario.TemplateCount);
        }
    }
}
