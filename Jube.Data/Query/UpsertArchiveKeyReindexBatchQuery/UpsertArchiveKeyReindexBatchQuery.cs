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

namespace Jube.Data.Query.UpsertArchiveKeyReindexBatchQuery
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using ArchiveKeyReindexSql;
    using Context;
    using LinqToDB;
    using LinqToDB.Data;

    public class UpsertArchiveKeyReindexBatchQuery(DbContext dbContext)
    {
        public const string Statement = $$"""
                                          with src as (
                                              select r."Id" as "ReindexId", r."ProcessingTypeId" as "ProcessingTypeId", r."Key" as "Key",
                                                     r."ValueColumnId" as "ValueColumnId", a."EntityAnalysisModelInstanceEntryGuid" as "Guid",
                                                     v."Text" as "Text"
                                              from "Archive" a
                                              join "ArchiveKeyReindex" r
                                                on r."EntityAnalysisModelId" = a."EntityAnalysisModelId"
                                               and r."StatusId" = 3 and r."Deleted" = 0
                                               and r."LastArchiveId" < @hi
                                               and a."Id" > r."LastArchiveId" and a."Id" <= r."HighWaterMarkId"
                                              cross join lateral (select {{ArchiveKeyReindexSql.ExtractedText}} as "Text") v
                                              where a."Id" > @lo and a."Id" <= @hi
                                                and a."EntityAnalysisModelInstanceEntryGuid" is not null),
                                          {{ArchiveKeyReindexSql.Classified}},
                                          {{ArchiveKeyReindexSql.Typed}},
                                          wanted as (
                                              select distinct on (t."Guid", t."ProcessingTypeId", t."Key") t.*
                                              from typed t
                                              where t."Text" is not null and t."Ok"
                                              order by t."Guid", t."ProcessingTypeId", t."Key", t."ReindexId"),
                                          upserted as (
                                              insert into "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueInteger",
                                                                        "KeyValueFloat", "KeyValueBoolean", "KeyValueDate", "KeyValueLong",
                                                                        "EntityAnalysisModelInstanceEntryGuid", "Version")
                                              select w."ProcessingTypeId", w."Key", w."S", w."I", w."F", w."B", w."D", w."L", w."Guid", 1
                                              from wanted w
                                              on conflict ("EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key") where "Deleted" = 0
                                                  do update set
                                                      "KeyValueString" = excluded."KeyValueString",
                                                      "KeyValueInteger" = excluded."KeyValueInteger",
                                                      "KeyValueFloat" = excluded."KeyValueFloat",
                                                      "KeyValueBoolean" = excluded."KeyValueBoolean",
                                                      "KeyValueDate" = excluded."KeyValueDate",
                                                      "KeyValueLong" = excluded."KeyValueLong",
                                                      "Version" = coalesce("ArchiveKey"."Version", 1) + 1
                                                  where "ArchiveKey"."KeyValueString" is distinct from excluded."KeyValueString"
                                                     or "ArchiveKey"."KeyValueInteger" is distinct from excluded."KeyValueInteger"
                                                     or "ArchiveKey"."KeyValueFloat" is distinct from excluded."KeyValueFloat"
                                                     or "ArchiveKey"."KeyValueBoolean" is distinct from excluded."KeyValueBoolean"
                                                     or "ArchiveKey"."KeyValueDate" is distinct from excluded."KeyValueDate"
                                                     or "ArchiveKey"."KeyValueLong" is distinct from excluded."KeyValueLong"
                                              returning "Id", "EntityAnalysisModelInstanceEntryGuid" as "Guid", "ProcessingTypeId", "Key",
                                                        (xmax = 0) as "Inserted"),
                                          versioned as (
                                              insert into "ArchiveKeyVersion" ("ArchiveKeyId", "ProcessingTypeId", "Key", "KeyValueString",
                                                                               "KeyValueInteger", "KeyValueFloat", "KeyValueBoolean",
                                                                               "KeyValueDate", "KeyValueLong",
                                                                               "EntityAnalysisModelInstanceEntryGuid", "Version",
                                                                               "EntityAnalysisModelsReprocessingRuleInstanceId")
                                              select k."Id", k."ProcessingTypeId", k."Key", k."KeyValueString", k."KeyValueInteger",
                                                     k."KeyValueFloat", k."KeyValueBoolean", k."KeyValueDate", k."KeyValueLong",
                                                     k."EntityAnalysisModelInstanceEntryGuid", coalesce(k."Version", 1),
                                                     k."EntityAnalysisModelsReprocessingRuleInstanceId"
                                              from upserted u
                                              join "ArchiveKey" k on k."Id" = u."Id" and k."Deleted" = 0
                                              where not u."Inserted"
                                              returning "Id"),
                                          scanned as (
                                              select t."ReindexId", count(*) as "Scanned", count(*) filter (where t."Text" is not null) as "WithValue",
                                                     count(*) filter (where t."Text" is not null and not t."Ok") as "CastFailed"
                                              from typed t
                                              group by t."ReindexId"),
                                          written as (
                                              select w."ReindexId", count(*) filter (where u."Inserted") as "Inserted",
                                                     count(*) filter (where not u."Inserted") as "Updated"
                                              from wanted w
                                              join upserted u on u."Guid" = w."Guid" and u."ProcessingTypeId" = w."ProcessingTypeId" and u."Key" = w."Key"
                                              group by w."ReindexId"),
                                          advanced as (
                                              update "ArchiveKeyReindex" r
                                              set "LastArchiveId" = least(@hi, r."HighWaterMarkId"),
                                                  "Scanned" = r."Scanned" + coalesce((select s."Scanned" from scanned s where s."ReindexId" = r."Id"), 0),
                                                  "WithValue" = r."WithValue" + coalesce((select s."WithValue" from scanned s where s."ReindexId" = r."Id"), 0),
                                                  "CastFailed" = r."CastFailed" + coalesce((select s."CastFailed" from scanned s where s."ReindexId" = r."Id"), 0),
                                                  "Inserted" = r."Inserted" + coalesce((select w."Inserted" from written w where w."ReindexId" = r."Id"), 0),
                                                  "Updated" = r."Updated" + coalesce((select w."Updated" from written w where w."ReindexId" = r."Id"), 0),
                                                  "HeartbeatDate" = @now
                                              where r."StatusId" = 3 and r."Deleted" = 0 and r."LastArchiveId" < @hi
                                              returning r."Id")
                                          select count(*)::integer from advanced
                                          """;

        public Task<int> ExecuteAsync(long lo, long hi, DateTime now, CancellationToken token = default)
        {
            return dbContext.ExecuteAsync<int>(Statement, token,
                new DataParameter("lo", lo, DataType.Int64),
                new DataParameter("hi", hi, DataType.Int64),
                new DataParameter("now", now, DataType.DateTime2));
        }
    }
}