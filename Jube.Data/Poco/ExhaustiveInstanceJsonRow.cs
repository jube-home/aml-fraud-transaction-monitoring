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
using Jube.Data.Repository.Interfaces;
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [PrimaryKeyConstraint("PK_ExhaustiveInstanceJsonRow")]
    [ForeignKeyConstraint("FK_EIJsonRow_Store", ["ExhaustiveInstanceJsonId"], "ExhaustiveInstanceJson", ["Id"])]
    [TableIndex("IX_EIJsonRow_StoreId_Guid", ["ExhaustiveInstanceJsonId", "EntityAnalysisModelInstanceEntryGuid"])]
    public class ExhaustiveInstanceJsonRow : IDatasetRow
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column("ExhaustiveInstanceJsonId", Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Key(1)]
        public int DatasetId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [NotNull]
        [Key(2)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }

        [Column(Order = 4)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(3)]
        public string Json { get; set; }
    }
}