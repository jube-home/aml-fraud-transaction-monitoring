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
        "One working period of one weekday of the template working calendar, copied into WorkingCalendarDay. Global, written only when the database is migrated.")]
    [PrimaryKeyConstraint("PK_DefaultWorkingCalendarDay")]
    [ForeignKeyConstraint("FK_DefaultWorkingCalendarDay_DefaultWorkingCalendarId", ["DefaultWorkingCalendarId"],
        "DefaultWorkingCalendar", ["Id"])]
    [TableIndex("IX_DefaultWorkingCalendarDay_CalendarId", ["DefaultWorkingCalendarId"])]
    public class DefaultWorkingCalendarDay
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The template calendar the period belongs to.")]
        [Key(1)]
        public int DefaultWorkingCalendarId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.")]
        [Key(2)]
        public short DayOfWeekId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("When the period starts, in minutes after local midnight, 0 to 1439. 540 is 09:00.")]
        [Key(3)]
        public short StartMinute { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "When the period ends, in minutes after local midnight, 1 to 1440 and after the start. 1020 is 17:00.")]
        [Key(4)]
        public short EndMinute { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the template row was written by the migration.")]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("Always Administrator: templates are product data.")]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("0 while the period is shipped, 1 once it has been withdrawn.")]
        [Key(7)]
        public byte Deleted { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the period was withdrawn, in UTC.")]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("Who withdrew the period.")]
        [Key(9)]
        public string DeletedUser { get; set; }
    }
}