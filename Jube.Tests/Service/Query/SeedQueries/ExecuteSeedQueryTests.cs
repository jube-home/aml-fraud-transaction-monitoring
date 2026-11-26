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

using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.ExecuteSeedQuery;
using Jube.Data.Seeding;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.SeedQueries
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ExecuteSeedQueryTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task ExecuteAsyncRunsTheSeedWithThePreludeAndRecordsItsUnitRowOnceAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var name = $"ZzTest{Guid.NewGuid():N}";
            var key = SeedAnchors.Key(name);

            try
            {
                const string sql = "SELECT pg_temp.seed_tenant(), pg_temp.seed_model_id()";

                await new ExecuteSeedQuery(dbContext).ExecuteAsync(name, sql);
                await new ExecuteSeedQuery(dbContext).ExecuteAsync(name, sql);

                var units = await dbContext.SeedProvenance.Where(w => w.SeedKey == key && w.Deleted == 0)
                    .ToListAsync();

                units.Should().ContainSingle("a seed that runs twice leaves one unit row");
                units.Single().TableName.Should().Be("SeedUnit");
                units.Single().TargetId.Should().BeOneOf((short)1, (short)2);
            }
            finally
            {
                await dbContext.SeedProvenance.Where(w => w.SeedKey == key).DeleteAsync();
            }
        }
    }
}
