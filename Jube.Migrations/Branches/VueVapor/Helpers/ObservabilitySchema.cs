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

    public static class ObservabilitySchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateBackgroundJobPerformanceCounter(migration);
            CreateBackgroundQueuePerformanceCounter(migration);
            CreateDynamicSqlPerformanceCounter(migration);
            CreateRespMessageQueueDeadLetter(migration);
            CreateRespMessageQueuePerformanceCounter(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterDotNetRuntimeMetric(migration);
            AlterOpenTelemetryExclude(migration);
            AlterOpenTelemetryLogCounter(migration);
        }

        public static void AddIndexesToExistingTables(Migration migration)
        {
            migration.Execute.Sql(
                """CREATE INDEX "IX_WafAttack_RemoteIp_Trgm" ON "WafAttack" USING gin ((lower("RemoteIp")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_WafAttack_UserName_Trgm" ON "WafAttack" USING gin ((lower("UserName")) gin_trgm_ops)""");
        }

        private static void CreateRespMessageQueuePerformanceCounter(Migration migration)
        {
            migration.Create.Table("RespMessageQueuePerformanceCounter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("QueueId").AsInt16().Nullable()
                .WithColumn("Depth").AsInt64().Nullable()
                .WithColumn("Enqueued").AsInt64().Nullable()
                .WithColumn("Processed").AsInt64().Nullable()
                .WithColumn("Requeued").AsInt64().Nullable()
                .WithColumn("DeadLettered").AsInt64().Nullable()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_RespMessageQueuePerformanceCounter_CreatedDate")
                .OnTable("RespMessageQueuePerformanceCounter")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_RespMessageQueuePerformanceCounter_Tenant_CreatedDate")
                .OnTable("RespMessageQueuePerformanceCounter")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "RespMessageQueuePerformanceCounter",
                "One row per tenant, model and message queue held in RESP, per node per minute: how deep the queue was at sample time and how many messages this node put in, took off, returned and dead lettered since its last sample. A row whose figures would all be zero is not written. Depth is the whole queue, the same on every node; the other figures are this node's own.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "TenantRegistryId",
                "Tenant that owns the queue.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "EntityAnalysisModelId",
                "Identity of the model of the queue; null for the tag queue, which is one per tenant.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "QueueId",
                "Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "Depth",
                "Messages waiting in the queue at sample time, not counting those a node holds in hand.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "Enqueued",
                "Messages this node put into the queue since its last sample.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "Processed",
                "Messages this node acknowledged, and so took off the queue, since its last sample, those it dead lettered included.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "Requeued",
                "Messages this node returned to the head of the queue after a failure since its last sample.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "DeadLettered",
                "Messages this node wrote to the dead letter table since its last sample.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "Instance",
                "Hostname of the node that wrote this row.");
            SchemaComment.OnColumn(migration, "RespMessageQueuePerformanceCounter", "CreatedDate",
                "UTC timestamp this row's sample was written.");
        }

        private static void CreateRespMessageQueueDeadLetter(Migration migration)
        {
            migration.Create.Table("RespMessageQueueDeadLetter")
                .WithColumn("DeadLetterGuid").AsGuid().Nullable()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("EntityAnalysisModelGuid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("QueueId").AsInt16().Nullable()
                .WithColumn("ReasonId").AsInt16().Nullable()
                .WithColumn("EntityAnalysisModelInstanceEntryGuid").AsGuid().Nullable()
                .WithColumn("SqlState").AsString(255).Nullable()
                .WithColumn("Error").AsString(int.MaxValue).Nullable()
                .WithColumn("Body").AsBinary(int.MaxValue).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("ReplayedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_RespMessageQueueDeadLetter_CreatedDate").OnTable("RespMessageQueueDeadLetter")
                .OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "RespMessageQueueDeadLetter",
                "Queued messages the database rejected for a reason that can never succeed, or that could not be read, kept with the error so an operator can replay them. Normally empty.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "DeadLetterGuid",
                "Identity of the dead letter, used to mark it once an operator has replayed it.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "TenantRegistryId",
                "Tenant that owns the queue the message was taken from.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "EntityAnalysisModelGuid",
                "Model of the queue the message was taken from.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "EntityAnalysisModelId",
                "Identity of the model of the queue the message was taken from.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "QueueId",
                "Enumeration (RespMessageQueueName): 1 Archive, 2 Case, 3 Activation watcher, 4 Notification, 5 Webhook, 6 Process, 7 Tag, 8 Asynchronous invocation, 9 Graph, 10 Hold leg.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "ReasonId",
                "Enumeration (RespMessageQueueDeadLetterReason): 1 Integrity violation, 2 Data rejected, 3 Undeserialisable, 4 Set aside by operator, 5 Model removed, 6 Archive row not found, 7 Destination rejected, 8 Processing failed.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "EntityAnalysisModelInstanceEntryGuid",
                "Transaction the message belongs to, null where the message could not be read.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "SqlState",
                "Postgres error code of the rejection, null where the database was not the cause.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "Error",
                "Error text of the rejection, for operators with database access only.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "Body",
                "The message exactly as queued, in MessagePack, kept so it can be replayed.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "CreatedDate",
                "When the message was set aside, in UTC.");
            SchemaComment.OnColumn(migration, "RespMessageQueueDeadLetter", "ReplayedDate",
                "When a replay command dealt with this message, in UTC. Null while it is waiting; a row with a value is no longer replayed and is removed by the retention purge.");
        }

        private static void CreateBackgroundJobPerformanceCounter(Migration migration)
        {
            migration.Create.Table("BackgroundJobPerformanceCounter")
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

            migration.Create.Index("IX_BackgroundJobPerformanceCounter_CreatedDate")
                .OnTable("BackgroundJobPerformanceCounter")
                .OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_BackgroundJobPerformanceCounter_Instance_Trgm" ON "BackgroundJobPerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops)""");

            migration.Create.Index("IX_BackgroundJobPerformanceCounter_Job_CreatedDate")
                .OnTable("BackgroundJobPerformanceCounter")
                .OnColumn("Job").Ascending().OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_BackgroundJobPerformanceCounter_Job_Trgm" ON "BackgroundJobPerformanceCounter" USING gin ((lower("Job")) gin_trgm_ops)""");

            SchemaComment.OnTable(migration, "BackgroundJobPerformanceCounter",
                "One row per background job per node per minute, written even when the job did nothing so that a dead or stuck job is visible instead of absent. Read Alive and RunningMilliseconds first: Alive 0 means the loop or service has ended or faulted, and a large RunningMilliseconds means the cycle in flight has been running that long.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Instance",
                "Hostname of the node that wrote this row.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Job",
                "Stable name of the background job, for example CachePruneTask, GraphJobs:Build or Purge:OpenTelemetryMetric.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "CreatedDate",
                "UTC timestamp this row's one minute sample was written.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Alive",
                "1 while the job's loop or service is running, 0 once it has ended or faulted. A 0 on a job that should run forever is a dead job; see LastError.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Workers",
                "How many loops or tasks sharing this job name are still running at sample time.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Runs",
                "Cycles or items completed in this minute, successful or not.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Failures",
                "Runs in this minute that failed.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Skipped",
                "Runs in this minute that had nothing to do or deferred their work.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "Items",
                "Things processed in this minute, for example rows purged, events drained or messages relayed.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "TotalMilliseconds",
                "Total milliseconds spent in runs that completed in this minute; divide by Runs for the average.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "MaximumMilliseconds",
                "The slowest single run that completed in this minute, in milliseconds.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "RunningMilliseconds",
                "How long the oldest run still in flight has been running at sample time, in milliseconds; 0 when none is in flight. This is the stuck detector.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "ConsecutiveFailures",
                "How many runs in a row have failed up to sample time; resets on the next success.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "LastStartedDate",
                "UTC time the most recent run started, if any since the node started.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "LastCompletedDate",
                "UTC time the most recent run finished, if any since the node started.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "LastFailedDate",
                "UTC time of the most recent failure or unexpected end, if any since the node started.");
            SchemaComment.OnColumn(migration, "BackgroundJobPerformanceCounter", "LastError",
                "Category of the most recent failure followed by a reference to the application log line that carries the full exception, for example DatabaseTimeout (ref 1a2b3c4d). Never the exception text.");
        }

        private static void CreateBackgroundQueuePerformanceCounter(Migration migration)
        {
            migration.Create.Table("BackgroundQueuePerformanceCounter")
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

            migration.Create.Index("IX_BackgroundQueuePerformanceCounter_CreatedDate")
                .OnTable("BackgroundQueuePerformanceCounter")
                .OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_BackgroundQueuePerformanceCounter_Instance_Trgm" ON "BackgroundQueuePerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops)""");

            migration.Create.Index("IX_BackgroundQueuePerformanceCounter_Queue_CreatedDate")
                .OnTable("BackgroundQueuePerformanceCounter")
                .OnColumn("Queue").Ascending().OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_BackgroundQueuePerformanceCounter_Queue_Trgm" ON "BackgroundQueuePerformanceCounter" USING gin ((lower("Queue")) gin_trgm_ops)""");

            SchemaComment.OnTable(migration, "BackgroundQueuePerformanceCounter",
                "One row per queue, buffer, backlog or pool gauge per node per minute: how deep it was at sample time, how deep it got, what went in, what came out and what was dropped. Read Depth against MaximumDepth and Dropped first: a queue that is deep, or that is dropping, is losing or delaying work. Queue names are stable, for example CaseNarrativeRefreshQueue, WafAttackCapture, ApplicationLogCapture, ProcessOutbox:Pending, ProcessOutbox:Dead, AMQP:jubeProcesses and ConnectionPool:Busy.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Instance",
                "Hostname of the node that wrote this row.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "CreatedDate",
                "UTC timestamp this row's one minute sample was written.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Queue",
                "Stable name of the queue, buffer, backlog or gauge, for example ProcessOutbox:Dead, AMQP:jubeWebhooks, AMQP:jubeWebhooks:Consumers or ConnectionPool:Busy.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Depth",
                "Items waiting at sample time (rows for the ProcessOutbox queues, messages for the AMQP queues). For the :Consumers and ConnectionPool gauges it is the gauge value itself.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "MaximumDepth",
                "The highest depth seen in the minute where the queue tracks it cheaply; otherwise equal to Depth.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Enqueued",
                "Items added in the minute, where the queue already counts them; otherwise 0.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Dequeued",
                "Items taken out in the minute, where the queue already counts them; otherwise 0.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "Dropped",
                "Items refused or discarded in the minute because the queue was full, where the queue already counts them; otherwise 0.");
            SchemaComment.OnColumn(migration, "BackgroundQueuePerformanceCounter", "OldestMilliseconds",
                "Age of the oldest waiting item at sample time, in milliseconds, where known; null where the queue cannot say.");
        }

        private static void CreateDynamicSqlPerformanceCounter(Migration migration)
        {
            migration.Create.Table("DynamicSqlPerformanceCounter")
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

            migration.Create.Index("IX_DynamicSqlPerformanceCounter_Consumer_CreatedDate")
                .OnTable("DynamicSqlPerformanceCounter")
                .OnColumn("Consumer").Ascending().OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_DynamicSqlPerformanceCounter_Consumer_Trgm" ON "DynamicSqlPerformanceCounter" USING gin ((lower("Consumer")) gin_trgm_ops)""");

            migration.Create.Index("IX_DynamicSqlPerformanceCounter_CreatedDate")
                .OnTable("DynamicSqlPerformanceCounter").OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_DynamicSqlPerformanceCounter_Instance_Trgm" ON "DynamicSqlPerformanceCounter" USING gin ((lower("Instance")) gin_trgm_ops)""");

            SchemaComment.OnTable(migration, "DynamicSqlPerformanceCounter",
                "Per consumer per node per minute, written only when there was activity: how many dynamic SQL statements (Ask Jooby, dashboards, case forms and checklists, seeded case queries and so on) ran through the guarded read only executor, how many failed, timed out, were cancelled or hit a row cap, and how long they took. Never holds SQL text or parameter values.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Instance",
                "Hostname of the node that wrote this row.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Consumer",
                "Stable name of the caller that ran the statements, for example AskJooby, DashboardCard, CaseForm or Other.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "CreatedDate",
                "UTC timestamp this row's one minute interval was written.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Executions",
                "Statements executed in this interval, whatever the outcome.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Failures",
                "Statements that failed for any reason other than a timeout or cancellation.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Timeouts",
                "Statements stopped by the statement timeout (SQLSTATE 57014) or the client command timeout.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Cancellations",
                "Statements cancelled by the caller, for example a closed browser tab or a shutdown.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "RowLimitHits",
                "Statements whose result was truncated or rejected by a row cap.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "Rows",
                "Rows returned across the statements in this interval.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "TotalMilliseconds",
                "Total milliseconds spent executing the statements; divide by Executions for the average.");
            SchemaComment.OnColumn(migration, "DynamicSqlPerformanceCounter", "MaximumMilliseconds",
                "The slowest single statement in this interval, in milliseconds.");
        }

        private static void AlterDotNetRuntimeMetric(Migration migration)
        {
            migration.Alter.Table("DotNetRuntimeMetric")
                .AddColumn("ThreadPoolWorkerThreadsBusy").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "DotNetRuntimeMetric", "ThreadPoolWorkerThreadsBusy",
                "ThreadPool worker threads busy at the moment of the sample: ThreadPoolWorkerThreadsMax less ThreadPoolWorkerThreadsAvailable. Read beside ThreadPoolQueueLength to spot thread pool starvation.");
        }

        private static void AlterOpenTelemetryExclude(Migration migration)
        {
            migration.Alter.Table("OpenTelemetryExclude")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "OpenTelemetryExclude", "Description",
                "Optional free text the user enters to describe what this Open Telemetry Exclude is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterOpenTelemetryLogCounter(Migration migration)
        {
            migration.Alter.Table("OpenTelemetryLogCounter")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "OpenTelemetryLogCounter", "Description",
                "Optional free text the user enters to describe what this Open Telemetry Log Counter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }
    }
}