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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Models;
    using RespMessageQueue.Models;

    public static class RespMessageQueueEach
    {
        public static async Task ProcessAsync<T>(RespMessageQueueName queue, RespMessageQueueBatch<T> batch,
            RespMessageQueueDeadLetterWriter deadLetters, Func<T, CancellationToken, Task> work,
            Func<T, Guid?> entryGuid, CancellationToken token = default)
        {
            if (batch.Unreadable.Count > 0)
            {
                await deadLetters.WriteAsync(queue, batch.Owner, RespMessageQueueDeadLetterReason.Undeserialisable,
                    [.. batch.Unreadable.Select(body => (body, (Guid?)null))], null, token).ConfigureAwait(false);
            }

            var readableBodies = batch.Bodies
                .Where(body => !batch.Unreadable.Any(unreadable => ReferenceEquals(unreadable, body)));

            foreach (var (item, body) in batch.Items.Zip(readableBodies))
            {
                token.ThrowIfCancellationRequested();

                try
                {
                    await work(item, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (RespMessageQueueFailure.IsPermanent(ex))
                {
                    await deadLetters.WriteAsync(queue, batch.Owner,
                            RespMessageQueueFailure.Reason(ex).GetValueOrDefault(), [(body, entryGuid(item))], ex,
                            token)
                        .ConfigureAwait(false);
                }
            }
        }
    }
}
