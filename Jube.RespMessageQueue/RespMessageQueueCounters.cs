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

using System.Collections.Concurrent;
using Jube.RespMessageQueue.Models;

namespace Jube.RespMessageQueue
{
    public sealed class RespMessageQueueCounters
    {
        private readonly ConcurrentDictionary<(RespMessageQueueOwner Owner, RespMessageQueueName Name),
            RespMessageQueueCount> counts = new();

        public void Enqueued(RespMessageQueueOwner owner, RespMessageQueueName name, long messages)
        {
            Add(new RespMessageQueueCount(owner, name, messages, 0, 0, 0));
        }

        public void Processed(RespMessageQueueOwner owner, RespMessageQueueName name, long messages)
        {
            Add(new RespMessageQueueCount(owner, name, 0, messages, 0, 0));
        }

        public void Requeued(RespMessageQueueOwner owner, RespMessageQueueName name, long messages)
        {
            Add(new RespMessageQueueCount(owner, name, 0, 0, messages, 0));
        }

        public void DeadLettered(RespMessageQueueOwner owner, RespMessageQueueName name, long messages)
        {
            Add(new RespMessageQueueCount(owner, name, 0, 0, 0, messages));
        }

        public IReadOnlyList<RespMessageQueueCount> Drain()
        {
            var drained = new List<RespMessageQueueCount>();

            foreach (var key in counts.Keys)
            {
                if (counts.TryRemove(key, out var count))
                {
                    drained.Add(count);
                }
            }

            return drained;
        }

        private void Add(RespMessageQueueCount added)
        {
            counts.AddOrUpdate((added.Owner, added.Name), added, (_, current) => current with
            {
                Enqueued = current.Enqueued + added.Enqueued,
                Processed = current.Processed + added.Processed,
                Requeued = current.Requeued + added.Requeued,
                DeadLettered = current.DeadLettered + added.DeadLettered
            });
        }
    }
}
