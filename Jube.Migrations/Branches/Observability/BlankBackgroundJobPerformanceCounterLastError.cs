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

namespace Jube.Migrations.Branches.Observability
{
    [Migration(2026112221000000)]
    public class BlankBackgroundJobPerformanceCounterLastError : Migration
    {
        public override void Up()
        {
            Execute.Sql("""
                        DO $$
                        BEGIN
                            IF to_regclass('public."BackgroundJobPerformanceCounter"') IS NOT NULL THEN
                                UPDATE public."BackgroundJobPerformanceCounter" SET "LastError" = NULL WHERE "LastError" IS NOT NULL;
                                COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."LastError" IS 'Category of the most recent failure followed by a reference to the application log line that carries the full exception, for example DatabaseTimeout (ref 1a2b3c4d). Never the exception text.';
                            END IF;
                        END
                        $$;
                        """);
        }

        public override void Down()
        {
        }
    }
}
