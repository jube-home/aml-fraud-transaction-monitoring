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

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Resources;
using Jube.Test.DefaultTemplates.Provision.Support;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Jube.Test.DefaultTemplates.Visualisation.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.DefaultTemplates.Visualisation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultVisualisationLocalisationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly SeededLibrary library = SeededVisualisationSource.Load();

        private static readonly ResourceManagerStringLocalizerFactory real = new(
            Options.Create(new LocalizationOptions()),
            NullLoggerFactory.Instance);

        private DefaultProvisionScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProvisionScenario.CreateAsync(fx);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Theory]
        [InlineData("fr")]
        [InlineData("ar")]
        [InlineData("ka")]
        public async Task ACopyInAnotherCultureCarriesTheResourceTextAndKeepsTheSqlTokensAsync(string culture)
        {
            var previous = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo(culture);

                await using var dbContext = fx.GetDbContext();
                await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ProvisionAsync(1);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }

            var localiser = real.Create(typeof(DefaultVisualisationResources));
            var neutral = new CultureInfo(culture);
            var offenders = new List<string>();

            await using var db = fx.GetDbContext();

            foreach (var r in library.Registries)
            {
                CultureInfo.CurrentUICulture = neutral;
                var expected = localiser[r.Key + ".Name"].Value;
                CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

                var copy = await db.VisualisationRegistry.FirstOrDefaultAsync(f =>
                    f.TenantRegistryId == scenario.A.TenantId
                    && f.DefaultTemplateGuid == r.Guid
                    && f.Deleted == 0);

                if (copy is null || copy.Name != expected)
                {
                    offenders.Add("registry " + r.Key);
                    continue;
                }

                var parameters = await db.VisualisationRegistryParameter
                    .Where(w => w.VisualisationRegistryId == copy.Id && w.Deleted == 0).OrderBy(o => o.Id)
                    .Select(s => s.Name).ToListAsync();

                if (!parameters.SequenceEqual(r.Parameters.Select(p => p.Name)))
                {
                    offenders.Add("parameters " + r.Key);
                }

                var datasources = await db.VisualisationRegistryDatasource
                    .Where(w => w.VisualisationRegistryId == copy.Id && w.Deleted == 0).OrderBy(o => o.Id)
                    .ToListAsync();

                if (datasources.Count != r.Datasources.Count ||
                    datasources.Zip(r.Datasources).Any(z => z.First.Command != z.Second.Command))
                {
                    offenders.Add("commands " + r.Key);
                }

                for (var i = 0; i < datasources.Count && i < r.Datasources.Count; i++)
                {
                    CultureInfo.CurrentUICulture = neutral;
                    var tile = localiser[r.Datasources[i].Key + ".Name"].Value;
                    CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;

                    var series = await db.VisualisationRegistryDatasourceSeries
                        // ReSharper disable once AccessToModifiedClosure
                        .Where(w => w.VisualisationRegistryDatasourceId == datasources[i].Id && w.Deleted == 0)
                        .OrderBy(o => o.Ordinal).Select(s => s.Name).ToListAsync();

                    if (datasources[i].Name != tile ||
                        !series.SequenceEqual(r.Datasources[i].Series.OrderBy(s => s.Ordinal).Select(s => s.Name)))
                    {
                        offenders.Add("tile " + r.Datasources[i].Key);
                    }
                }
            }

            offenders.Should().BeEmpty();
        }

        [Fact]
        public async Task AKeyWithNoResourceInTheCultureFallsBackToTheTemplateEnglishAsync()
        {
            var registry = library.Registries[0];

            var previous = CultureInfo.CurrentUICulture;

            try
            {
                CultureInfo.CurrentUICulture = new CultureInfo("fr");

                await using var dbContext = fx.GetDbContext();
                await (await scenario.ServiceAsync(dbContext, scenario.A.User,
                        new MissingKeyStringLocalizerFactory(real, registry.Key + ".Name")))
                    .ProvisionAsync(1);
            }
            finally
            {
                CultureInfo.CurrentUICulture = previous;
            }

            await using var db = fx.GetDbContext();

            var copy = await db.VisualisationRegistry.FirstAsync(f => f.TenantRegistryId == scenario.A.TenantId
                                                                      && f.DefaultTemplateGuid == registry.Guid
                                                                      && f.Deleted == 0);

            copy.Name.Should().Be(registry.Name);
        }
    }
}