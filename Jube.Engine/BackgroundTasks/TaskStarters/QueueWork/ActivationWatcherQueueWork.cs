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

namespace Jube.Engine.BackgroundTasks.TaskStarters.QueueWork
{
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Context;
    using Data.Poco;
    using Data.Repository;
    using Helpers;
    using log4net;
    using RespMessageQueue.Models;

    public class ActivationWatcherQueueWork(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        RespMessageQueueDeadLetterWriter deadLetters,
        ILog log)
    {
        public Task ProcessAsync(RespMessageQueueBatch<ActivationWatcher> batch, CancellationToken token = default)
        {
            return RespMessageQueueEach.ProcessAsync(RespMessageQueueName.ActivationWatcher, batch, deadLetters,
                InsertAsync, _ => null, token);
        }

        private async Task InsertAsync(ActivationWatcher activationWatcher, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log, 0);

            await new ActivationWatcherRepository(dbContext).InsertUnlessPresentAsync(activationWatcher, token)
                .ConfigureAwait(false);
        }
    }
}
