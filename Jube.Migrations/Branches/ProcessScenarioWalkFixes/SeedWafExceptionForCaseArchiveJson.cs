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

namespace Jube.Migrations.Branches.ProcessScenarioWalkFixes
{
    using FluentMigrator;

    [Migration(2026111900000000)]
    public class SeedWafExceptionForCaseArchiveJson : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        INSERT INTO "WafException" ("Name", "RouteRegex", "FieldRegex", "WafSignatureId", "Note", "Active", "CreatedDate", "CreatedUser")
                        SELECT 'Case archive json', '^/api/Case$', '^\$\.json$', s."Id",
                               'The archive json of a case is a stored transaction that legitimately contains double braces. The server ignores it when a case is updated, so this lets a client send a case back whole without the template delimiter signature dropping the request. Only that one signature, only that one field and only that route are exempt.',
                               1, now() at time zone 'utc', 'Administrator'
                        FROM "WafSignature" s
                        WHERE s."Name" = 'OWASP-SSTI-BRACES'
                          AND NOT EXISTS (SELECT 1 FROM "WafException" e WHERE e."Name" = 'Case archive json');
                        """);
        }

        public override void Down()
        {
        }
    }
}
