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
        "One working period of one weekday in a working calendar. A weekday with no row is not a working day, and a weekday may have several rows, for example a morning and an afternoon either side of a break.")]
    [PrimaryKeyConstraint("PK_WorkingCalendarDay")]
    [TableIndex("IX_WorkingCalendarDay_Calendar", ["WorkingCalendarId"])]
    public class WorkingCalendarDay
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
        [ColumnComment("The working calendar the period belongs to.")]
        [Key(1)]
        public int WorkingCalendarId { get; set; }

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
        [ColumnComment(
            "When the period starts, in minutes after local midnight in the calendar's time zone, 0 to 1439. 540 is 09:00.")]
        [Key(3)]
        public short StartMinute { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "When the period ends, in minutes after local midnight in the calendar's time zone, 1 to 1440 and after the start. 1020 is 17:00.")]
        [Key(4)]
        public short EndMinute { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(5)]
        public byte Deleted { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(7)]
        public string DeletedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(8)]
        public int? ImportId { get; set; }
    }
}