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

using System.Threading.Tasks;

namespace Jube.Migrations.ArchiveKeyUpgrade
{
    public sealed class ArchiveKeyUpgradeSchema(ArchiveKeyUpgradeSession session)
    {
        public static readonly string[] Statements = [CreateSql, CommentSql];

        private const string CreateSql = """
                                         CREATE TABLE IF NOT EXISTS "ArchiveKeyReindex" (
                                             "Id" bigint GENERATED ALWAYS AS IDENTITY,
                                             "Guid" uuid NOT NULL,
                                             "TenantRegistryId" integer NOT NULL,
                                             "EntityAnalysisModelId" integer NOT NULL,
                                             "SourceKindId" smallint NOT NULL,
                                             "SourceGuid" uuid NOT NULL,
                                             "Key" text NOT NULL,
                                             "ProcessingTypeId" smallint NOT NULL,
                                             "ValueColumnId" smallint NOT NULL,
                                             "DataTypeId" smallint NOT NULL,
                                             "ExtractionId" smallint NOT NULL,
                                             "JsonPath" text[] NOT NULL,
                                             "StatusId" smallint NOT NULL,
                                             "RequestKindId" smallint NOT NULL,
                                             "RequestedDate" timestamp without time zone NOT NULL,
                                             "RequestedUser" character varying(450) NOT NULL,
                                             "EligibleDate" timestamp without time zone NULL,
                                             "StartedDate" timestamp without time zone NULL,
                                             "CompletedDate" timestamp without time zone NULL,
                                             "HeartbeatDate" timestamp without time zone NULL,
                                             "ClaimedBy" character varying(450) NULL,
                                             "RunCount" integer NOT NULL DEFAULT 0,
                                             "ErrorCode" character varying(50) NULL,
                                             "HighWaterMarkId" bigint NOT NULL DEFAULT 0,
                                             "LastArchiveId" bigint NOT NULL DEFAULT 0,
                                             "Scanned" bigint NOT NULL DEFAULT 0,
                                             "WithValue" bigint NOT NULL DEFAULT 0,
                                             "Inserted" bigint NOT NULL DEFAULT 0,
                                             "Updated" bigint NOT NULL DEFAULT 0,
                                             "CastFailed" bigint NOT NULL DEFAULT 0,
                                             "SampleCompared" integer NOT NULL DEFAULT 0,
                                             "SampleMismatched" integer NOT NULL DEFAULT 0,
                                             "Deleted" smallint NOT NULL DEFAULT 0,
                                             "DeletedDate" timestamp without time zone NULL,
                                             "DeletedUser" character varying(450) NULL,
                                             CONSTRAINT "PK_ArchiveKeyReindex" PRIMARY KEY ("Id")
                                         );

                                         CREATE UNIQUE INDEX IF NOT EXISTS "IX_ArchiveKeyReindex_Guid" ON "ArchiveKeyReindex" ("Guid");
                                         CREATE UNIQUE INDEX IF NOT EXISTS "IX_ArchiveKeyReindex_Model_Kind_Source" ON "ArchiveKeyReindex" ("EntityAnalysisModelId", "SourceKindId", "SourceGuid") WHERE "Deleted" = 0;
                                         CREATE INDEX IF NOT EXISTS "IX_ArchiveKeyReindex_StatusId" ON "ArchiveKeyReindex" ("StatusId") WHERE "Deleted" = 0;
                                         CREATE INDEX IF NOT EXISTS "IX_ArchiveKeyReindex_TenantRegistryId" ON "ArchiveKeyReindex" ("TenantRegistryId");
                                         """;

