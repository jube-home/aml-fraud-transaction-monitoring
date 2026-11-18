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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class CaseDecisionRequest
    {
        [Column][PrimaryKey][Identity][Key(0)] public long Id { get; set; }
        [Column][NotNull][Key(1)] public Guid Guid { get; set; }
        [Column][NotNull][Key(2)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(3)] public int CaseId { get; set; }
        [Column][NotNull][Key(4)] public short KindId { get; set; }
        [Column][NotNull][Key(5)] public short StateId { get; set; }
        [Column][DataType(DataType.BinaryJson)][NotNull][Key(6)] public string PayloadJson { get; set; }
        [Column][DataType(DataType.BinaryJson)][Nullable][Key(7)] public string FingerprintJson { get; set; }
        [Column][NotNull][Key(8)] public string Requester { get; set; }
        [Column][Nullable][Key(9)] public long? ProcessInstanceId { get; set; }
        [Column][Nullable][Key(10)] public string DecidedUser { get; set; }
        [Column][Nullable][Key(11)] public DateTime? DecidedDate { get; set; }
        [Column][Nullable][Key(12)] public string DecisionReason { get; set; }
        [Column][Nullable][Key(13)] public string ErrorCode { get; set; }
        [Column][NotNull][Key(14)] public DateTime CreatedDate { get; set; }
        [Column][Nullable][Key(15)] public DateTime? UpdatedDate { get; set; }
        [Column][Nullable][Key(17)] public DateTime? ExpiresDate { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(16)]
        public Case Case { get; set; }
    }
}
