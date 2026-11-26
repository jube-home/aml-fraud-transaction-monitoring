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

    [Migration(2026112519000000)]
    public class AddUserRegistryTotpEnrolmentCodeIssuedDate : Migration
    {
        public override void Up()
        {
            Alter.Table("UserRegistry")
                .AddColumn("TotpEnrolmentCodeIssuedDate").AsDateTime().Nullable();

            Execute.Sql("""
                        COMMENT ON COLUMN public."UserRegistry"."TotpEnrolmentCodeIssuedDate" IS 'When the single use enrolment code was issued. The code, and with it a pending authenticator secret, stops working once MfaTotpEnrolmentCodeLifetimeHours have passed. Cleared when the authenticator is confirmed. Null when no code is outstanding.';
                        COMMENT ON COLUMN public."UserRegistry"."TotpEnrolmentCodeHash" IS 'SHA-256 of the single use enrolment code an administrator issued so that this user can set up an authenticator app. Kept while the set up is pending, so that a user who did not finish can start again with the same code, and cleared in the statement that confirms the authenticator. Null when no code is outstanding, in which case set up is refused.';
                        UPDATE public."UserRegistry" SET "TotpEnrolmentCodeIssuedDate" = now() AT TIME ZONE 'utc' WHERE "TotpEnrolmentCodeHash" IS NOT NULL;
                        UPDATE public."UserRegistry" SET "TotpSecret" = NULL, "TotpLastAcceptedStep" = NULL WHERE "TotpEnrolledDate" IS NULL AND "TotpSecret" IS NOT NULL AND "TotpEnrolmentCodeHash" IS NULL;
                        """);
        }

        public override void Down()
        {
        }
    }
}
