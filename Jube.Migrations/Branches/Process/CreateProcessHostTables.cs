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

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026111714000000)]
    public class CreateProcessHostTables : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessHook")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("ScopeId").AsInt32().Nullable()
                .WithColumn("ModeId").AsInt16().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("MessageName").AsString(100).Nullable()
                .WithColumn("VariableMappingJson").AsString(int.MaxValue).Nullable()
                .WithColumn("ReEntrant").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Enabled").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("DedupePerBusinessKey").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("MaxStartsPerMinute").AsInt32().NotNullable().WithDefaultValue(60)
                .WithColumn("MaxConcurrentInstances").AsInt32().NotNullable().WithDefaultValue(100)
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable();

            Create.Index().OnTable("ProcessHook")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("EventKindId").Ascending();

            Create.Table("ProcessOutbox")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("ScopeId").AsInt32().Nullable()
                .WithColumn("BusinessKey").AsString(100).NotNullable()
                .WithColumn("VariablesJson").AsString(int.MaxValue).Nullable()
                .WithColumn("Actor").AsString(255).Nullable()
                .WithColumn("OriginProcessInstanceId").AsString(100).Nullable()
                .WithColumn("CorrelationId").AsGuid().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Attempts").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("NextAttemptDate").AsDateTime().NotNullable()
                .WithColumn("LockedUntilDate").AsDateTime().Nullable()
                .WithColumn("ReasonCode").AsString(64).Nullable()
                .WithColumn("HooksMatched").AsInt32().Nullable()
                .WithColumn("HooksFired").AsInt32().Nullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable();

            Create.Index().OnTable("ProcessOutbox")
                .OnColumn("StatusId").Ascending()
                .OnColumn("NextAttemptDate").Ascending();

            Create.Table("ProcessInstance")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("DefinitionVersionId").AsInt32().NotNullable()
                .WithColumn("BusinessKey").AsString(100).NotNullable()
                .WithColumn("DedupKey").AsString(200).NotNullable()
                .WithColumn("EngineInstanceId").AsString(100).Nullable()
                .WithColumn("StartedUser").AsString(255).NotNullable()
                .WithColumn("RunAsUser").AsString(255).Nullable()
                .WithColumn("HookId").AsInt32().Nullable()
                .WithColumn("OutboxId").AsInt64().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            Create.ForeignKey("FK_ProcessInstance_DefinitionVersionId_ProcessDefinitionVersion_Id")
                .FromTable("ProcessInstance").ForeignColumn("DefinitionVersionId")
                .ToTable("ProcessDefinitionVersion").PrimaryColumn("Id");

            Create.Index("UX_ProcessInstance_Tenant_DedupKey").OnTable("ProcessInstance").WithOptions().Unique()
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("DedupKey").Ascending();

            Create.Index().OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("BusinessKey").Ascending();

            Comment("ProcessHook",
                "A rule that starts a process, or correlates a message into a waiting one, when a platform event of "
                + "a given kind happens, for example when a case is created. Hooks are the only way events reach the "
                + "process engine. A hook may name only a definition whose latest version is approved, and may map "
                + "only the variables the event is declared to expose.");

            Comment("ProcessHook", "EventKindId",
                "The platform event the hook listens to: 1 case created, 2 case status changed, 3 case closed.");

            Comment("ProcessHook", "ScopeId",
                "Narrows the hook to one scope of the event, such as a single case workflow id. Null matches every "
                + "scope.");

            Comment("ProcessHook", "ModeId",
                "1 starts a new process instance, 2 correlates a message into the instance already waiting under "
                + "the event's business key.");

            Comment("ProcessHook", "ReEntrant",
                "False means the hook ignores events that were caused by a process step, which is what stops a "
                + "process that changes a case from starting itself again through the same hook.");

            Comment("ProcessHook", "DedupePerBusinessKey",
                "True means one instance per business key from this hook however many times the event arrives; "
                + "false means one per delivered event.");

            Comment("ProcessHook", "MaxStartsPerMinute",
                "The most instances the hook may start in a minute. Events beyond it are retried later rather than "
                + "dropped.");

            Comment("ProcessHook", "MaxConcurrentInstances",
                "The most instances of the hook's definition that may be running at once. Events beyond it are "
                + "retried later rather than dropped.");

            Comment("ProcessOutbox",
                "Durable queue of platform events waiting to be matched to hooks. A host writes a row in the same "
                + "database transaction as the change that caused it, so the event is never lost, and a background "
                + "starter drains the table with retry and back-off. Dead rows are visible with a reason code.");

            Comment("ProcessOutbox", "StatusId",
                "1 pending, 2 processing, 3 done, 4 dead after repeated failure.");

            Comment("ProcessOutbox", "OriginProcessInstanceId",
                "Set when the event was caused by a step of a running process. Hooks that are not re-entrant ignore "
                + "such events.");

            Comment("ProcessOutbox", "ReasonCode",
                "Why the row is dead or last failed, as a short code rather than error text.");

            Comment("ProcessInstance",
                "Jube's record of each process instance it started, with who started it, which approved version, "
                + "which hook and which event. DedupKey is unique per tenant, so a retried start or a repeated event "
                + "yields the one instance. Live state is read from the engine, not stored here.");

            Comment("ProcessInstance", "DedupKey",
                "Idempotency key for the start. Null engine instance id means the start was recorded but the engine "
                + "has not yet confirmed it; a retry looks the instance up by business key before starting again.");

            Comment("ProcessInstance", "StartedUser",
                "The user a manual start was made by, or the run-as account for a start made by a hook. Agent steps "
                + "run as this user.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{quoted}'");
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"""
                         DO $$
                         BEGIN
                           IF EXISTS (SELECT 1 FROM information_schema.columns
                                      WHERE table_schema = 'public' AND table_name = '{table}'
                                        AND column_name = '{column}') THEN
                             EXECUTE format('COMMENT ON COLUMN public."{table}"."{column}" IS %L', '{quoted}');
                           END IF;
                         END $$;
                         """);
        }
    }
}
