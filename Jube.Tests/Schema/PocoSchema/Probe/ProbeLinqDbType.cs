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
using LinqToDB;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Probe
{
    [Table(Schema = ProbeDatabase.Schema, Name = "Probe")]
    public class ProbeLinqDbType
    {
        [Column(DbType = "integer")]
        [PrimaryKey]
        [Identity]
        public int Id { get; set; }

        [Column(DbType = "character varying(255)")]
        public string Name { get; set; }

        [Column(DbType = "text")] [Nullable] public string Note { get; set; }

        [Column(DbType = "double precision")]
        [Nullable]
        public double? Amount { get; set; }

        [Column(DbType = "timestamp without time zone")]
        public DateTime CreatedDate { get; set; }

        [Column(DbType = "uuid")] public Guid RowGuid { get; set; }

        [Column(DbType = "smallint")]
        [NotNull]
        public short Flag { get; set; }

        [Column(DbType = "jsonb")]
        [DataType(DataType.BinaryJson)]
        [Nullable]
        public string Payload { get; set; }
    }
}