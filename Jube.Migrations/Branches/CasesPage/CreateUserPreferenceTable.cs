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

namespace Jube.Migrations.Branches.CasesPage
{
    using FluentMigrator;

    [Migration(2026112010300000)]
    public class CreateUserPreferenceTable : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        CREATE TABLE IF NOT EXISTS public."UserPreference"
                        (
                            "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
                            "TenantRegistryId" integer NOT NULL,
                            "UserName" text NOT NULL,
                            "Key" text NOT NULL,
                            "Json" jsonb,
                            "CreatedDate" timestamp without time zone,
                            "UpdatedDate" timestamp without time zone,
                            CONSTRAINT "PK_UserPreference" PRIMARY KEY ("Id")
                        );

                        CREATE UNIQUE INDEX IF NOT EXISTS "IX_UserPreference_TenantRegistryId_UserName_Key" ON public."UserPreference" ("TenantRegistryId", "UserName", "Key");

                        COMMENT ON TABLE public."UserPreference" IS 'One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots. Each user reads and writes only their own rows, and a row is replaced in place when the setting is saved again.';
                        COMMENT ON COLUMN public."UserPreference"."Id" IS 'Server-assigned identifier of the preference row.';
                        COMMENT ON COLUMN public."UserPreference"."TenantRegistryId" IS 'The tenant the user belonged to when the preference was saved. A user never sees a preference saved under another tenant.';
                        COMMENT ON COLUMN public."UserPreference"."UserName" IS 'The name of the signed in user who owns the preference, assigned by the server and never taken from the request.';
                        COMMENT ON COLUMN public."UserPreference"."Key" IS 'The name of the setting. Only the keys the application knows are accepted, currently hotkeySlots for the commands pinned to keyboard slots and paletteRecents for the commands most recently run from the command palette.';
                        COMMENT ON COLUMN public."UserPreference"."Json" IS 'The value of the setting as JSON, at most 20,000 characters. Postgres may reorder the keys of an object when it stores it.';
                        COMMENT ON COLUMN public."UserPreference"."CreatedDate" IS 'When the preference was first saved, in UTC.';
                        COMMENT ON COLUMN public."UserPreference"."UpdatedDate" IS 'When the preference was last saved, in UTC.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
