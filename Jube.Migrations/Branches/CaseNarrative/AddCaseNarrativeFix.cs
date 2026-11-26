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

namespace Jube.Migrations.Branches.CaseNarrative
{
    using FluentMigrator;

    [Migration(2026112120000000)]
    public class AddCaseNarrativeFix : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        ALTER TABLE public."CaseNote" ADD COLUMN IF NOT EXISTS "FixedUser" text NULL;
                        ALTER TABLE public."CaseNote" ADD COLUMN IF NOT EXISTS "FixedDate" timestamp without time zone NULL;

                        CREATE UNIQUE INDEX IF NOT EXISTS "IX_CaseNote_CaseId_Fixed" ON public."CaseNote" ("CaseId") WHERE "FixedDate" IS NOT NULL;

                        COMMENT ON COLUMN public."CaseNote"."FixedUser" IS
                        'The person who approved and fixed this Narrative version. Null when the version is not fixed and for every other kind of note. A fixed Narrative is stepped over by the narrative job before any new version is considered, and is the Narrative the regulatory report uses.';
                        COMMENT ON COLUMN public."CaseNote"."FixedDate" IS
                        'When this Narrative version was fixed, in UTC. Null when the version is not fixed. At most one version of a case is fixed at a time, enforced by a partial unique index on CaseId.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
