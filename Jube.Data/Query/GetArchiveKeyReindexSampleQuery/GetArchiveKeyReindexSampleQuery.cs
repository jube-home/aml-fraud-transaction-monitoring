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

namespace Jube.Data.Query.GetArchiveKeyReindexSampleQuery
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyReindexSql;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class GetArchiveKeyReindexSampleQuery(DbContext dbContext)
    {
        public const string Statement = $$"""
                                          with r as (
                                              select x."Id" as "ReindexId", x."ProcessingTypeId", x."Key", x."ValueColumnId", x."ExtractionId",
                                                     x."JsonPath", x."EntityAnalysisModelId", x."HighWaterMarkId"
                                              from "ArchiveKeyReindex" x
                                              where x."Id" = @id),
                                          src as (
                                              select r."ReindexId", r."ProcessingTypeId", r."Key", r."ValueColumnId",
                                                     a."EntityAnalysisModelInstanceEntryGuid" as "Guid", v."Text"
                                              from "Archive" a tablesample system (@percent)
                                              cross join r
                                              cross join lateral (select {{ArchiveKeyReindexSql.ExtractedText}} as "Text") v
                                              where a."EntityAnalysisModelId" = r."EntityAnalysisModelId"
                                                and a."Id" <= r."HighWaterMarkId"
                                                and a."EntityAnalysisModelInstanceEntryGuid" is not null
                                                and v."Text" is not null
                                              limit @sample),
                                          {{ArchiveKeyReindexSql.Classified}},
                                          {{ArchiveKeyReindexSql.Typed}},
                                          compared as (
                                              select case
                                                         when not t."Ok" then k."Id" is null
                                                         else k."Id" is not null
                                                              and k."KeyValueString" is not distinct from t."S"
                                                              and k."KeyValueInteger" is not distinct from t."I"
                                                              and k."KeyValueBoolean" is not distinct from t."B"
                                                              and k."KeyValueLong" is not distinct from t."L"
                                                              and ((k."KeyValueFloat" is null and t."F" is null)
                                                                   or abs(k."KeyValueFloat" - t."F") <= 1e-9 * greatest(1, abs(t."F")))
                                                              and ((k."KeyValueDate" is null and t."D" is null)
                                                                   or abs(extract(epoch from (k."KeyValueDate" - t."D"))) < 0.000002)
                                                         end as "Same"
                                              from typed t
                                              left join "ArchiveKey" k
                                                on k."EntityAnalysisModelInstanceEntryGuid" = t."Guid"
                                               and k."ProcessingTypeId" = t."ProcessingTypeId"
                                               and k."Key" = t."Key"
                                               and k."Deleted" = 0)
                                          select count(*)::integer as "Compared",
                                                 (count(*) filter (where "Same" is not true))::integer as "Mismatched"
                                          from compared
                                          """;

        public async Task<GetArchiveKeyReindexSampleQueryDto> ExecuteAsync(long archiveKeyReindexId, double percent,
            int sampleSize, CancellationToken token = default)
        {
            var rows = await dbContext.QueryToListAsync<GetArchiveKeyReindexSampleQueryDto>(Statement, token,
                new DataParameter("id", archiveKeyReindexId, DataType.Int64),
                new DataParameter("percent", percent, DataType.Double),
                new DataParameter("sample", sampleSize, DataType.Int32)).ConfigureAwait(false);

            return rows.Single();
        }
    }
}