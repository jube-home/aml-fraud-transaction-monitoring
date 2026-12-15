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
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The template of the working calendar the platform ships: the time zone and, in DefaultWorkingCalendarDay, the working hours that are copied into WorkingCalendar when a tenant is given its default working calendar. Global, so it holds no tenant, and written only when the database is migrated. A tenant has at most one live working calendar, so there is one template.")]
    [PrimaryKeyConstraint("PK_DefaultWorkingCalendar")]
    [TableIndex("UX_DefaultWorkingCalendar_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_DefaultWorkingCalendar_Key", ["Key"], Unique = true)]
    public class DefaultWorkingCalendar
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment(
            "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("A readable name that never changes, such as Standard.")]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The IANA time zone name the copy takes, such as UTC. A reset leaves the time zone of a tenant alone, because it is a fact about the tenant.")]
        [Key(3)]
        public string TimeZoneId { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(4)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.")]
        [Key(6)]
        public byte Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the template was withdrawn, in UTC.")]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the template.")]
        [Key(8)]
        public string DeletedUser { get; set; }
    }
}