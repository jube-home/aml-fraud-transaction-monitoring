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

    public static class PlatformData
    {
        public static void AddThePlatformHoldSwitch(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "PlatformHold" ("Guid", "Held", "Version", "CreatedDate", "CreatedUser")
                                  VALUES (gen_random_uuid(), false, 0, now() at time zone 'utc', 'Administrator');
                                  """);
        }

        public static void GiveEveryTenantAWorkingCalendar(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "WorkingCalendar" ("Guid", "TenantRegistryId", "TimeZoneId", "CreatedUser", "CreatedDate", "DefaultTemplateGuid")
                                  SELECT md5('jube-default:' || t."Id" || ':0:' || d."Guid")::uuid, t."Id", d."TimeZoneId", 'Administrator', now() at time zone 'utc', d."Guid"
                                  FROM "TenantRegistry" t
                                  CROSS JOIN "DefaultWorkingCalendar" d
                                  WHERE d."Key" = 'Standard'
                                    AND NOT EXISTS (SELECT 1 FROM "WorkingCalendar" c WHERE c."TenantRegistryId" = t."Id");

                                  INSERT INTO "WorkingCalendarDay" ("WorkingCalendarId", "DayOfWeekId", "StartMinute", "EndMinute")
                                  SELECT c."Id", d."DayOfWeekId", d."StartMinute", d."EndMinute"
                                  FROM "WorkingCalendar" c
                                  JOIN "DefaultWorkingCalendar" t ON t."Guid" = c."DefaultTemplateGuid"
                                  JOIN "DefaultWorkingCalendarDay" d ON d."DefaultWorkingCalendarId" = t."Id" AND d."Deleted" = 0
                                  WHERE NOT EXISTS (SELECT 1 FROM "WorkingCalendarDay" x WHERE x."WorkingCalendarId" = c."Id");

                                  UPDATE "WorkingCalendar" c
                                  SET "DefaultTemplateGuid" = t."Guid"
                                  FROM "DefaultWorkingCalendar" t
                                  WHERE t."Key" = 'Standard' AND c."DefaultTemplateGuid" IS NULL AND c."Deleted" = 0;

                                  INSERT INTO "DefaultProvision" ("Guid", "TenantRegistryId", "DefaultAreaId", "ProvisionedDate", "ProvisionedUser", "Generation", "Version", "CreatedDate", "CreatedUser", "Deleted")
                                  SELECT md5('jube-default:DefaultProvision:' || t."Id" || ':4')::uuid, t."Id", 4, now() at time zone 'utc', 'Administrator', 0, 1, now() at time zone 'utc', 'Administrator', 0
                                  FROM "TenantRegistry" t
                                  WHERE EXISTS (SELECT 1 FROM "WorkingCalendar" c WHERE c."TenantRegistryId" = t."Id" AND c."Deleted" = 0)
                                    AND NOT EXISTS (SELECT 1 FROM "DefaultProvision" p WHERE p."TenantRegistryId" = t."Id" AND p."DefaultAreaId" = 4 AND p."Deleted" = 0);
                                  """);
        }

        public static void WorkOutBusyWorkerThreads(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "DotNetRuntimeMetric" SET "ThreadPoolWorkerThreadsBusy" = "ThreadPoolWorkerThreadsMax" - "ThreadPoolWorkerThreadsAvailable" WHERE "ThreadPoolWorkerThreadsMax" IS NOT NULL AND "ThreadPoolWorkerThreadsAvailable" IS NOT NULL;
                                  """);
        }
    }
}
