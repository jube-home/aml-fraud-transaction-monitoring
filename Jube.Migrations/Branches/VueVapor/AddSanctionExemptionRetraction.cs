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


namespace Jube.Migrations.Branches.VueVapor
{
    using FluentMigrator;

    [Migration(2026112415000000)]
    public class AddSanctionExemptionRetraction : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        ALTER TABLE public."SanctionExemption" ADD COLUMN IF NOT EXISTS "RetractedUser" character varying NULL;
                        ALTER TABLE public."SanctionExemption" ADD COLUMN IF NOT EXISTS "RetractedDate" timestamp without time zone NULL;
                        UPDATE public."SanctionExemption" SET "RetractedUser" = "DecidedUser", "RetractedDate" = "DecidedDate", "DecidedUser" = NULL, "DecidedDate" = NULL, "DecisionNote" = NULL WHERE "StateId" = 4 AND "RetractedUser" IS NULL;
                        COMMENT ON COLUMN public."SanctionExemption"."DecidedUser" IS 'Who approved or rejected it. Never overwritten by a retraction, so an approved exemption that is later retracted still says who approved it. Null while it is undecided.';
                        COMMENT ON COLUMN public."SanctionExemption"."RetractedUser" IS 'Who retracted it, whether it was still pending or already approved. Null while it has not been retracted.';
                        COMMENT ON COLUMN public."SanctionExemption"."RetractedDate" IS 'When it was retracted (UTC). Null while it has not been retracted.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
