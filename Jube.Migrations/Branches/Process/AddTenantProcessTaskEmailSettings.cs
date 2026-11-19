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
    [Migration(2026111906000000)]
    public class AddTenantProcessTaskEmailSettings : Migration
    {
        public override void Up()
        {
            foreach (var table in new[] { "TenantRegistry", "TenantRegistryVersion" })
            {
                Execute.Sql($"""
                             ALTER TABLE public."{table}" ADD COLUMN IF NOT EXISTS "ProcessTaskEmailModeId" smallint NULL DEFAULT 0;
                             ALTER TABLE public."{table}" ADD COLUMN IF NOT EXISTS "ProcessTaskEmailLanguageId" smallint NULL DEFAULT 0;
                             COMMENT ON COLUMN public."{table}"."ProcessTaskEmailModeId" IS 'Landlord-set. Enumeration (ProcessTaskEmailMode): 0 or null use the installation setting (the ProcessTaskEmail Environment Variable), 1 email people in this Tenant about process tasks waiting for them or overdue, 2 never email them.';
                             COMMENT ON COLUMN public."{table}"."ProcessTaskEmailLanguageId" IS 'Landlord-set. Enumeration (ProcessTaskEmailLanguage): the language of the process task emails sent to people in this Tenant. 0 or null use the installation setting (the ProcessTaskEmailLanguage Environment Variable), 1 English, 2 Polish, 3 Arabic, 4 Georgian, 5 Indonesian, 6 Swedish, 7 Urdu, 8 Hindi, 9 French.';
                             """);
            }
        }

        public override void Down()
        {
        }
    }
}
