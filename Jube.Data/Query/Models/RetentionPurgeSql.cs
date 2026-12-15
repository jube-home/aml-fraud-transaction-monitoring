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

namespace Jube.Data.Query.Models
{
    public static class RetentionPurgeSql
    {
        public const string OrphanedQueue = """
                                            FROM "TransactionInboundQueue" q
                                            WHERE q."StatusId" IN (4, 5)
                                               OR NOT EXISTS (SELECT 1 FROM "EntityAnalysisModel" m
                                                              WHERE m."Guid" = q."EntityAnalysisModelGuid" AND (m."Deleted" IS NULL OR m."Deleted" = 0))
                                            """;

        public const string Eligible = """
                                       a."ReferenceDate" < @cutoff
                                       AND NOT EXISTS (
                                           SELECT 1 FROM "Case" c
                                           WHERE c."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
                                             AND (c."LegalHold" = 1 OR c."ClosedStatusId" IS NULL OR c."ClosedStatusId" <> 3))
                                       """;
    }
}