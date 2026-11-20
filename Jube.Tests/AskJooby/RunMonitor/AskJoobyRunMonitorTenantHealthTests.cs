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
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyRunMonitor;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.AskJooby.RunMonitor
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyRunMonitorTenantHealthTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int Read = 89;
        private const int Searches = 3;

        private readonly List<DbContext> opened = [];
        private readonly RunMonitorSeed seed = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await seed.DisposeAsync();
        }

        private sealed class OverrideSettings(IReadOnlyDictionary<string, string> overrides) : IAskJoobySettings
        {
            public Task<AskJoobySettingsSnapshot> SnapshotAsync(int tenantRegistryId, CancellationToken token = default)
            {
                return Task.FromResult(AskJoobySettingsSnapshot.FromEnvironment(key =>
                    overrides.TryGetValue(key, out var value) ? value : null));
            }

            public void Invalidate()
            {
            }
        }

        private async Task<(int Root, string User)> TurnWithSearchesAsync()
        {
            var tenant = await seed.TenantAsync();
            var user = await seed.UserAsync(tenant, Read);
            var now = DateTime.UtcNow.AddMinutes(-2);
            var root = await seed.RunAsync(tenant, user, "general", "how do I set up four eyes", AskJoobyRunStatus.Completed,
                now, stop: 1);

            for (var i = 1; i <= Searches; i++)
            {
                await seed.ToolCallAsync(root, "SearchRag", $"{{\"query\":\"four eyes {i}\"}}", $"passage {i}", now.AddSeconds(i));
            }

            await seed.ModelCallAsync(root, 2000, 100, 0, now.AddSeconds(1));
            await seed.ModelCallAsync(root, 2000, 100, 0, now.AddSeconds(2));

            return (root, user);
        }

        private async Task<AskJoobyRunMonitorService> ServiceAsync(string user, IAskJoobySettings? settings)
        {
            var context = fx.GetApplicationDbContext();
            opened.Add(context);

            return await AskJoobyRunMonitorService.CreateAsync(context, user, TestLog.NoOp, audit: TestLog.NoOp,
                settings: settings);
        }

        [Fact]
        public async Task TheHistoryGradesATurnAgainstTheShippedThresholdsWhenNoSettingsAreGivenAsync()
        {
            var (root, user) = await TurnWithSearchesAsync();

            var detail = await (await ServiceAsync(user, null)).GetAsync(root);

            detail.Summary.HealthEffort.Should().Be("Proportionate", "three searches is below the shipped heavy threshold of four");
        }

        [Fact]
        public async Task TheHistoryGradesATurnAgainstTheTenantsOwnThresholdsWhenSettingsAreGivenAsync()
        {
            var (root, user) = await TurnWithSearchesAsync();
            var settings = new OverrideSettings(new Dictionary<string, string> { ["AskJoobyEffortHeavyRagSearches"] = "2" });

            var detail = await (await ServiceAsync(user, settings)).GetAsync(root);

            detail.Summary.HealthEffort.Should().Be("Heavy", "the tenant set heavy at two searches and the turn made three");

            var list = await (await ServiceAsync(user, settings)).ListAsync(null);

            list.Rows.Should().ContainSingle().Which.HealthEffort.Should().Be("Heavy");
        }
    }
}
