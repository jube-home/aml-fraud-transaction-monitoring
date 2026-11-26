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


namespace Jube.Migrations.Branches.Observability
{
    using FluentMigrator;

    [Migration(2026112217000000)]
    public class CreateDynamicSqlPerformanceCounter : Migration
    {
        public override void Up()
        {
            Create.Table("DynamicSqlPerformanceCounter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("Consumer").AsString(255).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Executions").AsInt64().Nullable()
                .WithColumn("Failures").AsInt64().Nullable()
                .WithColumn("Timeouts").AsInt64().Nullable()
                .WithColumn("Cancellations").AsInt64().Nullable()
                .WithColumn("RowLimitHits").AsInt64().Nullable()
                .WithColumn("Rows").AsInt64().Nullable()
                .WithColumn("TotalMilliseconds").AsInt64().Nullable()
                .WithColumn("MaximumMilliseconds").AsInt64().Nullable();

            Create.Index().OnTable("DynamicSqlPerformanceCounter").OnColumn("CreatedDate").Ascending();

            Create.Index("IX_DynamicSqlPerformanceCounter_Consumer_CreatedDate")
                .OnTable("DynamicSqlPerformanceCounter")
                .OnColumn("Consumer").Ascending()
                .OnColumn("CreatedDate").Ascending();

            Execute.Sql("""
                        COMMENT ON TABLE public."DynamicSqlPerformanceCounter" IS 'Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took. Never holds SQL text or parameter values.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Instance" IS 'Hostname of the node that wrote this row.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Consumer" IS 'Stable name of the caller that ran the statements, for example AskJooby, DashboardCard, CaseForm or Other.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."CreatedDate" IS 'UTC timestamp this row''s one minute interval was written.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Executions" IS 'Statements executed in this interval, whatever the outcome.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Failures" IS 'Statements that failed for any reason other than a timeout or cancellation.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Timeouts" IS 'Statements stopped by the statement timeout (SQLSTATE 57014) or the client command timeout.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Cancellations" IS 'Statements cancelled by the caller, for example a closed browser tab or a shutdown.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."RowLimitHits" IS 'Statements whose result was truncated or rejected by a row cap.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."Rows" IS 'Rows returned across the statements in this interval.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."TotalMilliseconds" IS 'Total milliseconds spent executing the statements; divide by Executions for the average.';
                        COMMENT ON COLUMN public."DynamicSqlPerformanceCounter"."MaximumMilliseconds" IS 'The slowest single statement in this interval, in milliseconds.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
