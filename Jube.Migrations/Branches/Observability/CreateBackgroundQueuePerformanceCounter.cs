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

    [Migration(2026112220000000)]
    public class CreateBackgroundQueuePerformanceCounter : Migration
    {
        public override void Up()
        {
            Create.Table("BackgroundQueuePerformanceCounter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Queue").AsString(255).Nullable()
                .WithColumn("Depth").AsInt64().Nullable()
                .WithColumn("MaximumDepth").AsInt64().Nullable()
                .WithColumn("Enqueued").AsInt64().Nullable()
                .WithColumn("Dequeued").AsInt64().Nullable()
                .WithColumn("Dropped").AsInt64().Nullable()
                .WithColumn("OldestMilliseconds").AsInt64().Nullable();

            Create.Index().OnTable("BackgroundQueuePerformanceCounter").OnColumn("CreatedDate").Ascending();

            Create.Index("IX_BackgroundQueuePerformanceCounter_Queue_CreatedDate")
                .OnTable("BackgroundQueuePerformanceCounter")
                .OnColumn("Queue").Ascending()
                .OnColumn("CreatedDate").Ascending();

            Execute.Sql("""
                        COMMENT ON TABLE public."BackgroundQueuePerformanceCounter" IS 'One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped. Read Depth against MaximumDepth and Dropped first: a queue that is deep, or that is dropping, is losing or delaying work. Queue names are stable, for example CaseNarrativeRefreshQueue, GraphBuildQueue, WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Pending, ProcessOutbox:Dead, AMQP:jubeProcesses and ConnectionPool:Busy.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Instance" IS 'Hostname of the node that wrote this row.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."CreatedDate" IS 'UTC timestamp this row''s one minute sample was written.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Queue" IS 'Stable name of the queue, buffer, backlog or gauge, for example GraphBuildQueue, ProcessOutbox:Dead, AMQP:jubeWebhooks, AMQP:jubeWebhooks:Consumers or ConnectionPool:Busy.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Depth" IS 'Items waiting at sample time (rows for the ProcessOutbox queues, messages for the AMQP queues). For the :Consumers and ConnectionPool gauges it is the gauge value itself.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."MaximumDepth" IS 'The highest depth seen in the minute where the queue tracks it cheaply; otherwise equal to Depth.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Enqueued" IS 'Items added in the minute, where the queue already counts them; otherwise 0.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Dequeued" IS 'Items taken out in the minute, where the queue already counts them; otherwise 0.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."Dropped" IS 'Items refused or discarded in the minute because the queue was full, where the queue already counts them; otherwise 0.';
                        COMMENT ON COLUMN public."BackgroundQueuePerformanceCounter"."OldestMilliseconds" IS 'Age of the oldest waiting item at sample time, in milliseconds, where known; null where the queue cannot say.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
