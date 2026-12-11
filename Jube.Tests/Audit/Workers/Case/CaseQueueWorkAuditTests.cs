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
using Jube.Engine.BackgroundTasks.TaskStarters.Case;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.Helpers.Models;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.RespMessageQueue.Models;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Engine.Queues;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Workers.Case
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseQueueWorkAuditTests(DatabaseFixture fx) : IAsyncLifetime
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

        private CaseQueueWork Work(TestLog? log = null) => new(WorkersCaseRun.Environment(fx),
            WorkersCaseRun.Serialization, QueueProbe.DeadLetters(fx.ConnectionString), log ?? TestLog.NoOp);

        private async Task<List<RespMessageQueueDeadLetter>> DeadLettersAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.GetTable<RespMessageQueueDeadLetter>()
                .Where(d => d.TenantRegistryId == owner.TenantRegistryId).ToListAsync();
        }

        [RespFact]
        public async Task ACaseCommittedByAHostThatDiesBeforeAcknowledgingIsNotDuplicatedOrDeadLetteredAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            var log = new TestLog();
            var work = Work(log);

            await WorkersAbandonedHost.RedeliverAsync(RespMessageQueueName.Case, owner,
                seed.NewCreateCase(entry, workflow, 0, "ZzTestWp3Q1"), work.ProcessAsync);

            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Q1")).Should().ContainSingle()
                .Which.EntityAnalysisModelInstanceEntryGuid.Should().Be(entry);
            (await DeadLettersAsync(owner)).Should().BeEmpty();
            log.Entries.Should().Contain(e => e.Level == "WARN" && e.Message.Contains("was delivered again"));
        }

        [RespFact]
        public async Task TwoConsumersOfOneCaseMessageCreateTheCaseInExactlyOneHostAsync()
        {
            var owner = QueueProbe.NewOwner();
            var work = Work();

            var batchesWithWork = await WorkersTwoConsumers.DrainOneMessageAsync(RespMessageQueueName.Case, owner,
                seed.NewCreateCase(Guid.NewGuid(), workflow, 0, "ZzTestWp3Q2"), 1, work.ProcessAsync);

            batchesWithWork.Should().Be(1);
            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Q2")).Should().ContainSingle();
            (await DeadLettersAsync(owner)).Should().BeEmpty();
        }

        [RespFact]
        public async Task APoisonCaseIsDeadLetteredWithItsEntryGuidAndTheGoodCasesAroundItAreCreatedAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<CreateCase>(RespMessageQueueName.Case, owner);
            var good1 = Guid.NewGuid();
            var poison = Guid.NewGuid();
            var good3 = Guid.NewGuid();
            await queue.EnqueueAsync(owner, seed.NewCreateCase(good1, workflow, 0, "ZzTestWp3Q31"),
                CancellationToken.None);
            await queue.EnqueueAsync(owner, seed.NewCreateCase(poison, workflow, 0, "ZzTestWp3Q32"),
                CancellationToken.None);
            await queue.EnqueueAsync(owner, seed.NewCreateCase(good3, workflow, 0, "ZzTestWp3Q33"),
                CancellationToken.None);
            var name = $"wp3_case_poison_{Guid.NewGuid():N}";
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                "$$ BEGIN RAISE EXCEPTION 'rejected' USING ERRCODE = '23514'; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"Case\" FOR EACH ROW " +
                $"WHEN (NEW.\"EntityAnalysisModelInstanceEntryGuid\" = '{poison}') EXECUTE FUNCTION \"{name}\"()");

            try
            {
                await QueueProbe.RunUntilAsync(queue, 1, Work().ProcessAsync,
                    async () => (await DeadLettersAsync(owner)).Count > 0 &&
                                await QueueProbe.SettledAsync(queue, owner));
            }
            finally
            {
                await dbContext.ExecuteAsync($"DROP TRIGGER \"{name}\" ON \"Case\"; DROP FUNCTION \"{name}\"()");
            }

            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Q31")).Should().ContainSingle();
            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Q33")).Should().ContainSingle();
            (await WorkersCaseRun.CasesAsync(fx, "ZzTestWp3Q32")).Should().BeEmpty();
            var deadLetter = (await DeadLettersAsync(owner)).Should().ContainSingle().Subject;
            deadLetter.ReasonId.Should().Be((short)RespMessageQueueDeadLetterReason.IntegrityViolation);
            deadLetter.SqlState.Should().Be("23514");
            deadLetter.EntityAnalysisModelInstanceEntryGuid.Should().Be(poison);
            MessagePackSerializer.Deserialize<CreateCase>(deadLetter.Body, RespMessageQueueResolver.Options(true))
                .CaseKeyValue.Should().Be("ZzTestWp3Q32");
        }
    }
}
