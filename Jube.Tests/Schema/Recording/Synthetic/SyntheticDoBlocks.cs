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

using FluentMigrator;

namespace Jube.Test.Schema.Recording.Synthetic
{
    [Migration(9000000000011)]
    public sealed class SyntheticDoBlocks : Migration
    {
        public const string GuardedComment = """
                                             DO $$
                                             BEGIN
                                               IF EXISTS (SELECT 1 FROM information_schema.tables WHERE table_schema = 'public' AND table_name = 'SyntheticParent') THEN
                                                 EXECUTE format('COMMENT ON TABLE public."SyntheticParent" IS %L', 'A synthetic parent.');
                                               END IF;
                                             END
                                             $$;
                                             """;

        public const string LoopedComment = """
                                            DO $$
                                            DECLARE r record;
                                            BEGIN
                                              FOR r IN SELECT table_name FROM information_schema.columns WHERE column_name = 'Deleted' LOOP
                                                EXECUTE format('COMMENT ON COLUMN public.%I."Deleted" IS %L', r.table_name, 'Logical delete flag.');
                                              END LOOP;
                                            END
                                            $$;
                                            """;

        public const string LiteralDdl = """
                                         DO $$
                                         BEGIN
                                           ALTER TABLE "SyntheticParent" ADD COLUMN IF NOT EXISTS "Literal" text;
                                         END
                                         $$;
                                         """;

        public const string DataWork = """
                                       DO $$
                                       BEGIN
                                         UPDATE "SyntheticParent" SET "Active" = 1;
                                       END
                                       $$;
                                       """;

        public const string RaiseOnly = """
                                        DO $$
                                        BEGIN
                                          RAISE NOTICE 'nothing';
                                        END
                                        $$;
                                        """;

        public override void Up()
        {
            Execute.Sql(GuardedComment);
            Execute.Sql(LoopedComment);
            Execute.Sql(LiteralDdl);
            Execute.Sql(DataWork);
            Execute.Sql(RaiseOnly);
        }

        public override void Down()
        {
        }
    }
}
