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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The whole of one model's synchronised configuration as the engine holds it, written per instance, which is how what a running engine actually believes can be compared with what the database says.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelEngineSnapshot")]
    [TableIndex("IX_EntityAnalysisModelEngineSnapshot_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelEngineSnapshot_Instance_EntityAnalysisMod",
        ["Instance", "EntityAnalysisModelId"], Unique = true)]
    [TableIndex("IX_EntityAnalysisModelEngineSnapshot_TenantRegistryId_EntityAna",
        ["TenantRegistryId", "EntityAnalysisModelId"])]
    public class EntityAnalysisModelEngineSnapshot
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
        [ColumnType("text")]
        [NotNull]
        [Key(1)]
        public string Instance { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [Key(3)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [NotNull]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string Json { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(6)]
        public byte Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(8)]
        public string DeletedUser { get; set; }
    }
}