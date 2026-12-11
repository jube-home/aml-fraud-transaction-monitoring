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
    [TableComment("Tokens ignored when matching sanction strings, such as corporate suffixes, grouped by category.")]
    [PrimaryKeyConstraint("PK_SanctionStopToken")]
    [TableIndex("IX_SanctionStopToken_Token", ["Token"], Unique = true)]
    public class SanctionStopToken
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
        [ColumnType("character varying(64)")]
        [NotNull]
        [Key(1)]
        public string Token { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public byte? CategoryId { get; set; }
    }
}