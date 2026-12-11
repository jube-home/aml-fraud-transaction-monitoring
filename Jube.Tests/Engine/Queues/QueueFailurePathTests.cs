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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.TaskStarters.Case;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class QueueFailurePathTests(DatabaseFixture fx)
    {
        private Jube.DynamicEnvironment.DynamicEnvironment Environment()
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString
            });
        }

        private static async Task CorruptHeadAsync<T>(RespMessageQueue<T> queue, RespMessageQueueOwner owner)
        {
            var database = TestRespMessageQueues.Database;
            var listKey = $"Mq:{{{owner.TenantRegistryId}:{owner.EntityAnalysisModelGuid:N}}}:{queue.Name}";
            var id = (await database.ListGetByIndexAsync(listKey, 0)).ToString();
            byte[] garbage = [0xc1, 0xc1];
            await database.StringSetAsync($"{listKey}:Body:{id}", garbage);
        }

        private static CreateCase NewCase(Guid entry)
        {
            return new CreateCase
            {
                EntityAnalysisModelInstanceEntryGuid = entry,
                CaseWorkflowGuid = Guid.NewGuid(),
                CaseWorkflowStatusGuid = Guid.NewGuid(),
                CaseKey = "AccountId",
                CaseKeyValue = entry.ToString("N"),
                Json = "{}"
            };
        }

        private CaseQueueWork CaseWork()
        {
            return new CaseQueueWork(Environment(), new JsonSerializationHelper(),
                QueueProbe.DeadLetters(fx.ConnectionString), TestLog.NoOp);
        }

        private async Task<List<short>> ReasonsAsync(RespMessageQueueOwner owner)
        {
            await using var dbContext = fx.GetDbContext();

            return await QueueProbe.DeadLetterReasonsAsync(dbContext, owner.TenantRegistryId);
        }

        [RespFact]
        public async Task AnUnreadableCaseMessageIsDeadLetteredAndAcknowledgedAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Queue<CreateCase>(RespMessageQueueName.Case, owner);
            await queue.EnqueueAsync(owner, NewCase(Guid.NewGuid()), CancellationToken.None);
            await CorruptHeadAsync(queue, owner);

            await QueueProbe.RunUntilAsync(queue, 1, CaseWork().ProcessAsync,
                async () => (await ReasonsAsync(owner)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));

            (await ReasonsAsync(owner)).Should().Equal((short)RespMessageQueueDeadLetterReason.Undeserialisable);
        }

        [RespFact]
        public async Task AnUnreadableArchiveMessageIsDeadLetteredAndAcknowledgedAsync()
        {
            var owner = QueueProbe.NewOwner();
            var queue = TestRespMessageQueues.Archive(owner);
            await queue.EnqueueAsync(owner, new EntityAnalysisModelInstanceEntryPayload(), CancellationToken.None);
            await CorruptHeadAsync(queue, owner);
            var work = new ArchiveQueueWork(Environment(), new JsonSerializationHelper(),
                TestRespMessageQueues.Queue<CreateCase>(RespMessageQueueName.Case, owner),
                QueueProbe.DeadLetters(fx.ConnectionString), _ => null!, TestLog.NoOp);

            await QueueProbe.RunUntilAsync(queue, 10, work.ProcessAsync,
                async () => (await ReasonsAsync(owner)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));

            (await ReasonsAsync(owner)).Should().Equal((short)RespMessageQueueDeadLetterReason.Undeserialisable);
        }

        [RespFact]
        public async Task ACaseTheDatabaseCanNeverAcceptIsDeadLetteredAndTheQueueMovesOnAsync()
        {
            var owner = QueueProbe.NewOwner();
            var entry = Guid.NewGuid();
            var name = $"case_reject_{Guid.NewGuid():N}";
            var queue = TestRespMessageQueues.Queue<CreateCase>(RespMessageQueueName.Case, owner);
            await queue.EnqueueAsync(owner, NewCase(entry), CancellationToken.None);
            await using var dbContext = fx.GetDbContext();
            await dbContext.ExecuteAsync(
                $"CREATE FUNCTION \"{name}\"() RETURNS trigger LANGUAGE plpgsql AS " +
                "$$ BEGIN RAISE EXCEPTION 'rejected' USING ERRCODE = '23514'; END $$; " +
                $"CREATE TRIGGER \"{name}\" BEFORE INSERT ON \"Case\" FOR EACH ROW " +
                $"WHEN (NEW.\"EntityAnalysisModelInstanceEntryGuid\" = '{entry}') EXECUTE FUNCTION \"{name}\"()");

            try
            {
                await QueueProbe.RunUntilAsync(queue, 1, CaseWork().ProcessAsync,
                    async () => (await ReasonsAsync(owner)).Count > 0 && await QueueProbe.SettledAsync(queue, owner));
            }
            finally
            {
                await dbContext.ExecuteAsync($"DROP TRIGGER \"{name}\" ON \"Case\"; DROP FUNCTION \"{name}\"()");
            }

            (await ReasonsAsync(owner)).Should().Equal((short)RespMessageQueueDeadLetterReason.IntegrityViolation);
        }
    }
}
