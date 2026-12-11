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
using Jube.Data.Repository.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.Engine.Helpers;
using Jube.RespMessageQueue;
using Jube.RespMessageQueue.Models;
using Jube.Test.Infrastructure.ModelScaffolding;

namespace Jube.Test.Engine.Archiving
{
    public sealed class ArchiveQueueRun : IAsyncDisposable
    {
        public ArchiveQueueRun(ModelScaffoldFixture fixture, ModelScaffold scaffold, List<Guid> guids)
        {
            var environment = fixture.Engine.Environment;
            var log = fixture.Engine.Log;

            Scaffold = scaffold;
            Guids = guids;
            Owner = new RespMessageQueueOwner(scaffold.TenantRegistryId, scaffold.ModelGuid);
            Connection = RespMessageQueueConnectionFactory.Create(fixture.Engine.CacheService, environment, log);
            Queue = new RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>(RespMessageQueueName.Archive,
                Connection, () => [Owner]);
            Cases = new RespMessageQueue<CreateCase>(RespMessageQueueName.Case, Connection, () => [Owner]);

            var queueOwner = new EntityAnalysisModelQueueOwner
            {
                Id = scaffold.ModelId,
                Guid = scaffold.ModelGuid,
                TenantRegistryId = scaffold.TenantRegistryId
            };

            Work = new ArchiveQueueWork(environment, new JsonSerializationHelper(), Cases,
                new RespMessageQueueDeadLetterWriter(environment, () => [queueOwner], log),
                _ => fixture.Engine.FindActiveModel(scaffold.ModelGuid)!, log);
        }

        public ModelScaffold Scaffold { get; }
        public List<Guid> Guids { get; }
        public RespMessageQueueOwner Owner { get; }
        public RespMessageQueueConnection Connection { get; }
        public RespMessageQueue<EntityAnalysisModelInstanceEntryPayload> Queue { get; }
        public RespMessageQueue<CreateCase> Cases { get; }
        public ArchiveQueueWork Work { get; }

        public async Task<RespMessageQueueBatch<EntityAnalysisModelInstanceEntryPayload>> TakeAsync(int maximum)
        {
            var batch = await Queue.TryDequeueAsync(Owner, maximum, CancellationToken.None);
            batch.Unreadable.Should().BeEmpty();

            return batch;
        }

        public ValueTask DisposeAsync()
        {
            Connection.Dispose();

            return ValueTask.CompletedTask;
        }
    }
}
