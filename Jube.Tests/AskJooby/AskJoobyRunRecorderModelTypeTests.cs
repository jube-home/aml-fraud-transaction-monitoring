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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class AskJoobyRunRecorderModelTypeTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private int tenant;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            tenant = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Rec{Guid.NewGuid():N}"[..40], Active = 1, Locked = 0, Deleted = 0,
                Landlord = 0, Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var runIds = dbContext.AskJoobyRun.Where(w => w.TenantRegistryId == tenant).Select(s => (int?)s.Id);

            await dbContext.AskJoobyRerankCall.Where(w => runIds.Contains(w.AskJoobyRunId)).DeleteAsync();
            await dbContext.AskJoobyRun.Where(w => w.TenantRegistryId == tenant).DeleteAsync();
            await dbContext.TenantRegistry.Where(w => w.Id == tenant).DeleteAsync();
        }

        private AskJoobyRunRecorder Recorder(DbContext dbContext)
        {
            return new AskJoobyRunRecorder(new AskJoobyRunRepository(dbContext),
                new AskJoobyToolCallRepository(dbContext), new AskJoobyModelCallRepository(dbContext),
                new AskJoobyEmbeddingCallRepository(dbContext), new AskJoobyRerankCallRepository(dbContext),
                new AskJoobyWebSearchCallRepository(dbContext), new AskJoobyOpenCorporatesCallRepository(dbContext),
                null, tenant, DatabaseFixture.Prefix);
        }

        [Theory]
        [InlineData("qwen/qwen3-reranker-0.6b", AskJoobyModelType.Qwen3Reranker06B)]
        [InlineData("bge-reranker-v2-m3", AskJoobyModelType.BgeRerankerV2M3)]
        public async Task ARerankCallRecordsTheModelTypeOfItsModelNameAsync(string model, AskJoobyModelType expected)
        {
            await using var dbContext = fx.GetDbContext();
            var recorder = Recorder(dbContext);
            var run = await recorder.StartRunAsync("general", 0, null, "ask");

            await recorder.RecordRerankCallAsync(run, model, 3, null, 1);

            var runId = int.Parse(run, CultureInfo.InvariantCulture);
            var call = await dbContext.AskJoobyRerankCall.SingleAsync(w => w.AskJoobyRunId == runId);
            call.ModelTypeId.Should().Be((byte)expected);
        }
    }
}