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

    [Migration(2026112412160000)]
    public class AddUserRegistryTotpEnrolmentCodeHash : Migration
    {
        public override void Up()
        {
            Alter.Table("UserRegistry")
                .AddColumn("TotpEnrolmentCodeHash").AsString().Nullable();

            Execute.Sql("""
                        COMMENT ON COLUMN public."UserRegistry"."TotpEnrolmentCodeHash" IS 'SHA-256 of the single use enrolment code an administrator issued so that this user can set up an authenticator app. Cleared in the statement that stores the pending secret. Null when no code is outstanding, in which case set up is refused.';
                        UPDATE public."UserRegistry" SET "TotpSecret" = NULL, "TotpLastAcceptedStep" = NULL WHERE "TotpEnrolledDate" IS NULL AND "TotpSecret" IS NOT NULL;
                        """);
        }

        public override void Down()
        {
        }
    }
}
