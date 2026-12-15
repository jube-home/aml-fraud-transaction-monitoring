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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.Keys
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PermissionSpecificationInsertTests(DatabaseFixture fx)
    {
        private const int Probe = 2000000000;

        [Fact]
        public async Task AnEntityInsertWritesTheIdTheCallerSuppliesBecauseTheColumnIsNotAnIdentityAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            try
            {
                var inserted = await db.InsertAsync(new PermissionSpecification { Id = Probe, Name = "Probe" });

                inserted.Should().Be(1);

                (await db.GetTable<PermissionSpecification>().Where(w => w.Id == Probe).Select(s => s.Name)
                        .FirstAsync())
                    .Should().Be("Probe");
            }
            finally
            {
                await db.RollbackTransactionAsync();
            }
        }

        [Fact]
        public async Task TheDatabaseGivesTheIdNoDefaultSoAnInsertThatLeavesItOutIsRefusedAsync()
        {
            await using var db = fx.GetDbContext();
            await db.BeginTransactionAsync();

            try
            {
                // ReSharper disable once AccessToDisposedClosure
                var act = async () =>
                    await db.ExecuteAsync("INSERT INTO \"PermissionSpecification\" (\"Name\") VALUES ('Probe')");

                (await act.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("23502");
            }
            finally
            {
                await db.RollbackTransactionAsync();
            }
        }
    }
}