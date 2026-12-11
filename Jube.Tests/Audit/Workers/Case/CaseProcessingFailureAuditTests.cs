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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Helpers;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Audit.Workers.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseProcessingFailureAuditTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private WorkersCaseWorkflowSeed seed = null!;
        private WorkersCaseWorkflow workflow = null!;

        public async Task InitializeAsync()
        {
            seed = await WorkersCaseWorkflowSeed.CreateAsync(fx);
            workflow = await seed.AddWorkflowAsync(3);
        }

        public async Task DisposeAsync()
        {
            await seed.DisposeAsync();
        }

        [Fact]
        public async Task ARejectedInsertIsLoggedAndSwallowedByDefaultAndThrownWhenRequestedAsync()
        {
            var entry = Guid.NewGuid();
            var name = $"wp3_case_reject_{Guid.NewGuid():N}";
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                "$$ BEGIN RAISE EXCEPTION 'rejected' USING ERRCODE = '23514'; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"Case\" FOR EACH ROW " +
                $"WHEN (NEW.\"EntityAnalysisModelInstanceEntryGuid\" = '{entry}') EXECUTE FUNCTION \"{name}\"()");
            var log = new TestLog();
            var createCase = seed.NewCreateCase(entry, workflow, 0, "ZzTestWp3E1");

            try
            {
                var swallowing = () => WorkersCaseRun.CreateAsync(fx, createCase, log);
                await swallowing.Should().NotThrowAsync();
                var errorsAfterSwallowed = log.Entries.Where(e => e.Level == "ERROR").ToList();

                var throwing = () => WorkersCaseRun.CreateAsync(fx, createCase, log, true);
                var thrown = (await throwing.Should().ThrowAsync<Exception>()).Which;

                errorsAfterSwallowed.Should().ContainSingle().Which.Message.Should()
                    .StartWith("Case Creation: error processing payload");
                RespMessageQueueFailure.SqlState(thrown).Should().Be("23514");
                (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3E1")).Should().BeEmpty();
            }
            finally
            {
                await dbContext.ExecuteAsync($"DROP TRIGGER \"{name}\" ON \"Case\"; DROP FUNCTION \"{name}\"()");
            }
        }
    }
}
