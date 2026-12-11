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

namespace Jube.Engine.EntityAnalysisModelInvoke.Models
{
    using System;
    using MessagePack;

    [MessagePackObject]
    public class AsyncInvokeMessage
    {
        [Key(0)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        [Key(1)]
        public int TenantRegistryId { get; init; }
        [Key(2)]
        public Guid EntityAnalysisModelGuid { get; init; }
        [Key(3)]
        public byte[] Request { get; init; }
        [Key(4)]
        public DateTime ReferenceDate { get; init; }
        [Key(5)]
        public DateTime CreatedDate { get; init; }
        [Key(6)]
        public bool IsSampled { get; init; }
        [Key(7)]
        public string RequestHash { get; init; }
        [Key(8)]
        public string IdempotencyKeyHash { get; init; }
        [Key(9)]
        public bool IdempotencyClaimed { get; init; }
    }
}
