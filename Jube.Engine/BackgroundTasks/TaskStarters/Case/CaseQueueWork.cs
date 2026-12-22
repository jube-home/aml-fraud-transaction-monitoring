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

namespace Jube.Engine.BackgroundTasks.TaskStarters.Case
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using EntityAnalysisModelInvoke.Models.CaseManagement;
    using Helpers;
    using Helpers.Models;
    using log4net;
    using RespMessageQueue.Models;

    public class CaseQueueWork(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        JsonSerializationHelper jsonSerializationHelper,
        RespMessageQueueDeadLetterWriter deadLetters,
        ILog log)
    {
        public async Task ProcessAsync(RespMessageQueueBatch<CreateCase> batch, CancellationToken token = default)
        {
            if (batch.Unreadable.Count > 0)
            {
                await deadLetters.WriteAsync(RespMessageQueueName.Case, batch.Owner,
                    RespMessageQueueDeadLetterReason.Undeserialisable,
                    [.. batch.Unreadable.Select(body => (body, (Guid?)null))], null, token).ConfigureAwait(false);
            }

            var readableBodies = batch.Bodies
                .Where(body => !batch.Unreadable.Any(unreadable => ReferenceEquals(unreadable, body)));

            foreach (var (createCase, body) in batch.Items.Zip(readableBodies))
            {
                try
                {
                    await CaseProcessing.CreateAsync(dynamicEnvironment, createCase, log, jsonSerializationHelper,
                        throwOnFailure: true, token: token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RespMessageQueueFailure.IsPermanent(ex))
                {
                    await deadLetters.WriteAsync(RespMessageQueueName.Case, batch.Owner,
                            RespMessageQueueFailure.Reason(ex).GetValueOrDefault(),
                            [(body, createCase.EntityAnalysisModelInstanceEntryGuid)], ex, token)
                        .ConfigureAwait(false);
                }
            }
        }
    }
}