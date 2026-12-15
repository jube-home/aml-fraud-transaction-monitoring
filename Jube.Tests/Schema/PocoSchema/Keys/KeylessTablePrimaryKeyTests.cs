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
using System.Globalization;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Schema.PocoSchema.Support;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Schema.PocoSchema.Keys
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class KeylessTablePrimaryKeyTests(DatabaseFixture fx)
    {
        private static readonly MethodInfo updateMethod =
            typeof(KeylessTablePrimaryKeyTests).GetMethod(nameof(UpdateByKeyAsync),
                BindingFlags.NonPublic | BindingFlags.Static)!;

        public static IEnumerable<object[]> Classes()
        {
            return new[]
            {
                typeof(ArchiveEntityAnalysisModelAbstractionEntry), typeof(CachePayloadLatestRemovalBatch),
                typeof(CachePayloadLatestRemovalBatchEntry), typeof(CachePayloadLatestRemovalBatchResponseTime),
                typeof(CachePayloadRemovalBatch), typeof(CachePayloadRemovalBatchEntry),
                typeof(CachePayloadRemovalBatchResponseTime), typeof(CacheTtlCounterEntryRemovalBatch),
                typeof(CacheTtlCounterEntryRemovalBatchEntry), typeof(CacheTtlCounterEntryRemovalBatchResponseTime),
                typeof(HashCacheAssemblyInstance), typeof(HashCacheAssemblyInstanceEntry),
                typeof(HashCacheAssemblyInstanceJournal), typeof(LocalCacheInstance), typeof(LocalCacheInstanceKey),
                typeof(LocalCacheInstanceLru)
            }.Select(s => new object[] { s });
        }

        [Theory]
        [MemberData(nameof(Classes))]
        public async Task AnEntityOfATableThatNowDeclaresItsPrimaryKeyCanBeUpdatedByThatKeyAsync(Type type)
        {
            await using var db = fx.GetDbContext();

            var updated = await (Task<(int First, int Second)>)updateMethod.MakeGenericMethod(type).Invoke(null, [db])!;

            updated.First.Should().Be(1, "an update by the primary key changes the one row");
            updated.Second.Should().Be(1);
        }

        private static async Task<(int First, int Second)> UpdateByKeyAsync<T>(DbContext db) where T : class, new()
        {
            await db.BeginTransactionAsync();

            try
            {
                await db.ExecuteAsync("SET LOCAL session_replication_role = replica");

                var first = new T();
                var second = new T();
                PocoRowFiller.Fill(first);
                PocoRowFiller.Fill(second);

                var firstId = Convert.ToInt64(await db.InsertWithIdentityAsync(first), CultureInfo.InvariantCulture);
                await db.InsertWithIdentityAsync(second);

                var key = typeof(T).GetProperty("Id")!;
                var parameter = Expression.Parameter(typeof(T), "t");

                var byId = Expression.Lambda<Func<T, bool>>(
                    Expression.Equal(Expression.Property(parameter, key),
                        Expression.Constant(Convert.ChangeType(firstId, key.PropertyType, CultureInfo.InvariantCulture),
                            key.PropertyType)),
                    parameter);

                var row = await db.GetTable<T>().Where(byId).FirstAsync();

                var updatedFirst = await db.UpdateAsync(row);
                var updatedAgain = await db.UpdateAsync(row);

                return (updatedFirst, updatedAgain);
            }
            finally
            {
                await db.RollbackTransactionAsync();
            }
        }
    }
}