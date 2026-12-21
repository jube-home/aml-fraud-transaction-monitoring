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

namespace Jube.Test.CommandLine.MessageQueue
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Jube.CLI.MessageQueue;
    using Jube.CLI.MessageQueue.Models;
    using Jube.Data.Context;
    using Jube.Data.Poco;
    using Jube.Data.Repository;
    using Jube.Engine.Helpers.Models;
    using Jube.Engine.Helpers.RespMessageQueueSerialization;
    using Jube.RespMessageQueue.Models;
    using Jube.Test.Infrastructure.ModelScaffolding;
    using MessagePack;

    public static class MessageQueueDeadLetterSeed
    {
        public static byte[] Body<T>(T message)
        {
            return MessagePackSerializer.Serialize(message, RespMessageQueueResolver.Options(true));
        }

        public static async Task WriteAsync(ModelScaffoldFixture fixture, RespMessageQueueName queue,
            RespMessageQueueOwner owner, RespMessageQueueDeadLetterReason reason, params byte[][] bodies)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                fixture.Engine.Environment.AppSettings("ConnectionString"), fixture.Engine.Log, 0);

            await new RespMessageQueueDeadLetterRepository(dbContext).BulkCopyAsync([
                .. bodies.Select(body =>
                    new RespMessageQueueDeadLetter
                    {
                        DeadLetterGuid = Guid.NewGuid(),
                        TenantRegistryId = owner.TenantRegistryId,
                        EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid,
                        QueueId = (short)queue,
                        ReasonId = (short)reason,
                        Body = body,
                        CreatedDate = DateTime.UtcNow
                    })
            ]);
        }

        public static async Task<List<short>> ReasonsAsync(ModelScaffoldFixture fixture, RespMessageQueueName queue,
            RespMessageQueueOwner owner)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                fixture.Engine.Environment.AppSettings("ConnectionString"), fixture.Engine.Log, 0);
            var repository = new RespMessageQueueDeadLetterRepository(dbContext);

            var guids = await repository.ListDeadLetterGuidsAsync(owner.TenantRegistryId,
                owner.EntityAnalysisModelGuid, (short)queue, null, DateTime.UtcNow.AddDays(-1),
                DateTime.UtcNow.AddDays(1));

            return [.. (await repository.ListByDeadLetterGuidsAsync([.. guids])).Select(s => s.ReasonId!.Value)];
        }

        public static MessageQueueCommandOptions Options(RespMessageQueueName queue, RespMessageQueueOwner owner,
            RespMessageQueueDeadLetterReason? reason = null, int? messages = null)
        {
            return new MessageQueueCommandOptions
            {
                SetAside = messages != null,
                Queue = queue,
                TenantRegistryId = owner.TenantRegistryId,
                EntityAnalysisModelGuid = owner.EntityAnalysisModelGuid,
                Reason = reason,
                From = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(-1), DateTimeKind.Unspecified),
                To = DateTime.SpecifyKind(DateTime.UtcNow.AddHours(1), DateTimeKind.Unspecified),
                Messages = messages
            };
        }

        public static async Task<MessageQueueReplayResult> ReplayAsync(ModelScaffoldFixture fixture,
            MessageQueueCommandOptions options)
        {
            using var connection = Jube.Engine.Helpers.RespMessageQueueConnectionFactory.Create(
                fixture.Engine.CacheService, fixture.Engine.Environment, fixture.Engine.Log);

            return await new MessageQueueReplayCommand(fixture.Engine.Environment, connection, fixture.Engine.Log,
                TextWriter.Null).ExecuteAsync(options, CancellationToken.None);
        }

        public static async Task<int> SetAsideAsync(ModelScaffoldFixture fixture, MessageQueueCommandOptions options)
        {
            using var connection = Jube.Engine.Helpers.RespMessageQueueConnectionFactory.Create(
                fixture.Engine.CacheService, fixture.Engine.Environment, fixture.Engine.Log);

            return await new MessageQueueSetAsideCommand(fixture.Engine.Environment, connection, fixture.Engine.Log,
                TextWriter.Null).ExecuteAsync(options, CancellationToken.None);
        }
    }
}