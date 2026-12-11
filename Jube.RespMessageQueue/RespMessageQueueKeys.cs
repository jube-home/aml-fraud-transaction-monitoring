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

using Jube.RespMessageQueue.Models;

namespace Jube.RespMessageQueue
{
    public static class RespMessageQueueKeys
    {
        public const string ProcessingSet = "Mq:Processing";
        private const string ProcessingSegment = ":Processing:";

        public static string List(RespMessageQueueOwner owner, RespMessageQueueName name)
        {
            return owner.EntityAnalysisModelGuid is { } modelGuid
                ? $"Mq:{{{owner.TenantRegistryId}:{modelGuid:N}}}:{name}"
                : $"Mq:{{{owner.TenantRegistryId}}}:{name}";
        }

        public static string Body(string listKey, string messageId)
        {
            return $"{listKey}:Body:{messageId}";
        }

        public static string Processing(string listKey, Guid consumerId, Guid batchGuid)
        {
            return $"{listKey}{ProcessingSegment}{consumerId:N}:{batchGuid:N}";
        }

        public static string Consumer(Guid consumerId)
        {
            return $"Mq:Consumer:{consumerId:N}";
        }

        public static bool TryParseProcessing(string processingKey, out string listKey, out Guid consumerId)
        {
            listKey = string.Empty;
            consumerId = Guid.Empty;

            var at = processingKey.IndexOf(ProcessingSegment, StringComparison.Ordinal);

            if (at < 0)
            {
                return false;
            }

            var tail = processingKey[(at + ProcessingSegment.Length)..].Split(':');

            if (tail.Length != 2 || !Guid.TryParseExact(tail[0], "N", out consumerId))
            {
                return false;
            }

            listKey = processingKey[..at];

            return true;
        }
    }
}
