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
    public class ProcessDecisionLog
    {
        [Column][PrimaryKey][Identity][Key(0)] public long Id { get; set; }
        [Column][NotNull][Key(1)] public int TenantRegistryId { get; set; }
        [Column][Nullable][Key(2)] public int? CaseId { get; set; }
        [Column][Nullable][Key(3)] public string CaseKeyValue { get; set; }
        [Column][Nullable][Key(4)] public long? ProcessInstanceId { get; set; }
        [Column][Nullable][Key(5)] public string EngineInstanceId { get; set; }
        [Column][Nullable][Key(6)] public string StepKey { get; set; }
        [Column][NotNull][Key(7)] public string DecisionKey { get; set; }
        [Column][NotNull][Key(8)] public int DefinitionVersion { get; set; }
        [Column][DataType(DataType.BinaryJson)][NotNull][Key(9)] public string InputsJson { get; set; }
        [Column][DataType(DataType.BinaryJson)][NotNull][Key(10)] public string OutputsJson { get; set; }
        [Column][DataType(DataType.BinaryJson)][NotNull][Key(11)] public string MatchedRuleIdsJson { get; set; }
        [Column][Nullable][Key(12)] public string EvaluatedUser { get; set; }
        [Column][NotNull][Key(13)] public DateTime EvaluatedDate { get; set; }
        [Column][Nullable][Key(14)] public string EngineDecisionInstanceId { get; set; }
        [Column][Nullable][Key(15)] public DateTime? EngineDeletedDate { get; set; }
        [Column][NotNull][Key(16)] public int EngineDeleteAttempts { get; set; }
        [Column][Nullable][Key(17)] public string EngineDeleteReason { get; set; }
        [Column][Nullable][Key(18)] public DateTime? EngineDeleteLastAttemptDate { get; set; }
        [Column][NotNull][Key(19)] public DateTime CreatedDate { get; set; }
        [Column][Nullable][Key(20)] public byte? Deleted { get; set; }
        [Column][Nullable][Key(21)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(22)] public string DeletedUser { get; set; }
    }
}