        private const string CommentSql = """
                                          COMMENT ON TABLE "ArchiveKeyReindex" IS 'One row per field flagged Archive Key, recording whether the keys of that field have been written for the whole of its history in ArchiveKey and the counts of the last walk of Archive that wrote them. Flagging a field only writes its keys for transactions processed from then on, so a walk of Archive reads the archived JSON of every earlier transaction and upserts the key. The row is the status of the field and the record of the walk in one.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Id" IS 'Server-assigned identity of the record.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Guid" IS 'The public identity of the record.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."TenantRegistryId" IS 'The tenant that owns the model the field belongs to.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."EntityAnalysisModelId" IS 'The model the field belongs to. Field names repeat across models, so every walk is scoped to the model through Archive.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."SourceKindId" IS 'Enumeration (ArchiveKeySourceKind): 6 Request XPath, 7 Inline script property, 8 Inline function, 11 Abstraction rule, 12 Abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 16 Activation rule.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."SourceGuid" IS 'The Guid of the field the keys are for: the entity Guid, or for an inline script property the Guid derived from the inline script registration and the property name.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Key" IS 'The ArchiveKey key: the field name, with spaces replaced by underscores exactly as the engine writes it.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."ProcessingTypeId" IS 'Enumeration (ArchiveKeyProcessingType), the ArchiveKey.ProcessingTypeId the keys are written under: 1 Payload, 3 Inline function, 5 Abstraction rule, 6 Abstraction calculation, 9 HTTP adaptation, 11 Activation rule, 13 TTL counter.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."ValueColumnId" IS 'The typed ArchiveKey column the value is written to: 1 KeyValueString, 2 KeyValueInteger, 3 KeyValueFloat, 4 KeyValueBoolean, 5 KeyValueDate, 6 KeyValueLong.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."DataTypeId" IS 'The data type of the field: 1 String, 2 Integer, 3 Float, 4 Date, 5 Boolean, 6 Latitude, 7 Longitude, 8 IP.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."ExtractionId" IS 'Enumeration (ArchiveKeyExtraction): 1 Value, the key carries the archived value; 2 Presence, the key is written as true when the path exists in the archived JSON, as for an activation rule.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."JsonPath" IS 'The path of the value in Archive.Json as the segments of a Postgres text array, for example payload then the field name.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."StatusId" IS 'Enumeration (ArchiveKeyReindexStatus): 1 Awaiting synchronisation, 2 Pending, 3 Running, 4 Indexed, 5 Failed, 6 Retired.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."RequestKindId" IS 'Enumeration (ArchiveKeyReindexRequestKind): 1 Flag approved, 2 Manual, 3 Definition changed, 4 Upgrade, the walk made by the migration that introduced Archive Key history.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."RequestedDate" IS 'UTC. When the walk was requested.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."RequestedUser" IS 'Who or what requested the walk.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."EligibleDate" IS 'UTC. The earliest time the walk may start, so that transactions still in the archiver buffer when the field was approved are written first. Null when it may start at once.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."StartedDate" IS 'UTC. When the last walk started.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."CompletedDate" IS 'UTC. When the last walk finished. Null until it has.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."HeartbeatDate" IS 'UTC. The last time the walk committed a batch; a running row whose heartbeat is old was abandoned.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."ClaimedBy" IS 'The node or process running the walk.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."RunCount" IS 'How many walks have been started for the field.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."ErrorCode" IS 'The SQLSTATE of the failure that stopped the last walk, never database text. Null otherwise.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."HighWaterMarkId" IS 'The newest Archive identity the walk covers. Later transactions are keyed by the engine as they are archived.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."LastArchiveId" IS 'The Archive identity the last committed batch finished at; an interrupted walk resumes from here.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Scanned" IS 'How many Archive rows of the model the last walk read.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."WithValue" IS 'How many of those carried a value at the path.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Inserted" IS 'How many ArchiveKey rows the last walk inserted.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Updated" IS 'How many existing ArchiveKey rows the last walk corrected because their value differed from the archived JSON. The earlier value is kept in ArchiveKeyVersion.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."CastFailed" IS 'How many values could not be cast to the type of the field and so were counted and not keyed, as the engine would also have skipped them. WithValue less CastFailed is the number of live keys.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."SampleCompared" IS 'How many randomly sampled Archive rows had their archived value compared with the ArchiveKey row after the walk.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."SampleMismatched" IS 'How many of the sampled rows disagreed. A mismatch is reported, not hidden.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."Deleted" IS '1 when the record has been logically deleted, otherwise 0.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."DeletedDate" IS 'UTC. When the record was logically deleted.';
                                          COMMENT ON COLUMN "ArchiveKeyReindex"."DeletedUser" IS 'The user who logically deleted the record.';
                                          COMMENT ON TABLE "ArchiveKey" IS 'One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row. It is the only index the Case and Cases pages use to find the transactions carrying a value in a field (journal, lanes, drill, suppression, holds, graph): a field that is not flagged Archive Key cannot be looked up. Every live row is unique on the transaction (EntityAnalysisModelInstanceEntryGuid), ProcessingTypeId and Key, so writing a key twice corrects it and never duplicates it. ArchiveKeyReindex records whether the history of each field has been written.';
                                          COMMENT ON COLUMN "ArchiveKey"."ProcessingTypeId" IS 'Enumeration (ArchiveKeyProcessingType), which stage of model invocation produced the archived key, written only for elements marked Archive Key: 1 request payload field, whether extracted by XPath or reflected off an inline script; 3 inline function; 5 abstraction rule; 6 abstraction calculation; 9 HTTP adaptation; 11 activation rule; 13 TTL counter (before the upgrade that introduced Archive Key history, a TTL counter was keyed under 5 with the abstraction rules). This is NOT the same enumeration as ExhaustiveSearchInstanceVariable.ProcessingTypeId, which numbers the same concepts differently.';
                                          """;

        public async Task RunAsync()
        {
            foreach (var statement in Statements)
            {
                await session.ExecuteAsync(statement).ConfigureAwait(false);
            }

            session.Log("the ArchiveKeyReindex table is in place.");
        }
    }
}