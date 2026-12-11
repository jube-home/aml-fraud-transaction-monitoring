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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Query.GetLastArchiveJsonByEntityAnalysisModelIdAndCaseKeyValueQuery;
using Jube.Test.Audit.Features.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Features.Cases
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class LastArchiveByCaseKeyQueryTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Key = "AccountId";
        private const string Value = "ZzTestAcc1";
        private readonly CaseHarness harness = new(fx);

        public Task InitializeAsync() => Task.CompletedTask;

        public Task DisposeAsync() => harness.CleanupAsync();

        private static ArchiveKeyPredicate Predicate(string key, string value)
        {
            return ArchiveKeyPredicate.RequestXPath(key, ArchiveKeyValueColumn.String, value);
        }

        private static JObject Payload(string key, string value)
        {
            return new JObject { [key] = value };
        }

        [Fact]
        public async Task TheNewestArchiveRowForTheCaseKeyIsReturnedWithItsEntryGuidAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await harness.CreateModelAsync(dbContext, fx.Seed.UserWithPermission);
            await harness.CreateArchiveJsonAsync(dbContext, modelId, Payload(Key, Value), "old",
                new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
            var newest = await harness.CreateArchiveJsonAsync(dbContext, modelId, Payload(Key, Value), "new",
                new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

            var found = await new GetLastArchiveJsonByEntityAnalysisModelIdAndCaseKeyValueQuery(dbContext)
                .ExecuteAsync(modelId, Predicate(Key, Value));

            found.Should().NotBeNull();
            found!.Value.EntityAnalysisModelInstanceEntryGuid.Should().Be(newest.EntryGuid);
            JObject.Parse(found.Value.Json)["marker"]!.Value<string>().Should().Be("new");
        }

        [Fact]
        public async Task TheLookupIsScopedToTheModelTheKeyNameAndTheKeyValueAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await harness.CreateModelAsync(dbContext, fx.Seed.UserWithPermission);
            var otherModelId = await harness.CreateModelAsync(dbContext, fx.Seed.UserWithPermission);
            var mine = await harness.CreateArchiveJsonAsync(dbContext, modelId, Payload(Key, Value), "mine",
                DateTime.UtcNow);
            await harness.CreateArchiveJsonAsync(dbContext, otherModelId, Payload(Key, Value), "theirs",
                DateTime.UtcNow);
            var query = new GetLastArchiveJsonByEntityAnalysisModelIdAndCaseKeyValueQuery(dbContext);

            var forModel = await query.ExecuteAsync(modelId, Predicate(Key, Value));
            var noSuchValue = await query.ExecuteAsync(modelId, Predicate(Key, "ZzTestNoSuch"));
            var otherKey = await query.ExecuteAsync(modelId, Predicate("IP", Value));

            forModel!.Value.EntityAnalysisModelInstanceEntryGuid.Should().Be(mine.EntryGuid);
            noSuchValue.Should().BeNull();
            otherKey.Should().BeNull();
        }

        [Fact]
        public async Task WhenALaterWrittenRowCarriesAnEarlierCreatedDateTheLaterDateWinsAsOnMasterAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await harness.CreateModelAsync(dbContext, fx.Seed.UserWithPermission);
            var laterDate = await harness.CreateArchiveJsonAsync(dbContext, modelId, Payload(Key, Value),
                "earlier-id-later-date", new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));
            await harness.CreateArchiveJsonAsync(dbContext, modelId, Payload(Key, Value),
                "larger-id-earlier-date", new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            var found = await new GetLastArchiveJsonByEntityAnalysisModelIdAndCaseKeyValueQuery(dbContext)
                .ExecuteAsync(modelId, Predicate(Key, Value));

            found!.Value.EntityAnalysisModelInstanceEntryGuid.Should().Be(laterDate.EntryGuid);
        }
    }
}
