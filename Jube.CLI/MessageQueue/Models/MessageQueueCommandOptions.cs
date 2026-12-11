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

namespace Jube.CLI.MessageQueue.Models
{
    using Jube.Engine.Helpers.Models;
    using Jube.RespMessageQueue.Models;

    public sealed class MessageQueueCommandOptions
    {
        public bool SetAside { get; set; }
        public string? ConnectionString { get; set; }
        public string? RespConnectionString { get; set; }
        public int? TenantRegistryId { get; set; }
        public Guid? EntityAnalysisModelGuid { get; set; }
        public RespMessageQueueName? Queue { get; set; }
        public RespMessageQueueDeadLetterReason? Reason { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public int? Messages { get; set; }
    }
}
