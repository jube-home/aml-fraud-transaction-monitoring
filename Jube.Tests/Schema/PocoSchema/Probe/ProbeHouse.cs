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

#nullable disable

using System;
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Probe
{
    [Table(Schema = ProbeDatabase.Schema, Name = "Probe")]
    [TableComment("the probe")]
    [PrimaryKeyConstraint("PK_Probe")]
    [TableIndex("IX_Probe_Name", ["Name"])]
    public class ProbeHouse
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("the id")]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnDefault("'x'")]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        public string Note { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        public double? Amount { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("uuid")]
        [NotNull]
        public Guid RowGuid { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        public short Flag { get; set; }

        [Column(Order = 8)]
        [ColumnType("jsonb")]
        [DataType(DataType.BinaryJson)]
        [Nullable]
        public string Payload { get; set; }
    }
}