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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using Dto.Options;
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Poco;

    public class ArchiveKeyRepository(DbContext dbContext)
    {
        public const byte RequestXPathProcessingTypeId = (byte)ArchiveKeyProcessingType.Payload;

        private const string UpsertKeysSql = """
                                             insert into "ArchiveKey" ("ProcessingTypeId", "Key", "KeyValueString", "KeyValueInteger", "KeyValueFloat",
                                                                       "KeyValueBoolean", "KeyValueDate", "KeyValueLong",
                                                                       "EntityAnalysisModelInstanceEntryGuid", "Version",
                                                                       "EntityAnalysisModelsReprocessingRuleInstanceId")
                                             select u."Type", u."Key", u."S", u."I", u."F", u."B", u."D", u."L", u."Guid", 1, @rule
                                             from unnest(@types::smallint[], @keys::text[], @strings::text[], @integers::int[], @floats::float8[],
                                                         @booleans::smallint[], @dates::timestamp[], @longs::bigint[], @guids::uuid[])
                                                  as u("Type", "Key", "S", "I", "F", "B", "D", "L", "Guid")
                                             on conflict ("EntityAnalysisModelInstanceEntryGuid", "ProcessingTypeId", "Key") where "Deleted" = 0 do update set
                                                 "KeyValueString" = excluded."KeyValueString",
                                                 "KeyValueInteger" = excluded."KeyValueInteger",
                                                 "KeyValueFloat" = excluded."KeyValueFloat",
                                                 "KeyValueBoolean" = excluded."KeyValueBoolean",
                                                 "KeyValueDate" = excluded."KeyValueDate",
                                                 "KeyValueLong" = excluded."KeyValueLong",
                                                 "Version" = coalesce("ArchiveKey"."Version", 1) + 1,
                                                 "EntityAnalysisModelsReprocessingRuleInstanceId" = excluded."EntityAnalysisModelsReprocessingRuleInstanceId"
                                             where "ArchiveKey"."KeyValueString" is distinct from excluded."KeyValueString"
                                                or "ArchiveKey"."KeyValueInteger" is distinct from excluded."KeyValueInteger"
                                                or "ArchiveKey"."KeyValueFloat" is distinct from excluded."KeyValueFloat"
                                                or "ArchiveKey"."KeyValueBoolean" is distinct from excluded."KeyValueBoolean"
                                                or "ArchiveKey"."KeyValueDate" is distinct from excluded."KeyValueDate"
                                                or "ArchiveKey"."KeyValueLong" is distinct from excluded."KeyValueLong"
                                             """;

        private const string ReviveKeysSql = """
                                             update "ArchiveKey" k set
                                                 "Deleted" = 0,
                                                 "DeletedDate" = null,
                                                 "DeletedUser" = null,
                                                 "KeyValueString" = u."S",
                                                 "KeyValueInteger" = u."I",
                                                 "KeyValueFloat" = u."F",
                                                 "KeyValueBoolean" = u."B",
                                                 "KeyValueDate" = u."D",
                                                 "KeyValueLong" = u."L",
                                                 "Version" = coalesce(k."Version", 1) + 1,
                                                 "EntityAnalysisModelsReprocessingRuleInstanceId" = @rule
                                             from unnest(@types::smallint[], @keys::text[], @strings::text[], @integers::int[], @floats::float8[],
                                                         @booleans::smallint[], @dates::timestamp[], @longs::bigint[], @guids::uuid[])
                                                  as u("Type", "Key", "S", "I", "F", "B", "D", "L", "Guid")
                                             where k."Id" = (select max(d."Id") from "ArchiveKey" d
                                                             where d."EntityAnalysisModelInstanceEntryGuid" = u."Guid"
                                                               and d."ProcessingTypeId" = u."Type" and d."Key" = u."Key" and d."Deleted" = 1)
                                               and not exists (select 1 from "ArchiveKey" l
                                                               where l."EntityAnalysisModelInstanceEntryGuid" = u."Guid"
                                                                 and l."ProcessingTypeId" = u."Type" and l."Key" = u."Key" and l."Deleted" = 0)
                                             """;

        public Task ReplaceAsync(Guid entityAnalysisModelInstanceEntryGuid, IReadOnlyList<ArchiveKey> archiveKeys,
            int? entityAnalysisModelsReprocessingRuleInstanceId, CancellationToken token = default)
        {
            return ReplaceBatchAsync([(entityAnalysisModelInstanceEntryGuid, archiveKeys)],
                entityAnalysisModelsReprocessingRuleInstanceId, token);
        }

        public async Task ReplaceBatchAsync(
            IReadOnlyList<(Guid EntityAnalysisModelInstanceEntryGuid, IReadOnlyList<ArchiveKey> ArchiveKeys)> records,
            int? entityAnalysisModelsReprocessingRuleInstanceId, CancellationToken token = default)
        {
            if (records.Count == 0)
            {
                return;
            }

            var guids = records.Select(r => r.EntityAnalysisModelInstanceEntryGuid).Distinct().ToList();

            var existingByRecord = (await dbContext.ArchiveKey
                    .Where(w => w.Deleted == 0 && guids.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                    .ToListAsync(token).ConfigureAwait(false))
                .GroupBy(k => k.EntityAnalysisModelInstanceEntryGuid)
                .ToDictionary(g => g.Key, g => g.GroupBy(k => (k.ProcessingTypeId, k.Key))
                    .ToDictionary(k => k.Key, k => k.OrderBy(x => x.Id).ToList()));

            var inserts = new List<ArchiveKey>();
            var changed = new List<(ArchiveKey Existing, ArchiveKey Replacement)>();
            var stale = new List<long>();

            foreach (var (guid, archiveKeys) in records)
            {
                var existing = existingByRecord.GetValueOrDefault(guid) ??
                               new Dictionary<(byte?, string), List<ArchiveKey>>();

                var replacesRequestKeys = archiveKeys.Any(k => k.ProcessingTypeId == RequestXPathProcessingTypeId);

                foreach (var archiveKey in archiveKeys
                             .GroupBy(k => (k.ProcessingTypeId, k.Key))
                             .Select(g => g.Last()))
                {
                    archiveKey.EntityAnalysisModelInstanceEntryGuid = guid;
                    archiveKey.EntityAnalysisModelsReprocessingRuleInstanceId =
                        entityAnalysisModelsReprocessingRuleInstanceId;

                    if (!existing.Remove((archiveKey.ProcessingTypeId, archiveKey.Key), out var matches))
                    {
                        archiveKey.Version = 1;
                        inserts.Add(archiveKey);
                        continue;
                    }

                    stale.AddRange(matches.Skip(1).Select(k => k.Id));

                    if (!SameValue(matches[0], archiveKey))
                    {
                        changed.Add((matches[0], archiveKey));
                    }
                }

                stale.AddRange(existing.Values.SelectMany(v => v)
                    .Where(k => replacesRequestKeys || k.ProcessingTypeId != RequestXPathProcessingTypeId)
                    .Select(k => k.Id));
            }

            if (changed.Count > 0)
            {
                await dbContext.BulkCopyAsync(changed.Select(c => Version(c.Existing)), token).ConfigureAwait(false);

                foreach (var (current, replacement) in changed)
                {
                    replacement.Id = current.Id;
                    replacement.Version = current.Version.GetValueOrDefault(1) + 1;
                    await dbContext.UpdateAsync(replacement, token: token).ConfigureAwait(false);
                }
            }

            if (inserts.Count > 0)
            {
                await InsertAsync(inserts, entityAnalysisModelsReprocessingRuleInstanceId, token)
                    .ConfigureAwait(false);
            }

            if (stale.Count > 0)
            {
                await dbContext.ArchiveKey.Where(d => stale.Contains(d.Id) && d.Deleted == 0)
                    .Set(s => s.Deleted, (byte)1)
                    .Set(s => s.DeletedDate, DateTime.UtcNow)
                    .Set(s => s.DeletedUser, "ArchiveKeyReplace")
                    .UpdateAsync(token).ConfigureAwait(false);
            }
        }

        public Task BulkCopyAsync(List<ArchiveKey> models, CancellationToken token = default)
        {
            return dbContext.BulkCopyAsync(models, token);
        }

        public async Task<long> GetMaximumIdAsync(CancellationToken token = default)
        {
            return await dbContext.ArchiveKey.Where(w => w.Deleted == 0).MaxAsync(m => (long?)m.Id, token)
                .ConfigureAwait(false) ?? 0;
        }

        public static List<ArchiveKey> KeepLast(IEnumerable<ArchiveKey> archiveKeys)
        {
            return
            [
                .. archiveKeys
                    .GroupBy(k => (k.EntityAnalysisModelInstanceEntryGuid, k.ProcessingTypeId, k.Key))
                    .Select(g => g.Last())
            ];
        }

        public async Task UpsertAsync(IEnumerable<ArchiveKey> archiveKeys,
            int? entityAnalysisModelsReprocessingRuleInstanceId = null, CancellationToken token = default)
        {
            var keys = KeepLast(archiveKeys);

            if (keys.Count == 0)
            {
                return;
            }

            await dbContext.ExecuteAsync(UpsertKeysSql, token, Parameters(keys,
                entityAnalysisModelsReprocessingRuleInstanceId)).ConfigureAwait(false);
        }

        private async Task InsertAsync(List<ArchiveKey> inserts, int? entityAnalysisModelsReprocessingRuleInstanceId,
            CancellationToken token)
        {
            var keys = KeepLast(inserts);

            await dbContext.ExecuteAsync(ReviveKeysSql, token, Parameters(keys,
                entityAnalysisModelsReprocessingRuleInstanceId)).ConfigureAwait(false);

            await dbContext.ExecuteAsync(UpsertKeysSql, token, Parameters(keys,
                entityAnalysisModelsReprocessingRuleInstanceId)).ConfigureAwait(false);
        }

        private static DataParameter[] Parameters(List<ArchiveKey> keys,
            int? entityAnalysisModelsReprocessingRuleInstanceId)
        {
            return
            [
                new DataParameter("rule", entityAnalysisModelsReprocessingRuleInstanceId, DataType.Int32),
                new DataParameter("types", keys.Select(k => (short?)k.ProcessingTypeId).ToArray()),
                new DataParameter("keys", keys.Select(k => k.Key).ToArray()),
                new DataParameter("strings", keys.Select(k => k.KeyValueString).ToArray()),
                new DataParameter("integers", keys.Select(k => k.KeyValueInteger).ToArray()),
                new DataParameter("floats", keys.Select(k => k.KeyValueFloat).ToArray()),
                new DataParameter("booleans", keys.Select(k => (short?)k.KeyValueBoolean).ToArray()),
                new DataParameter("dates", keys.Select(k => k.KeyValueDate).ToArray()),
                new DataParameter("longs", keys.Select(k => k.KeyValueLong).ToArray()),
                new DataParameter("guids", keys.Select(k => k.EntityAnalysisModelInstanceEntryGuid).ToArray())
            ];
        }

        private static bool SameValue(ArchiveKey current, ArchiveKey replacement)
        {
            return current.KeyValueString == replacement.KeyValueString
                   && current.KeyValueInteger == replacement.KeyValueInteger
                   && Nullable.Equals(current.KeyValueFloat, replacement.KeyValueFloat)
                   && current.KeyValueBoolean == replacement.KeyValueBoolean
                   && current.KeyValueDate == replacement.KeyValueDate
                   && current.KeyValueLong == replacement.KeyValueLong;
        }

        private static ArchiveKeyVersion Version(ArchiveKey existing)
        {
            return new ArchiveKeyVersion
            {
                ArchiveKeyId = existing.Id,
                EntityAnalysisModelInstanceEntryGuid = existing.EntityAnalysisModelInstanceEntryGuid,
                ProcessingTypeId = existing.ProcessingTypeId,
                Key = existing.Key,
                KeyValueString = existing.KeyValueString,
                KeyValueInteger = existing.KeyValueInteger,
                KeyValueFloat = existing.KeyValueFloat,
                KeyValueBoolean = existing.KeyValueBoolean,
                KeyValueDate = existing.KeyValueDate,
                KeyValueLong = existing.KeyValueLong,
                Version = existing.Version ?? 1,
                EntityAnalysisModelsReprocessingRuleInstanceId = existing.EntityAnalysisModelsReprocessingRuleInstanceId
            };
        }
    }
}