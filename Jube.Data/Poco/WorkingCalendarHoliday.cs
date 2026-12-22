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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "A whole day on which a working calendar does not work, whatever the weekday. The date is a local calendar date in the time zone of the calendar.")]
    [PrimaryKeyConstraint("PK_WorkingCalendarHoliday")]
    [TableIndex("UX_WorkingCalendarHoliday_Calendar_Date", ["WorkingCalendarId", "HolidayDate"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class WorkingCalendarHoliday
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
        [ColumnComment("The working calendar the holiday belongs to.")]
        [Key(1)]
        public int WorkingCalendarId { get; set; }

        [Column(DataType = DataType.Date, Order = 3)]
        [ColumnType("date")]
        [NotNull]
        [ColumnComment("The local calendar date, in the calendar's time zone, on which nobody works.")]
        [Key(2)]
        public DateTime HolidayDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("What the holiday is called, such as Christmas Day. For people only.")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(4)]
        public byte Deleted { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(5)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(6)]
        public string DeletedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(7)]
        public int? ImportId { get; set; }
    }
}