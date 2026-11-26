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
using Jube.Data.Repository;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Repository.SeedProvenance
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class SeedProvenanceRepositoryTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task GetByTargetIdOrderBySeedKeyAsyncReturnsOnlyLiveRowsOfThatTargetInSeedKeyOrderAsync()
        {
            var prefix = $"jube-seed:Seed:ZzTest{Guid.NewGuid():N}";

            await using var dbContext = fx.GetDbContext();

            try
            {
                foreach (var (suffix, target, deleted) in new[]
                         {
                             ("B", (short)3, (byte)0), ("A", (short)3, (byte)0), ("C", (short)1, (byte)0),
                             ("D", (short)3, (byte)1)
                         })
                {
                    await dbContext.InsertAsync(new Data.Poco.SeedProvenance
                    {
                        SeedKey = $"{prefix}{suffix}",
                        TableName = "SeedUnit",
                        RowGuid = Guid.NewGuid(),
                        TargetId = target,
                        Reason = $"Reason {suffix}",
                        CreatedDate = DateTime.UtcNow,
                        CreatedUser = "ZzTest",
                        Deleted = deleted
                    });
                }

                var notApplied = (await new SeedProvenanceRepository(dbContext)
                        .GetByTargetIdOrderBySeedKeyAsync(3))
                    .Where(w => w.SeedKey.StartsWith(prefix))
                    .ToList();

                notApplied.Select(s => s.SeedKey).Should().Equal($"{prefix}A", $"{prefix}B");
                notApplied.Select(s => s.Reason).Should().Equal("Reason A", "Reason B");
            }
            finally
            {
                await dbContext.SeedProvenance.Where(w => w.SeedKey.StartsWith(prefix)).DeleteAsync();
            }
        }
    }
}
