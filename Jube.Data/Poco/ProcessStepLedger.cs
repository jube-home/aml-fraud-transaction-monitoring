/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class ProcessStepLedger
    {
        [Column][PrimaryKey][Identity][Key(0)] public long Id { get; set; }
        [Column][NotNull][Key(1)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(2)] public string ExternalTaskId { get; set; }
        [Column][NotNull][Key(3)] public string Topic { get; set; }
        [Column][NotNull][Key(4)] public string ProcessInstanceId { get; set; }
        [Column][NotNull][Key(5)] public string DefinitionKey { get; set; }
        [Column][Nullable][Key(6)] public string ActivityId { get; set; }
        [Column][Nullable][Key(7)] public string BusinessKey { get; set; }
        [Column][NotNull][Key(8)] public short StatusId { get; set; }
        [Column][NotNull][Key(9)] public int Attempts { get; set; }
        [Column][Nullable][Key(10)] public string ResultJson { get; set; }
        [Column][Nullable][Key(11)] public string ErrorCode { get; set; }
        [Column][Nullable][Key(12)] public string Message { get; set; }
        [Column][Nullable][Key(13)] public string WorkerId { get; set; }
        [Column][NotNull][Key(14)] public DateTime StartedDate { get; set; }
        [Column][Nullable][Key(15)] public DateTime? FinishedDate { get; set; }
        [Column][Nullable][Key(16)] public DateTime? AcknowledgedDate { get; set; }
    }
}
