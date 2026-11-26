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

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026111795000000)]
    public class CreateWorkingCalendar : Migration
    {
        public override void Up()
        {
            CreateCalendarTable();
            CreateDayTable();
            CreateHolidayTable();
            SeedDefaultCalendars();
        }

        public override void Down()
        {
        }

        private void CreateCalendarTable()
        {
            Create.Table("WorkingCalendar")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("TimeZoneId").AsString(100).NotNullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(200).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable();

            Create.Index("UX_WorkingCalendar_Tenant").OnTable("WorkingCalendar")
                .OnColumn("TenantRegistryId").Ascending().WithOptions().Unique();

            Execute.Sql("COMMENT ON TABLE public.\"WorkingCalendar\" IS "
                        + "'The working calendar of one tenant, one row per tenant: the time zone in which working "
                        + "hours are read. A process step that declares its due time in working hours (the "
                        + "jube.dueBusiness property) counts only the time inside the working days and holidays "
                        + "recorded against this calendar. A tenant with no row uses Monday to Friday 09:00 to 17:00 "
                        + "UTC with no holidays.'");

            Comment("WorkingCalendar", "Guid", "The stable identifier of the calendar.");
            Comment("WorkingCalendar", "TenantRegistryId", "The tenant the calendar belongs to. A tenant has at most one.");
            Comment("WorkingCalendar", "TimeZoneId", "The IANA time zone name, such as Europe/London, in which the working day start and end times and the holidays are read. Daylight saving changes follow the zone.");
            Comment("WorkingCalendar", "CreatedUser", "The user who first saved the calendar, or null for the seeded default.");
            Comment("WorkingCalendar", "CreatedDate", "When the calendar was first saved, in UTC.");
            Comment("WorkingCalendar", "UpdatedUser", "The user who last saved the calendar.");
            Comment("WorkingCalendar", "UpdatedDate", "When the calendar was last saved, in UTC.");
        }

        private void CreateDayTable()
        {
            Create.Table("WorkingCalendarDay")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("WorkingCalendarId").AsInt32().NotNullable()
                .WithColumn("DayOfWeekId").AsInt16().NotNullable()
                .WithColumn("StartMinute").AsInt16().NotNullable()
                .WithColumn("EndMinute").AsInt16().NotNullable();

            Create.Index("IX_WorkingCalendarDay_Calendar").OnTable("WorkingCalendarDay")
                .OnColumn("WorkingCalendarId").Ascending();

            Execute.Sql("COMMENT ON TABLE public.\"WorkingCalendarDay\" IS "
                        + "'One working period of one weekday in a working calendar. A weekday with no row is not a "
                        + "working day, and a weekday may have several rows, for example a morning and an afternoon "
                        + "either side of a break.'");

            Comment("WorkingCalendarDay", "WorkingCalendarId", "The working calendar the period belongs to.");
            Comment("WorkingCalendarDay", "DayOfWeekId", "The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.");
            Comment("WorkingCalendarDay", "StartMinute", "When the period starts, in minutes after local midnight in the calendar's time zone, 0 to 1439. 540 is 09:00.");
            Comment("WorkingCalendarDay", "EndMinute", "When the period ends, in minutes after local midnight in the calendar's time zone, 1 to 1440 and after the start. 1020 is 17:00.");
        }

        private void CreateHolidayTable()
        {
            Create.Table("WorkingCalendarHoliday")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("WorkingCalendarId").AsInt32().NotNullable()
                .WithColumn("HolidayDate").AsDate().NotNullable()
                .WithColumn("Name").AsString(200).NotNullable();

            Create.Index("UX_WorkingCalendarHoliday_Calendar_Date").OnTable("WorkingCalendarHoliday")
                .OnColumn("WorkingCalendarId").Ascending().OnColumn("HolidayDate").Ascending().WithOptions().Unique();

            Execute.Sql("COMMENT ON TABLE public.\"WorkingCalendarHoliday\" IS "
                        + "'A whole day on which a working calendar does not work, whatever the weekday. The date is a "
                        + "local calendar date in the time zone of the calendar.'");

            Comment("WorkingCalendarHoliday", "WorkingCalendarId", "The working calendar the holiday belongs to.");
            Comment("WorkingCalendarHoliday", "HolidayDate", "The local calendar date, in the calendar's time zone, on which nobody works.");
            Comment("WorkingCalendarHoliday", "Name", "What the holiday is called, such as Christmas Day. For people only.");
        }

        private void SeedDefaultCalendars()
        {
            Execute.Sql("""
                        INSERT INTO "WorkingCalendar" ("Guid", "TenantRegistryId", "TimeZoneId", "CreatedDate")
                        SELECT md5('jube-seed:WorkingCalendar:' || t."Id" || '/Default')::uuid, t."Id", 'UTC', now() at time zone 'utc'
                        FROM "TenantRegistry" t
                        WHERE NOT EXISTS (SELECT 1 FROM "WorkingCalendar" c WHERE c."TenantRegistryId" = t."Id");

                        INSERT INTO "WorkingCalendarDay" ("WorkingCalendarId", "DayOfWeekId", "StartMinute", "EndMinute")
                        SELECT c."Id", d.day, 540, 1020
                        FROM "WorkingCalendar" c CROSS JOIN (VALUES (1), (2), (3), (4), (5)) AS d(day)
                        WHERE NOT EXISTS (SELECT 1 FROM "WorkingCalendarDay" x WHERE x."WorkingCalendarId" = c."Id");
                        """);
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
