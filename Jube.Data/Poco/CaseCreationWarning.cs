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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One row per case creation stage that ran slower than its warning threshold, naming the workflow and the case key. Written only on breach.")]
    [PrimaryKeyConstraint("PK_CaseCreationWarning")]
    [TableIndex("IX_CaseCreationWarning_CaseKeyValue_Trgm", ["(lower(\"CaseKeyValue\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_CaseCreationWarning_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_CaseCreationWarning_OccurredDate", ["OccurredDate"])]
    [TableIndex("IX_CaseCreationWarning_StageId", ["StageId"])]
    [TableIndex("IX_CaseCreationWarning_TenantRegistryId", ["TenantRegistryId"])]
    public class CaseCreationWarning
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? OccurredDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string CaseKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(6)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Stage of case creation the counter or warning belongs to. 1=Existing case priority lookup, 2=Workflow status lookup and persist, 3=Notification, 4=HTTP endpoint.")]
        [Key(7)]
        public int? StageId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(8)]
        public string Destination { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? DurationMicroseconds { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string Instance { get; set; }
    }
}