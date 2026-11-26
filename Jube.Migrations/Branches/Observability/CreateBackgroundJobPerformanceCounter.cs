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

    [Migration(2026112216000000)]
    public class CreateBackgroundJobPerformanceCounter : Migration
    {
        public override void Up()
        {
            Create.Table("BackgroundJobPerformanceCounter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("Job").AsString(255).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Alive").AsInt32().Nullable()
                .WithColumn("Workers").AsInt32().Nullable()
                .WithColumn("Runs").AsInt64().Nullable()
                .WithColumn("Failures").AsInt64().Nullable()
                .WithColumn("Skipped").AsInt64().Nullable()
                .WithColumn("Items").AsInt64().Nullable()
                .WithColumn("TotalMilliseconds").AsInt64().Nullable()
                .WithColumn("MaximumMilliseconds").AsInt64().Nullable()
                .WithColumn("RunningMilliseconds").AsInt64().Nullable()
                .WithColumn("ConsecutiveFailures").AsInt32().Nullable()
                .WithColumn("LastStartedDate").AsDateTime().Nullable()
                .WithColumn("LastCompletedDate").AsDateTime().Nullable()
                .WithColumn("LastFailedDate").AsDateTime().Nullable()
                .WithColumn("LastError").AsString(500).Nullable();

            Create.Index().OnTable("BackgroundJobPerformanceCounter").OnColumn("CreatedDate").Ascending();

            Create.Index("IX_BackgroundJobPerformanceCounter_Job_CreatedDate")
                .OnTable("BackgroundJobPerformanceCounter")
                .OnColumn("Job").Ascending()
                .OnColumn("CreatedDate").Ascending();

            Execute.Sql("""
                        COMMENT ON TABLE public."BackgroundJobPerformanceCounter" IS 'One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent. Read Alive and RunningMilliseconds first: Alive 0 means the loop or service has ended or faulted, and a large RunningMilliseconds means the cycle in flight has been running that long.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Instance" IS 'Hostname of the node that wrote this row.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Job" IS 'Stable name of the background job, for example CachePruneTask, GraphJobs:Build or Purge:OpenTelemetryMetric.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."CreatedDate" IS 'UTC timestamp this row''s one minute sample was written.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Alive" IS '1 while the job''s loop or service is running, 0 once it has ended or faulted. A 0 on a job that should run forever is a dead job; see LastError.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Workers" IS 'How many loops or tasks sharing this job name are still running at sample time.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Runs" IS 'Cycles or items completed in this minute, successful or not.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Failures" IS 'Runs in this minute that failed.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Skipped" IS 'Runs in this minute that had nothing to do or deferred their work.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."Items" IS 'Things processed in this minute, for example rows purged, events drained or messages relayed.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."TotalMilliseconds" IS 'Total milliseconds spent in runs that completed in this minute; divide by Runs for the average.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."MaximumMilliseconds" IS 'The slowest single run that completed in this minute, in milliseconds.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."RunningMilliseconds" IS 'How long the oldest run still in flight has been running at sample time, in milliseconds; 0 when none is in flight. This is the stuck detector.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."ConsecutiveFailures" IS 'How many runs in a row have failed up to sample time; resets on the next success.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."LastStartedDate" IS 'UTC time the most recent run started, if any since the node started.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."LastCompletedDate" IS 'UTC time the most recent run finished, if any since the node started.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."LastFailedDate" IS 'UTC time of the most recent failure or unexpected end, if any since the node started.';
                        COMMENT ON COLUMN public."BackgroundJobPerformanceCounter"."LastError" IS 'Exception type and message of the most recent failure, truncated; never user data.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
