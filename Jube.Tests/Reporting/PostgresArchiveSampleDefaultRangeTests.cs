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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Reporting;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Security.DynamicSql;
using Xunit;

namespace Jube.Test.Reporting
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PostgresArchiveSampleDefaultRangeTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly CaseSeedData seed = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public Task DisposeAsync()
        {
            return seed.DisposeAsync();
        }

        [Fact]
        public async Task StreamingAnArchiveSampleWithNoDatesCoversTheLastDayAsync()
        {
            var model = await seed.AddCaseAsync(fx.Seed.UserWithPermission);

            await seed.AddArchiveAsync(model.ModelId, model.ModelGuid, "{\"Id\":\"recent\"}",
                DateTime.UtcNow.AddHours(-1));
            await seed.AddArchiveAsync(model.ModelId, model.ModelGuid, "{\"Id\":\"old\"}",
                DateTime.UtcNow.AddDays(-3));

            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, true);

            var found = new List<string>();

            await foreach (var row in postgres.StreamJsonFromArchiveSampleAsync(model.ModelId, 1.0, null, null))
            {
                found.Add(row.ToString());
            }

            found.Should().ContainSingle().Which.Should().Contain("recent");
        }
    }
}
