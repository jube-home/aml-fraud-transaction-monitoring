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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.ArchiveWrites
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyReprocessingKindsTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<Guid> guids = [];

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: guids);
        }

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

        private static ArchiveKey Key(ArchiveKeyProcessingType type, string name, string? text = null,
            long? number = null)
        {
            return new ArchiveKey
            {
                ProcessingTypeId = (byte)type, Key = name, KeyValueString = text, KeyValueLong = number
            };
        }

        private async Task<List<ArchiveKey>> LiveAsync(Guid guid)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ArchiveKey
                .Where(k => k.EntityAnalysisModelInstanceEntryGuid == guid && k.Deleted == 0)
                .OrderBy(k => k.ProcessingTypeId).ThenBy(k => k.Key).ToListAsync();
        }

        private async Task ReplaceAsync(Guid guid, params ArchiveKey[] keys)
        {
            await using var dbContext = fx.GetDbContext();
            await new ArchiveKeyRepository(dbContext).ReplaceAsync(guid, keys, 42);
        }

        [Fact]
        public async Task ReprocessingCorrectsTheTtlCounterAndHttpAdaptationKeysToTheValuesItEmitsAsync()
        {
            var guid = await ArchiveAsync(Key(ArchiveKeyProcessingType.TtlCounter, "Counter", number: 3),
                new ArchiveKey
                {
                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.HttpAdaptation, Key = "Adapt", KeyValueFloat = 0.1
                });
            var before = await LiveAsync(guid);

            await ReplaceAsync(guid, Key(ArchiveKeyProcessingType.TtlCounter, "Counter", number: 5),
                new ArchiveKey
                {
                    ProcessingTypeId = (byte)ArchiveKeyProcessingType.HttpAdaptation, Key = "Adapt", KeyValueFloat = 0.9
                });

            var after = await LiveAsync(guid);

            after.Select(k => k.Id).Should().Equal(before.Select(k => k.Id));
            after.Single(k => k.ProcessingTypeId == (byte)ArchiveKeyProcessingType.TtlCounter).KeyValueLong
                .Should().Be(5);
            after.Single(k => k.ProcessingTypeId == (byte)ArchiveKeyProcessingType.HttpAdaptation).KeyValueFloat
                .Should().Be(0.9);
            after.Should().OnlyContain(k => k.Version == 2);
        }

        [Fact]
        public async Task ReprocessingRetiresEveryKindItNoLongerEmitsIncludingTheTtlCounterAndHttpAdaptationAsync()
        {
            var guid = await ArchiveAsync(Key(ArchiveKeyProcessingType.Payload, "A", "1"),
                Key(ArchiveKeyProcessingType.Payload, "Gone", "x"),
                Key(ArchiveKeyProcessingType.AbstractionRule, "Rule"),
                Key(ArchiveKeyProcessingType.InlineFunction, "Fn", "1"),
                Key(ArchiveKeyProcessingType.ActivationRule, "Act"),
                Key(ArchiveKeyProcessingType.TtlCounter, "Counter", number: 3),
                Key(ArchiveKeyProcessingType.HttpAdaptation, "Adapt"));

            await ReplaceAsync(guid, Key(ArchiveKeyProcessingType.Payload, "A", "2"));

            var live = await LiveAsync(guid);

            live.Select(k => (ArchiveKeyProcessingType)k.ProcessingTypeId!.Value).Should()
                .BeEquivalentTo([ArchiveKeyProcessingType.Payload]);
            live.Single().KeyValueString.Should().Be("2");
        }

        [Fact]
        public async Task ARetiredTtlCounterOrHttpAdaptationKeyIsNotRevivedOrDuplicatedWhenReprocessedTwiceAsync()
        {
            var guid = await ArchiveAsync(Key(ArchiveKeyProcessingType.HttpAdaptation, "Adapt"),
                Key(ArchiveKeyProcessingType.TtlCounter, "Counter", number: 3));

            await ReplaceAsync(guid, Key(ArchiveKeyProcessingType.Payload, "A", "1"));
            await ReplaceAsync(guid, Key(ArchiveKeyProcessingType.Payload, "A", "1"));

            var live = await LiveAsync(guid);

            live.Count(k => k.ProcessingTypeId == (byte)ArchiveKeyProcessingType.HttpAdaptation).Should().Be(0);
            live.Count(k => k.ProcessingTypeId == (byte)ArchiveKeyProcessingType.TtlCounter).Should().Be(0);
        }
    }
}