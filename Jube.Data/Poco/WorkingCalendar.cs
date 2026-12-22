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
        "The working calendar of one tenant, one row per tenant: the time zone in which working hours are read. A process step that declares its due time in working hours (the jube.dueBusiness property) counts only the time inside the working days and holidays recorded against this calendar. A tenant with no row uses Monday to Friday 09:00 to 17:00 UTC with no holidays.")]
    [PrimaryKeyConstraint("PK_WorkingCalendar")]
    [TableIndex("UX_WorkingCalendar_Tenant", ["TenantRegistryId"], Unique = true, Predicate = "\"Deleted\" = 0")]
    public class WorkingCalendar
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
        [ColumnComment("The stable identifier of the calendar.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the calendar belongs to. A tenant has at most one.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment(
            "The IANA time zone name, such as Europe/London, in which the working day start and end times and the holidays are read. Daylight saving changes follow the zone.")]
        [Key(3)]
        public string TimeZoneId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The user who first saved the calendar, or null for the seeded default.")]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the calendar was first saved, in UTC.")]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The user who last saved the calendar.")]
        [Key(6)]
        public string UpdatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the calendar was last saved, in UTC.")]
        [Key(7)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(8)]
        public byte Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.")]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(11)]
        public int? ImportId { get; set; }

        [Column(Order = 13)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment(
            "The Guid of the DefaultWorkingCalendar template this calendar was provisioned from, or adopted as. Non-null means the working hours of the calendar are the platform default until a person changes them; NULL means a person created the calendar and the default was never applied to it. Never changed by editing the calendar and never shown in the form.")]
        [Key(12)]
        public Guid? DefaultTemplateGuid { get; set; }
    }
}