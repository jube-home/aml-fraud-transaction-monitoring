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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Npgsql;
using Xunit;

namespace Jube.Test.ArchiveWrites
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyUpsertTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<Guid> guids = [];

        private async Task<Guid> ArchiveAsync(params ArchiveKey[] keys)
        {
            var guid = Guid.NewGuid();
            guids.Add(guid);
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new Archive
            {
                Json = "{\"payload\":{\"a\":1}}", EntityAnalysisModelInstanceEntryGuid = guid, EntryKeyValue = "E1",
                ResponseElevation = 1, ActivationRuleCount = 1, CreatedDate = DateTime.UtcNow.AddDays(-1),
                ReferenceDate = DateTime.UtcNow.AddDays(-1)
            });

            foreach (var key in keys)
            {
                key.EntityAnalysisModelInstanceEntryGuid = guid;
                key.Version = 1;
                await dbContext.InsertAsync(key);
            }

            return guid;
        }

        private static ArchiveKey Key(string name, string? text = null, byte type = 5, double? number = null,
            long? number64 = null)
        {
            return new ArchiveKey
            {
                ProcessingTypeId = type, Key = name, KeyValueString = text, KeyValueFloat = number,
                KeyValueLong = number64
            };
        }

        private async Task<List<ArchiveKey>> LiveAsync(Guid guid)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ArchiveKey
                .Where(k => k.EntityAnalysisModelInstanceEntryGuid == guid && k.Deleted == 0)
                .OrderBy(k => k.Key).ThenBy(k => k.ProcessingTypeId).ToListAsync();
        }

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var guid in guids)
            {
                var keyIds = await dbContext.ArchiveKey.Where(k => k.EntityAnalysisModelInstanceEntryGuid == guid)
                    .Select(k => k.Id).ToListAsync();

                await dbContext.ArchiveKeyVersion.Where(v => keyIds.Contains(v.ArchiveKeyId)).DeleteAsync();
                await dbContext.ArchiveKey.Where(k => k.EntityAnalysisModelInstanceEntryGuid == guid).DeleteAsync();
                await dbContext.Archive.Where(a => a.EntityAnalysisModelInstanceEntryGuid == guid).DeleteAsync();
            }
        }

        [Fact]
        public async Task AReprocessingStyleReplaceOfANonRequestKindUpsertsOnTheUniqueIndexAndLeavesNoDuplicateAsync()
        {
            var guid = await ArchiveAsync(Key("Volume", number: 1.5), Key("Gone", "x"));
            await using var dbContext = fx.GetDbContext();

            await new ArchiveKeyRepository(dbContext).ReplaceAsync(guid,
                [
                    Key("Volume", number: 2.5), Key("Volume", number: 3.5), Key("Fresh", number: 9),
                    Key("Fresh", number: 8)
                ],
                77);

            var live = await LiveAsync(guid);

            live.Select(k => (k.Key, k.KeyValueFloat, k.Version)).Should().Equal(("Fresh", 8d, 1), ("Volume", 3.5, 2));
            live.Should().OnlyContain(k => k.EntityAnalysisModelsReprocessingRuleInstanceId == 77);
        }

        [Fact]
        public async Task AKeyDroppedByAReplaceIsRevivedForAnyKindWhenItReturnsAsync()
        {
            var guid = await ArchiveAsync(Key("Volume", number: 1.5), Key("Other", number: 2));
            await using var dbContext = fx.GetDbContext();
            var repository = new ArchiveKeyRepository(dbContext);

            await repository.ReplaceAsync(guid, [Key("Other", number: 2)], 77);
            (await LiveAsync(guid)).Select(k => k.Key).Should().Equal("Other");

            await repository.ReplaceAsync(guid, [Key("Other", number: 2), Key("Volume", number: 4.5)], 78);

            var live = await LiveAsync(guid);
            live.Select(k => (k.Key, k.KeyValueFloat)).Should().Equal(("Other", 2d), ("Volume", 4.5));
            live.Single(k => k.Key == "Volume").Version.Should().Be(2);

            (await dbContext.ArchiveKey.CountAsync(k =>
                    k.EntityAnalysisModelInstanceEntryGuid == guid && k.Deleted == 1))
                .Should().Be(0);
        }

        [Fact]
        public async Task UpsertingAKeyThatExistsCorrectsItOnlyWhenTheValueDiffersAndNeverDuplicatesItAsync()
        {
            var guid = await ArchiveAsync(Key("Volume", number: 1.5));
            await using var dbContext = fx.GetDbContext();
            var repository = new ArchiveKeyRepository(dbContext);

            var stored = (await LiveAsync(guid)).Single();

            var unchanged = For(1.5);
            var first = For(5.5);
            var again = For(6.5);

            await repository.UpsertAsync([unchanged]);
            (await LiveAsync(guid)).Single().Version.Should().Be(1);

            await repository.UpsertAsync([first, again]);

            var live = (await LiveAsync(guid)).Should().ContainSingle().Subject;
            live.Id.Should().Be(stored.Id);
            live.KeyValueFloat.Should().Be(6.5);
            live.Version.Should().Be(2);

            return;

            ArchiveKey For(double value)
            {
                var key = Key("Volume", number: value);
                key.EntityAnalysisModelInstanceEntryGuid = guid;

                return key;
            }
        }

        [Fact]
        public async Task TheUniqueIndexRefusesASecondLiveRowOfAnyKindButAllowsADeletedOneAsync()
        {
            var guid = await ArchiveAsync(Key("Volume", number: 1.5, type: 6));
            await using var dbContext = fx.GetDbContext();

            var second = Key("Volume", number: 2.5, type: 6);
            second.EntityAnalysisModelInstanceEntryGuid = guid;

            // ReSharper disable once AccessToDisposedClosure
            var refused = async () => await dbContext.InsertAsync(second);

            (await refused.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("23505");

            second.Deleted = 1;
            await dbContext.InsertAsync(second);

            var sibling = Key("Volume", number: 2.5, type: 5);
            sibling.EntityAnalysisModelInstanceEntryGuid = guid;
            await dbContext.InsertAsync(sibling);

            (await LiveAsync(guid)).Should().HaveCount(2);
        }

        [Fact]
        public async Task ALookupOfATtlCounterFieldFindsItsKeyAndNotAnAbstractionRuleOfTheSameNameAsync()
        {
            var guid = await ArchiveAsync(Key("Shared", number: 2.25), Key("Shared", number64: 7, type: 13));
            await using var dbContext = fx.GetDbContext();

            var ttl = ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, Guid.NewGuid(), "Shared",
                null, true, null);

            var rule = ArchiveKeyField.Of(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, Guid.NewGuid(),
                "Shared", null, true, null);

            ttl.ProcessingTypeId.Should().Be(13);

            var found = await CountAsync(dbContext, guid, new ArchiveKeyPredicate(ttl.Name, ttl.ProcessingTypeId,
                ttl.Column, ArchiveKeyLookupOperator.Equal, 7L));

            found.Should().Be(1);

            (await CountAsync(dbContext, guid, new ArchiveKeyPredicate(rule.Name, rule.ProcessingTypeId, rule.Column,
                ArchiveKeyLookupOperator.Equal, 2.25))).Should().Be(1);

            (await CountAsync(dbContext, guid, new ArchiveKeyPredicate(ttl.Name, ttl.ProcessingTypeId, ttl.Column,
                ArchiveKeyLookupOperator.Equal, 2L))).Should().Be(0);
        }

        private static Task<int> CountAsync(Data.Context.DbContext dbContext, Guid guid,
            ArchiveKeyPredicate predicate)
        {
            var parameters = new List<DataParameter>();

            var where = predicate.Condition("k", value =>
            {
                var name = "p" + parameters.Count;
                parameters.Add(new DataParameter(name, value));

                return "@" + name;
            });

            parameters.Add(new DataParameter("guid", guid, DataType.Guid));

            return dbContext.ExecuteAsync<int>(
                "select count(*)::integer from \"ArchiveKey\" k where k.\"EntityAnalysisModelInstanceEntryGuid\" = @guid and " +
                where,
                CancellationToken.None, [.. parameters]);
        }
    }
}