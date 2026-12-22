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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class DefaultWorkingCalendarTemplateSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateDefaultWorkingCalendar(migration);
            CreateDefaultWorkingCalendarDay(migration);
        }

        public static void AlterTables(Migration migration)
        {
            migration.Alter.Table("WorkingCalendar")
                .AddColumn("DefaultTemplateGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "WorkingCalendar", "DefaultTemplateGuid",
                "The Guid of the DefaultWorkingCalendar template this calendar was provisioned from, or adopted as. Non-null means the working hours of the calendar are the platform default until a person changes them; NULL means a person created the calendar and the default was never applied to it. Never changed by editing the calendar and never shown in the form.");
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_DefaultWorkingCalendarDay_DefaultWorkingCalendarId")
                .FromTable("DefaultWorkingCalendarDay").ForeignColumn("DefaultWorkingCalendarId")
                .ToTable("DefaultWorkingCalendar").PrimaryColumn("Id");
        }

        private static void CreateDefaultWorkingCalendar(Migration migration)
        {
            migration.Create.Table("DefaultWorkingCalendar")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("TimeZoneId").AsString(100).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("UX_DefaultWorkingCalendar_Guid").OnTable("DefaultWorkingCalendar").OnColumn("Guid")
                .Ascending().WithOptions().Unique();
            migration.Create.Index("UX_DefaultWorkingCalendar_Key").OnTable("DefaultWorkingCalendar").OnColumn("Key")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "DefaultWorkingCalendar",
                "The template of the working calendar the platform ships: the time zone and, in DefaultWorkingCalendarDay, the working hours that are copied into WorkingCalendar when a tenant is given its default working calendar. Global, so it holds no tenant, and written only when the database is migrated. A tenant has at most one live working calendar, so there is one template.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "Guid",
                "The stable identity of the template, the same on every install: the md5 of the template table name and Key as a Guid, written as a literal in the seed.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "Key",
                "A readable name that never changes, such as Standard.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "TimeZoneId",
                "The IANA time zone name the copy takes, such as UTC. A reset leaves the time zone of a tenant alone, because it is a fact about the tenant.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "Deleted",
                "0 while the template is shipped, 1 once it has been withdrawn. A withdrawn template is not copied.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "DeletedDate",
                "When the template was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendar", "DeletedUser", "Who withdrew the template.");
        }

        private static void CreateDefaultWorkingCalendarDay(Migration migration)
        {
            migration.Create.Table("DefaultWorkingCalendarDay")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("DefaultWorkingCalendarId").AsInt32().NotNullable()
                .WithColumn("DayOfWeekId").AsInt16().NotNullable()
                .WithColumn("StartMinute").AsInt16().NotNullable()
                .WithColumn("EndMinute").AsInt16().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(255).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_DefaultWorkingCalendarDay_CalendarId").OnTable("DefaultWorkingCalendarDay")
                .OnColumn("DefaultWorkingCalendarId").Ascending();

            SchemaComment.OnTable(migration, "DefaultWorkingCalendarDay",
                "One working period of one weekday of the template working calendar, copied into WorkingCalendarDay. Global, written only when the database is migrated.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "DefaultWorkingCalendarId",
                "The template calendar the period belongs to.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "DayOfWeekId",
                "The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "StartMinute",
                "When the period starts, in minutes after local midnight, 0 to 1439. 540 is 09:00.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "EndMinute",
                "When the period ends, in minutes after local midnight, 1 to 1440 and after the start. 1020 is 17:00.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "CreatedDate",
                "UTC. When the template row was written by the migration.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "CreatedUser",
                "Always Administrator: templates are product data.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "Deleted",
                "0 while the period is shipped, 1 once it has been withdrawn.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "DeletedDate",
                "When the period was withdrawn, in UTC.");
            SchemaComment.OnColumn(migration, "DefaultWorkingCalendarDay", "DeletedUser", "Who withdrew the period.");
        }
    }
}