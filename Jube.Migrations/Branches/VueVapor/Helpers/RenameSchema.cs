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

    public static class RenameSchema
    {
        public static void RenameAdvancedAnalyticsStateToAskJoobyAnalytics(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $$
                                  DECLARE
                                      r record;
                                      pattern text := 'AdvancedAnalytics(Instance|TrainedModel)';
                                      replacement text := 'AskJoobyAnalytics\1';
                                  BEGIN
                                      FOR r IN
                                          SELECT c.relname
                                          FROM pg_class c
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind = 'r' AND c.relname ~ pattern
                                      LOOP
                                          EXECUTE format('ALTER TABLE %I RENAME TO %I', r.relname,
                                              regexp_replace(r.relname, pattern, replacement, 'g'));
                                      END LOOP;

                                      FOR r IN
                                          SELECT c.relname AS table_name, a.attname AS column_name
                                          FROM pg_attribute a
                                          JOIN pg_class c ON c.oid = a.attrelid
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind = 'r' AND a.attnum > 0
                                            AND NOT a.attisdropped AND a.attname ~ pattern
                                      LOOP
                                          EXECUTE format('ALTER TABLE %I RENAME COLUMN %I TO %I', r.table_name,
                                              r.column_name, regexp_replace(r.column_name, pattern, replacement, 'g'));
                                      END LOOP;

                                      FOR r IN
                                          SELECT c.relname AS table_name, k.conname
                                          FROM pg_constraint k
                                          JOIN pg_class c ON c.oid = k.conrelid
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND k.conname ~ pattern
                                      LOOP
                                          EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', r.table_name,
                                              r.conname, regexp_replace(r.conname, pattern, replacement, 'g'));
                                      END LOOP;

                                      FOR r IN
                                          SELECT c.relname, c.relkind
                                          FROM pg_class c
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind IN ('i', 'S') AND c.relname ~ pattern
                                      LOOP
                                          IF r.relkind = 'i' THEN
                                              EXECUTE format('ALTER INDEX %I RENAME TO %I', r.relname,
                                                  regexp_replace(r.relname, pattern, replacement, 'g'));
                                          ELSE
                                              EXECUTE format('ALTER SEQUENCE %I RENAME TO %I', r.relname,
                                                  regexp_replace(r.relname, pattern, replacement, 'g'));
                                          END IF;
                                      END LOOP;

                                      FOR r IN
                                          SELECT c.relname AS table_name, d.description
                                          FROM pg_description d
                                          JOIN pg_class c ON c.oid = d.objoid AND d.objsubid = 0
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind = 'r' AND d.description ~ pattern
                                      LOOP
                                          EXECUTE format('COMMENT ON TABLE %I IS %L', r.table_name,
                                              regexp_replace(r.description, pattern, replacement, 'g'));
                                      END LOOP;

                                      FOR r IN
                                          SELECT c.relname AS table_name, a.attname AS column_name, d.description
                                          FROM pg_description d
                                          JOIN pg_class c ON c.oid = d.objoid AND d.objsubid > 0
                                          JOIN pg_attribute a ON a.attrelid = c.oid AND a.attnum = d.objsubid
                                          JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind = 'r' AND d.description ~ pattern
                                      LOOP
                                          EXECUTE format('COMMENT ON COLUMN %I.%I IS %L', r.table_name,
                                              r.column_name, regexp_replace(r.description, pattern, replacement, 'g'));
                                      END LOOP;
                                  END
                                  $$;
                                  """);
        }

        public static void RenameRedisObjectsToResp(Migration migration)
        {
            RenameRedisTablesColumnsConstraintsIndexesAndSequences(migration);
            RenameRedisCompoundIdentifiersInComments(migration);
        }

        public static void ReplaceExportPeekWithPreservationDiff(Migration migration)
        {
            migration.Rename.Table("ExportPeek").To("PreservationDiff");

            migration.Alter.Table("PreservationDiff")
                .AddColumn("DiffKindId").AsByte().Nullable()
                .AddColumn("LeftSnapshotId").AsInt32().Nullable()
                .AddColumn("RightSnapshotId").AsInt32().Nullable()
                .AddColumn("RightLabel").AsString().Nullable()
                .AddColumn("AddedCount").AsInt32().Nullable()
                .AddColumn("RemovedCount").AsInt32().Nullable()
                .AddColumn("ChangedCount").AsInt32().Nullable();

            migration.Create.Index("IX_PreservationDiff_TenantRegistryId_CreatedDate")
                .OnTable("PreservationDiff")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("CreatedDate").Descending();

            migration.Execute.Sql("""
                                  COMMENT ON TABLE "PreservationDiff" IS
                                  'One comparison of a tenant''s configuration, kept as an audit of what was compared and what differed: two snapshots, a snapshot against the live tenant, or the live tenant against a .jemp package about to be imported. Json holds the full result as plain json so it reads exactly as it was produced. Replaces the former ExportPeek table: rows written before DiffKindId existed have a NULL DiffKindId and are peeks, a readable rendering of what an export would contain, with no left or right side.';
                                  COMMENT ON COLUMN "PreservationDiff"."DiffKindId" IS
                                  'What was compared, an enumeration id: 1=Two snapshots, 2=A snapshot against the live tenant, 3=The live tenant against a .jemp package an import was previewed for, 4=The live tenant against a snapshot a restore was previewed for. NULL means a legacy peek that predates the diff.';
                                  COMMENT ON COLUMN "PreservationDiff"."LeftSnapshotId" IS
                                  'The snapshot on the left (the earlier state) of the comparison. NULL when the left side is the live tenant or the row is a legacy peek.';
                                  COMMENT ON COLUMN "PreservationDiff"."RightSnapshotId" IS
                                  'The snapshot on the right (the later state, or the state being moved to) of the comparison. NULL when the right side is the live tenant or a .jemp package, or the row is a legacy peek.';
                                  COMMENT ON COLUMN "PreservationDiff"."RightLabel" IS
                                  'A human label for a right side that is not a snapshot, such as the guid of the .jemp package a preview was made for. NULL otherwise.';
                                  COMMENT ON COLUMN "PreservationDiff"."AddedCount" IS
                                  'How many entities exist on the right but not the left, counting every nested entity of an added entity. NULL for a legacy peek.';
                                  COMMENT ON COLUMN "PreservationDiff"."RemovedCount" IS
                                  'How many entities exist on the left but not the right, counting every nested entity of a removed entity. NULL for a legacy peek.';
                                  COMMENT ON COLUMN "PreservationDiff"."ChangedCount" IS
                                  'How many entities exist on both sides with at least one property differing, ignoring identifiers, audit stamps and references to other entities. NULL for a legacy peek.';
                                  COMMENT ON COLUMN "PreservationSnapshot"."SnapshotSourceId" IS
                                  'What caused the snapshot. 1=Preservation page, a person acting directly, which is the only source that requires the snapshot permission; 2=Model synchronisation; 3=AskJooby, taken automatically before the assistant changes configuration; 4=Before import, taken automatically before a .jemp package or a snapshot is imported, so the import can be undone.';
                                  """);
        }

        private static void RenameRedisTablesColumnsConstraintsIndexesAndSequences(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $$
                                  DECLARE
                                      r record;
                                      known text[] := ARRAY['RedisCallCounter', 'RedisConnectionEvent', 'RedisConnectionMultiplexerMetric',
                                          'RedisMetric', 'RedisSentinelEvent', 'RedisSentinelStatus', 'RedisSlowOperation'];
                                      old_table text;
                                      current_table text;
                                      new_name text;
                                  BEGIN
                                      FOREACH old_table IN ARRAY known
                                      LOOP
                                          new_name := replace(old_table, 'Redis', 'Resp');
                                          IF to_regclass(format('%I', old_table)) IS NOT NULL
                                             AND to_regclass(format('%I', new_name)) IS NULL THEN
                                              EXECUTE format('ALTER TABLE %I RENAME TO %I', old_table, new_name);
                                          END IF;
                                      END LOOP;

                                      FOREACH old_table IN ARRAY known
                                      LOOP
                                          current_table := replace(old_table, 'Redis', 'Resp');

                                          IF to_regclass(format('%I', current_table)) IS NULL THEN
                                              CONTINUE;
                                          END IF;

                                          FOR r IN
                                              SELECT a.attname
                                              FROM pg_attribute a
                                              WHERE a.attrelid = format('%I', current_table)::regclass AND a.attnum > 0
                                                AND NOT a.attisdropped AND a.attname LIKE '%Redis%'
                                          LOOP
                                              new_name := replace(r.attname, 'Redis', 'Resp');
                                              IF NOT EXISTS (SELECT 1 FROM pg_attribute x
                                                             WHERE x.attrelid = format('%I', current_table)::regclass
                                                               AND x.attname = new_name AND NOT x.attisdropped) THEN
                                                  EXECUTE format('ALTER TABLE %I RENAME COLUMN %I TO %I', current_table, r.attname, new_name);
                                              END IF;
                                          END LOOP;

                                          FOR r IN
                                              SELECT k.conname
                                              FROM pg_constraint k
                                              WHERE k.conrelid = format('%I', current_table)::regclass AND k.conname LIKE '%Redis%'
                                          LOOP
                                              new_name := replace(r.conname, 'Redis', 'Resp');
                                              IF NOT EXISTS (SELECT 1 FROM pg_constraint x
                                                             WHERE x.conrelid = format('%I', current_table)::regclass AND x.conname = new_name)
                                                 AND to_regclass(format('%I', new_name)) IS NULL THEN
                                                  EXECUTE format('ALTER TABLE %I RENAME CONSTRAINT %I TO %I', current_table, r.conname, new_name);
                                              END IF;
                                          END LOOP;

                                          FOR r IN
                                              SELECT c.relname
                                              FROM pg_index i
                                                       JOIN pg_class c ON c.oid = i.indexrelid
                                              WHERE i.indrelid = format('%I', current_table)::regclass AND c.relname LIKE '%Redis%'
                                          LOOP
                                              new_name := replace(r.relname, 'Redis', 'Resp');
                                              IF to_regclass(format('%I', new_name)) IS NULL THEN
                                                  EXECUTE format('ALTER INDEX %I RENAME TO %I', r.relname, new_name);
                                              END IF;
                                          END LOOP;

                                          FOR r IN
                                              SELECT c.relname
                                              FROM pg_class c
                                                       JOIN pg_depend d ON d.objid = c.oid AND d.classid = 'pg_class'::regclass
                                                           AND d.refobjid = format('%I', current_table)::regclass
                                              WHERE c.relkind = 'S' AND c.relname LIKE '%Redis%'
                                          LOOP
                                              new_name := replace(r.relname, 'Redis', 'Resp');
                                              IF to_regclass(format('%I', new_name)) IS NULL THEN
                                                  EXECUTE format('ALTER SEQUENCE %I RENAME TO %I', r.relname, new_name);
                                              END IF;
                                          END LOOP;
                                      END LOOP;
                                  END
                                  $$;
                                  """);
        }

        private static void RenameRedisCompoundIdentifiersInComments(Migration migration)
        {
            migration.Execute.Sql("""
                                  DO $$
                                  DECLARE
                                      r record;
                                  BEGIN
                                      FOR r IN
                                          SELECT d.objoid, d.classoid, d.objsubid, d.description
                                          FROM pg_description d
                                                   JOIN pg_class c ON c.oid = d.objoid AND d.classoid = 'pg_class'::regclass
                                                   JOIN pg_namespace n ON n.oid = c.relnamespace
                                          WHERE n.nspname = current_schema() AND c.relkind IN ('r', 'p')
                                            AND d.description ~ 'Redis(?=[A-Z_])'
                                      LOOP
                                          IF r.objsubid = 0 THEN
                                              EXECUTE format('COMMENT ON TABLE %s IS %L', r.objoid::regclass,
                                                             regexp_replace(r.description, 'Redis(?=[A-Z_])', 'Resp', 'g'));
                                          ELSE
                                              EXECUTE format('COMMENT ON COLUMN %s.%I IS %L', r.objoid::regclass,
                                                             (SELECT attname FROM pg_attribute WHERE attrelid = r.objoid AND attnum = r.objsubid),
                                                             regexp_replace(r.description, 'Redis(?=[A-Z_])', 'Resp', 'g'));
                                          END IF;
                                      END LOOP;
                                  END
                                  $$;
                                  """);
        }
    }
}