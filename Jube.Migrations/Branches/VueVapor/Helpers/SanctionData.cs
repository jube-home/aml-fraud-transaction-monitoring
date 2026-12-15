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

    public static class SanctionData
    {
        public const string RekeySql = """
                                       UPDATE "SanctionEntry"
                                       SET "SanctionEntryHash" = upper(encode(sha256(convert_to(
                                           "SanctionEntrySourceId"::text
                                           || coalesce("SanctionEntryElementValue", '')
                                           || coalesce("SanctionEntryReference", ''), 'UTF8')), 'hex'))
                                       WHERE "SanctionEntrySourceId" IS NOT NULL;
                                       """;

        public const string UsRestrictedPartiesName = "US Restricted Parties";

        public const string UsRestrictedPartiesHttpLocation =
            "https://github.com/Mattbusel/us-restricted-parties/releases/latest/download/all.csv";

        public const string UsRestrictedPartiesMultiPartStringIndex = "1";
        public const int UsRestrictedPartiesReferenceIndex = 0;
        public const int UsRestrictedPartiesSkip = 1;

        public static readonly string UsRestrictedPartiesSql = $"""
                                                                INSERT INTO "SanctionEntrySource" ("Name", "Severity", "DirectoryLocation", "Delimiter", "MultiPartStringIndex",
                                                                    "ReferenceIndex", "EnableDirectoryLocation", "EnableHttpLocation", "HttpLocation", "Skip")
                                                                SELECT '{UsRestrictedPartiesName}', 1, '', ',', '{UsRestrictedPartiesMultiPartStringIndex}', {UsRestrictedPartiesReferenceIndex}, 0, 1, '{UsRestrictedPartiesHttpLocation}', {UsRestrictedPartiesSkip}
                                                                WHERE NOT EXISTS (SELECT 1 FROM "SanctionEntrySource" s
                                                                                  WHERE lower(s."Name") = lower('{UsRestrictedPartiesName}') OR lower(s."HttpLocation") = lower('{UsRestrictedPartiesHttpLocation}'));
                                                                """;

        public static void PointTheUnitedKingdomListAtItsNewAddress(Migration migration)
        {
            migration.Update.Table("SanctionEntrySource")
                .Set(new { HttpLocation = "https://sanctionslist.fcdo.gov.uk/docs/UK-Sanctions-List.csv" })
                .Where(new
                {
                    Name = "BOE", HttpLocation = "https://ofsistorage.blob.core.windows.net/publishlive/ConList.csv"
                });
        }

        public static void CorrectTheUnitedKingdomAndAlternateNamesMappings(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "SanctionEntry"
                                  SET "Deleted" = 1, "DeletedDate" = timezone('utc', now()), "DeletedUser" = 'Administrator'
                                  WHERE ("Deleted" IS NULL OR "Deleted" = 0)
                                    AND "SanctionEntrySourceId" IN (
                                        SELECT "Id" FROM "SanctionEntrySource"
                                        WHERE ("Name" = 'BOE' AND "MultiPartStringIndex" = '0,1,2,3,4,5' AND "ReferenceIndex" = 28
                                               AND "HttpLocation" = 'https://sanctionslist.fcdo.gov.uk/docs/UK-Sanctions-List.csv')
                                           OR ("Name" = 'SDN ALT' AND "Delimiter" = ';' AND "ReferenceIndex" = 8));
                                  """);

            migration.Execute.Sql("""
                                  UPDATE "SanctionEntrySource"
                                  SET "Delimiter" = ',', "MultiPartStringIndex" = '4,5,6,7,8,9', "ReferenceIndex" = 1, "Skip" = 2
                                  WHERE "Name" = 'BOE' AND "MultiPartStringIndex" = '0,1,2,3,4,5' AND "ReferenceIndex" = 28
                                    AND "HttpLocation" = 'https://sanctionslist.fcdo.gov.uk/docs/UK-Sanctions-List.csv';
                                  """);

            migration.Execute.Sql("""
                                  UPDATE "SanctionEntrySource"
                                  SET "Delimiter" = ',', "MultiPartStringIndex" = '3', "ReferenceIndex" = 0, "Skip" = 0
                                  WHERE "Name" = 'SDN ALT' AND "Delimiter" = ';' AND "ReferenceIndex" = 8;
                                  """);
        }

        public static void RekeyEntryHashesToSha256(Migration migration)
        {
            migration.Execute.Sql(RekeySql);
        }

        public static void GiveImportsWithoutOneAnIdentityAndStatus(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "SanctionEntryImport"
                                  SET "Guid" = gen_random_uuid(),
                                      "StatusId" = CASE WHEN "Successful" = 1 THEN 3 ELSE 4 END
                                  WHERE "Guid" IS NULL;
                                  """);
        }

        public static void AddUsRestrictedPartiesSource(Migration migration)
        {
            migration.Execute.Sql(UsRestrictedPartiesSql);
        }
    }
}