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
    [TableComment("One translated interface string, keyed by LanguageStringKey within a language.")]
    [PrimaryKeyConstraint("PK_LanguageString")]
    [ForeignKeyConstraint("FK_LanguageString_LanguageId_Language_Id", ["LanguageId"], "Language", ["Id"])]
    [TableIndex("IX_LanguageString_LanguageId", ["LanguageId"])]
    public class LanguageString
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
        public string LanguageStringKey { get; set; }

        [Column("LanguageString", Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Text { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("Foreign key to Language.Id, not an enumeration. Join to Language for the name.")]
        [Key(3)]
        public int? LanguageId { get; set; }

        [Association(ThisKey = "LanguageId", OtherKey = "Id", CanBeNull = true)]
        [Key(4)]
        public Language Language { get; set; }
    }
}
