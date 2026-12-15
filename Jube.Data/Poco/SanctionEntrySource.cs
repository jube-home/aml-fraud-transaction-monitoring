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

using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A sanction list source: where it is fetched from, how it is delimited, and which columns carry the screened string and the reference.")]
    [PrimaryKeyConstraint("PK_SanctionEntrySource")]
    public class SanctionEntrySource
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
        [Nullable]
        [Key(1)]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(2)]
        public byte? Severity { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string DirectoryLocation { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public char? Delimiter { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string MultiPartStringIndex { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? ReferenceIndex { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public byte? EnableDirectoryLocation { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public byte? EnableHttpLocation { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string HttpLocation { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(10)]
        public byte? Skip { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Zero based column holding other names of the same entity, separated by AliasSeparator. Each alias is loaded as its own sanction entry with the same reference as the entity. Null when the file has no alias column.")]
        [Key(11)]
        public short? AliasIndex { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The text that separates the aliases inside the AliasIndex column, for example a semicolon. Defaults to a semicolon when AliasIndex is set and this is null.")]
        [Key(12)]
        public string AliasSeparator { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("Zero based column to filter rows on, for example the entity type. Null loads every row.")]
        [Key(13)]
        public short? FilterIndex { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Comma separated values of the FilterIndex column that are loaded, compared ignoring case. Rows with any other value are not loaded, and entries previously loaded for them are removed at the next load. Null or empty loads every row.")]
        [Key(14)]
        public string FilterValues { get; set; }
    }
}