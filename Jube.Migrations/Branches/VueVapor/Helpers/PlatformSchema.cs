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

    public static class PlatformSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateEnvironmentSetting(migration);
            CreateEnvironmentSettingVersion(migration);
            CreateErasureRequest(migration);
            CreateFirstResponderInstance(migration);
            CreateFirstResponderResult(migration);
            CreateFirstResponderThreshold(migration);
            CreateFirstResponderThresholdVersion(migration);
            CreatePlatformHold(migration);
            CreatePlatformHoldNode(migration);
            CreatePlatformHoldVersion(migration);
            CreateRagHash(migration);
            CreateRespOrchestratorEvent(migration);
            CreateRespOrchestratorQuorum(migration);
            CreateRespOrchestratorStatus(migration);
            CreateUploadScanEvent(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_EnvironmentSettingVersion_EnvironmentSettingId_EnvironmentSe")
                .FromTable("EnvironmentSettingVersion").ForeignColumn("EnvironmentSettingId")
                .ToTable("EnvironmentSetting").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_FirstResponderResult_FirstResponderInstance")
                .FromTable("FirstResponderResult").ForeignColumn("FirstResponderInstanceId")
                .ToTable("FirstResponderInstance").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_FirstResponderThresholdVersion_FirstResponderThreshold")
                .FromTable("FirstResponderThresholdVersion").ForeignColumn("FirstResponderThresholdId")
                .ToTable("FirstResponderThreshold").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_PlatformHoldVersion_PlatformHoldId_PlatformHold_Id")
                .FromTable("PlatformHoldVersion").ForeignColumn("PlatformHoldId")
                .ToTable("PlatformHold").PrimaryColumn("Id");
        }

        private static void CreateEnvironmentSetting(Migration migration)
        {
            migration.Create.Table("EnvironmentSetting")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Instance").AsString(255).NotNullable()
                .WithColumn("Key").AsString(100).NotNullable()
                .WithColumn("Value").AsString(4000).Nullable()
                .WithColumn("SourceId").AsInt16().NotNullable()
                .WithColumn("OverrideValue").AsString(4000).Nullable()
                .WithColumn("ReportedDate").AsDateTime().NotNullable()
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(450).Nullable();

            migration.Create.Index("UX_EnvironmentSetting_Guid").OnTable("EnvironmentSetting").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            migration.Create.Index("UX_EnvironmentSetting_Instance_Key").OnTable("EnvironmentSetting")
                .OnColumn("Instance").Ascending().OnColumn("Key").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "EnvironmentSetting",
                "One setting of the platform as one running instance (one node, named by its host name) reports it, with the override a landlord has set for it centrally. Each instance writes a row for every setting when it starts and again whenever what it is running changes, so the table shows what every node is running. A node reads its own overrides on a timer and applies them to the running process; an override is applied after boot, so the value in the compose file or environment must also be changed before the next restart when it names something that no longer exists. The table holds no secrets: the value reported is always the value before any [@Token@] placeholder is replaced, so the placeholder is stored and never the secret it names. Nothing in this table is ever removed physically; clearing an override empties OverrideValue.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "Guid", "The public identity of the row.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "Instance",
                "The instance that reports the setting: the host name of the node. Rows of an instance that has stopped remain, with the date it last reported.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "Key",
                "The name of the setting, the same as its environment variable, such as ConnectionString or EnvironmentSettingRefreshSeconds. Only a registered setting is ever written.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "Value",
                "What the instance is running, before any [@Token@] placeholder is replaced with the content of its secret file. Null when the setting has no value.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "SourceId",
                "Enumeration (EnvironmentSettingSource): 1 Default, the value in the code; 2 Environment variable, the value the process was started with; 3 Override, the value a landlord set in this table and the instance applied.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "OverrideValue",
                "The value a landlord has asked this instance to run, replacing the environment variable. Null when there is no override.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "ReportedDate",
                "UTC. When the instance last reported this row.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "Version",
                "The number of the latest change made to the override of this row, counting every set and clear. It does not change when the instance reports, so it is safe to use to stop two landlords saving over each other.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "CreatedDate",
                "UTC. When the instance first reported the setting.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "CreatedUser",
                "Who created the row. Administrator for a row an instance reported itself.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "UpdatedDate",
                "UTC. When the override was last changed.");
            SchemaComment.OnColumn(migration, "EnvironmentSetting", "UpdatedUser",
                "The landlord user who last changed the override.");
        }

        private static void CreateEnvironmentSettingVersion(Migration migration)
        {
            migration.Create.Table("EnvironmentSettingVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("EnvironmentSettingId").AsInt32().NotNullable()
                .WithColumn("Instance").AsString(255).NotNullable()
                .WithColumn("Key").AsString(100).NotNullable()
                .WithColumn("OverrideValue").AsString(4000).Nullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("ActionId").AsInt16().NotNullable()
                .WithColumn("AllInstances").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable();

            migration.Create.Index("UX_EnvironmentSettingVersion_Instance_Key_Version")
                .OnTable("EnvironmentSettingVersion")
                .OnColumn("Instance").Ascending().OnColumn("Key").Ascending().OnColumn("Version").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "EnvironmentSettingVersion",
                "The append only history of every change made to the override of a setting: one row per set and clear, with who made it and when. The (instance, key, version) triple is unique, which is what stops two landlords saving over each other silently.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "EnvironmentSettingId",
                "The setting row the change was made to, matching EnvironmentSetting.Id.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "Instance",
                "The instance the change applied to.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "Key",
                "The name of the setting the change applied to.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "OverrideValue",
                "The override the setting took with this change; null when the change cleared the override.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "Version",
                "The number of the change for this instance and key.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "ActionId",
                "Enumeration (EnvironmentSettingAction): 1 Set, an override was set; 2 Clear, the override was removed.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "AllInstances",
                "1 when the landlord applied the change to every instance that reports the key in one action, otherwise 0.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "CreatedDate",
                "UTC. When the change was made.");
            SchemaComment.OnColumn(migration, "EnvironmentSettingVersion", "CreatedUser",
                "The landlord user who made the change.");
        }

        private static void CreateErasureRequest(Migration migration)
        {
            migration.Create.Table("ErasureRequest")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("KeyName").AsString(200).NotNullable()
                .WithColumn("KeyValue").AsString(500).NotNullable()
                .WithColumn("Reason").AsString(1000).NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("RefusalReasonId").AsInt16().Nullable()
                .WithColumn("ArchiveRowsFound").AsInt32().Nullable()
                .WithColumn("ArchiveRowsRemoved").AsInt32().Nullable()
                .WithColumn("GraphNodesRemoved").AsInt32().Nullable()
                .WithColumn("GraphEdgesRemoved").AsInt32().Nullable()
                .WithColumn("CasePayloadsNulled").AsInt32().Nullable()
                .WithColumn("RequestedUser").AsString().NotNullable()
                .WithColumn("RequestedDate").AsDateTime().NotNullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionNote").AsString(1000).Nullable()
                .WithColumn("ExecutedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_ErasureRequest_Guid").OnTable("ErasureRequest").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            migration.Create.Index("IX_ErasureRequest_State").OnTable("ErasureRequest").OnColumn("TenantRegistryId")
                .Ascending().OnColumn("StateId").Ascending();

            SchemaComment.OnTable(migration, "ErasureRequest",
                "A governed request to erase everything held about one subject, identified by an archive key name and value. A second person approves it, and the engine then removes the archived transactions, their keys, tags and versions, the subject's graph nodes and edges, and nulls the payload copy on closed cases. The row is kept as the record of the erasure with its counts, and holds no personal data other than the key value itself.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "TenantRegistryId",
                "The tenant the subject belongs to.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "KeyName",
                "The archive key name the subject is identified by, for example AccountId.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "KeyValue",
                "The key value of the subject, exactly as archived.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "Reason",
                "Why the erasure was requested, for example the data subject request reference.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "StateId",
                "Enumeration (ErasureState): 1 Pending approval, 2 Approved and waiting for the engine, 3 Executed, 4 Rejected, 5 Retracted, 6 Refused.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "RefusalReasonId",
                "Enumeration (ErasureRefusalReason): 1 Legal hold, 2 Open case, 3 Inside the retention minimum, 4 Nothing found. Set when the state is Refused.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "ArchiveRowsFound",
                "How many archived transactions matched the subject when the request was made or executed.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "ArchiveRowsRemoved",
                "How many archived transactions were removed.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "GraphNodesRemoved",
                "How many graph nodes for the subject were removed.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "GraphEdgesRemoved",
                "How many graph edges touching those nodes were removed.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "CasePayloadsNulled",
                "How many closed cases had their copy of the payload cleared. The cases themselves are kept.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "RequestedUser", "Who asked. Never the approver.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "RequestedDate", "UTC. When it was asked.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "DecidedUser",
                "Who approved, rejected or retracted it.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "DecidedDate", "UTC. When it was decided.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "DecisionNote", "The reason given with the decision.");
            SchemaComment.OnColumn(migration, "ErasureRequest", "ExecutedDate",
                "UTC. When the engine executed or refused it.");
        }

        private static void CreateFirstResponderInstance(Migration migration)
        {
            migration.Create.Table("FirstResponderInstance")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("WindowFromDate").AsDateTime().NotNullable()
                .WithColumn("WindowToDate").AsDateTime().NotNullable()
                .WithColumn("ContrastFromDate").AsDateTime().NotNullable()
                .WithColumn("ContrastToDate").AsDateTime().NotNullable()
                .WithColumn("ChecksEvaluated").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AlertCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("NoteCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("NewAlertCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("SourcesFailed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ResultsDropped").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CatalogueHash").AsString(64).NotNullable()
                .WithColumn("ThresholdHash").AsString(64).Nullable()
                .WithColumn("Progress").AsDouble().NotNullable().WithDefaultValue(0)
                .WithColumn("Error").AsString(500).Nullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartedDate").AsDateTime().Nullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable()
                .WithColumn("HeartbeatDate").AsDateTime().Nullable()
                .WithColumn("ClaimedBy").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(450).Nullable()
                .WithColumn("CancelRequested").AsInt16().Nullable();

            migration.Create.Index("IX_FirstResponderInstance_CreatedDate").OnTable("FirstResponderInstance")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_FirstResponderInstance_Guid").OnTable("FirstResponderInstance").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            migration.Create.Index("IX_FirstResponderInstance_StatusId_CreatedDate").OnTable("FirstResponderInstance")
                .OnColumn("StatusId").Ascending().OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "FirstResponderInstance",
                "One run of the first responder report: every deterministic platform check evaluated over a window of time, with only the checks that matched written to FirstResponderResult. Platform wide, for the landlord; it holds no tenant data.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "Guid", "The public identity of the run.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "StatusId",
                "Enumeration (FirstResponderInstanceStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "CancelRequested",
                "1 when the user has asked the run to stop; the node running it stops within seconds and sets the status to Cancelled.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "WindowFromDate",
                "UTC. The start of the window the checks read.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "WindowToDate",
                "UTC. The end of the window the checks read.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ContrastFromDate",
                "UTC. The start of the contrast window: the period the same checks are also evaluated over, so that a departure from it can be seen. By default the period of the same length immediately before the window.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ContrastToDate",
                "UTC. The end of the contrast window.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ChecksEvaluated",
                "How many check evaluations were made, one per check and subject, whether or not they matched.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "AlertCount",
                "How many evaluations matched with severity Alert.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "NoteCount",
                "How many evaluations matched with severity Note.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "NewAlertCount",
                "How many of the alerts did not also match in the contrast window, so are new since it.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "SourcesFailed",
                "How many check sources could not be read. Each is also written as an alert result.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ResultsDropped",
                "How many matching evaluations were not written because the run reached its cap on results.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "CatalogueHash",
                "SHA-256 of the check keys, comparisons and default thresholds that ran, so two runs can be known to have used the same catalogue.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ThresholdHash",
                "SHA-256 of the threshold overrides in force when the run started, each check key with its override value and whether it was evaluated, so two runs can be known to have used the same overrides. Null when no override was in force and every check used its default.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "Progress",
                "The share of check sources completed, from 0 to 1.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "Error",
                "A plain reason a failed run failed; never database text.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "CreatedUser",
                "The landlord user who asked for the run.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "CreatedDate",
                "UTC. When the run was asked for.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "StartedDate",
                "UTC. When a node began the run. Null while it is pending.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "CompletedDate",
                "UTC. When the run succeeded or failed. Null until then.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "HeartbeatDate",
                "UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "ClaimedBy", "The node that claimed the run.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "Deleted",
                "1 when the run has been logically deleted, otherwise 0.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "DeletedDate",
                "UTC. When the run was logically deleted.");
            SchemaComment.OnColumn(migration, "FirstResponderInstance", "DeletedUser",
                "The user who logically deleted the run.");
        }

        private static void CreateFirstResponderResult(Migration migration)
        {
            migration.Create.Table("FirstResponderResult")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("FirstResponderInstanceId").AsInt64().NotNullable()
                .WithColumn("CheckKey").AsString(200).NotNullable()
                .WithColumn("FamilyId").AsInt16().NotNullable()
                .WithColumn("SeverityId").AsInt16().NotNullable()
                .WithColumn("Subject").AsString(500).Nullable()
                .WithColumn("Value").AsDouble().NotNullable()
                .WithColumn("Threshold").AsDouble().NotNullable()
                .WithColumn("ComparisonId").AsInt16().NotNullable()
                .WithColumn("ThresholdSourceId").AsInt16().NotNullable()
                .WithColumn("Unit").AsString(50).Nullable()
                .WithColumn("SampleCount").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("BaselineMean").AsDouble().Nullable()
                .WithColumn("BaselineStandardDeviation").AsDouble().Nullable()
                .WithColumn("ContrastValue").AsDouble().Nullable()
                .WithColumn("ContrastMatched").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_FirstResponderResult_CreatedDate").OnTable("FirstResponderResult")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_FirstResponderResult_FirstResponderInstanceId").OnTable("FirstResponderResult")
                .OnColumn("FirstResponderInstanceId").Ascending().OnColumn("SeverityId").Ascending();

            SchemaComment.OnTable(migration, "FirstResponderResult",
                "One check that matched in a first responder run: the value it reduced to, the threshold it was compared with and the subject it was about. Checks that did not match are not written.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "FirstResponderInstanceId",
                "The run, matching FirstResponderInstance.Id.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "CheckKey",
                "The stable key of the check in the code catalogue, for example Runtime.ThreadPoolQueueLength.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "FamilyId",
                "Enumeration (FirstResponderFamily): 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby, 17 Baseline.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "SeverityId",
                "Enumeration (FirstResponderSeverity): 1 Alert, 2 Note.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "Subject",
                "What the value is about: a node, a model, a queue, a job, a server or a container. Empty when the check is about the platform as a whole.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "Value",
                "The single continuous value the check reduced to over the window.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "Threshold",
                "The threshold the value was compared with.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "ComparisonId",
                "Enumeration (FirstResponderComparison): 1 Above, the check matches when the value is greater than the threshold; 2 Below, when it is less; 3 At or above; 4 At or below.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "ThresholdSourceId",
                "Enumeration (FirstResponderThresholdSource): 1 Default, the threshold in the code catalogue; 2 Override, a threshold set by a landlord.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "Unit",
                "The unit of the value and the threshold, for example count, percent, seconds or milliseconds.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "SampleCount",
                "How many stored samples the value was reduced from.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "BaselineMean",
                "For a baseline check, the mean of the retained history before the window.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "BaselineStandardDeviation",
                "For a baseline check, the standard deviation of the retained history before the window.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "ContrastValue",
                "The value the same check reduced to for the same subject over the contrast window. Empty when there was nothing to evaluate there.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "ContrastMatched",
                "1 when the contrast value also crossed the threshold, so the match is ongoing; 0 when it did not, so the match is new; empty when there is no contrast value.");
            SchemaComment.OnColumn(migration, "FirstResponderResult", "CreatedDate",
                "UTC. When the result was written.");
        }

        private static void CreateFirstResponderThreshold(Migration migration)
        {
            migration.Create.Table("FirstResponderThreshold")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("OverrideValue").AsDouble().Nullable()
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(450).Nullable();

            migration.Create.Index("UX_FirstResponderThreshold_Guid").OnTable("FirstResponderThreshold")
                .OnColumn("Guid").Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_FirstResponderThreshold_Key" ON "FirstResponderThreshold" ("Key") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "FirstResponderThreshold",
                "An override a landlord has made to one check of the first responder catalogue, for the whole installation. A row exists only for a check that has been overridden; a check with no live row uses the threshold in the code catalogue. The meaning, comparison, unit and default threshold of each key are held in the code catalogue, not in this table. Resetting a check to its default logically deletes the row; nothing is removed physically.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "Guid", "The public identity of the row.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "Key",
                "The stable key of the check in the code catalogue, for example Runtime.CpuShare, matching FirstResponderResult.CheckKey. A key the catalogue no longer knows is ignored.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "OverrideValue",
                "The threshold a landlord has asked the check to use instead of the default in the code, in the unit of the check. Null when the override only switches the check off.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "Active",
                "1 when the check is evaluated; 0 when a landlord has switched it off, so it is never compared and never matches.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "Version",
                "The number of the latest change made to this check, counting every set, reset and revert. It continues to increase after a reset, and is what stops two landlords saving over each other.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "CreatedDate",
                "UTC. When the override was first made.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "CreatedUser",
                "The landlord user who first made the override.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "UpdatedDate",
                "UTC. When the override was last changed.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "UpdatedUser",
                "The landlord user who last changed the override.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "Deleted",
                "0 for a live override; 1 once it has been reset to the default.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "DeletedDate",
                "UTC. When the override was reset.");
            SchemaComment.OnColumn(migration, "FirstResponderThreshold", "DeletedUser",
                "The landlord user who reset the override.");
        }

        private static void CreateFirstResponderThresholdVersion(Migration migration)
        {
            migration.Create.Table("FirstResponderThresholdVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("FirstResponderThresholdId").AsInt32().NotNullable()
                .WithColumn("Key").AsString(200).NotNullable()
                .WithColumn("OverrideValue").AsDouble().Nullable()
                .WithColumn("Active").AsInt16().NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("ActionId").AsInt16().NotNullable()
                .WithColumn("RevertedFromVersion").AsInt32().Nullable()
                .WithColumn("ChangeNote").AsString(500).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable();

            migration.Create.Index("UX_FirstResponderThresholdVersion_Key_Version")
                .OnTable("FirstResponderThresholdVersion")
                .OnColumn("Key").Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "FirstResponderThresholdVersion",
                "The append only history of every change made to the threshold of a first responder check: one row per set, reset and revert, with who made it, when, and the optional note they gave. The (key, version) pair is unique, which is what stops two landlords saving over each other silently.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "FirstResponderThresholdId",
                "The override row the change was made to, matching FirstResponderThreshold.Id. After a reset and a later new override these differ for the same key.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "Key",
                "The key of the check the change applied to.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "OverrideValue",
                "The threshold the check took with this change; null when the change was a reset or only switched the check off.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "Active",
                "1 when the check was left evaluated by this change, 0 when it was switched off.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "Version",
                "The number of the change for this key.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "ActionId",
                "Enumeration (FirstResponderThresholdAction): 1 Set, an override was set; 2 Reset, the check went back to its default; 3 Revert, the override of an earlier version was restored.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "RevertedFromVersion",
                "For a revert, the version number whose override was restored. Null for any other action.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "ChangeNote",
                "The reason the landlord gave for the change, up to 500 characters. Optional.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "CreatedDate",
                "UTC. When the change was made.");
            SchemaComment.OnColumn(migration, "FirstResponderThresholdVersion", "CreatedUser",
                "The landlord user who made the change.");
        }

        private static void CreatePlatformHold(Migration migration)
        {
            migration.Create.Table("PlatformHold")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Held").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Reason").AsString(500).Nullable()
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(450).Nullable();

            migration.Create.Index("UX_PlatformHold_Guid").OnTable("PlatformHold").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "PlatformHold",
                "The platform hold switch: always exactly one row. While Held is true every node parks the transaction flow and every looping task at its next pause point, so that the database or the cache can be migrated underneath a running platform without losing a transaction. Pages and calls to the application programming interface other than those needed to release the hold are turned away with a maintenance response. The row is read by every node on a short timer and once at boot, so it is the one place the switch lives. Nothing in this table is ever removed physically.");
            SchemaComment.OnColumn(migration, "PlatformHold", "Guid", "The public identity of the row.");
            SchemaComment.OnColumn(migration, "PlatformHold", "Held",
                "True while the platform is held. False when it is running as normal.");
            SchemaComment.OnColumn(migration, "PlatformHold", "Reason",
                "Why the platform was held, written by the landlord who held it. Required when Held is set to true. Kept when the hold is released, so the row shows the reason for the latest hold.");
            SchemaComment.OnColumn(migration, "PlatformHold", "Version",
                "The number of the latest change made to the switch, counting every hold and release. It is the guard that stops two landlords saving over each other.");
            SchemaComment.OnColumn(migration, "PlatformHold", "CreatedDate",
                "UTC. When the row was created, by the migration.");
            SchemaComment.OnColumn(migration, "PlatformHold", "CreatedUser",
                "Who created the row. Administrator, as the migration made it.");
            SchemaComment.OnColumn(migration, "PlatformHold", "UpdatedDate", "UTC. When the switch was last changed.");
            SchemaComment.OnColumn(migration, "PlatformHold", "UpdatedUser",
                "The landlord user who last changed the switch.");
        }

        private static void CreatePlatformHoldNode(Migration migration)
        {
            migration.Create.Table("PlatformHoldNode")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Instance").AsString(255).NotNullable()
                .WithColumn("ReportedDate").AsDateTime().NotNullable()
                .WithColumn("AppliedVersion").AsInt32().NotNullable()
                .WithColumn("Held").AsBoolean().NotNullable()
                .WithColumn("InvokeInFlight").AsInt32().NotNullable()
                .WithColumn("JobsRunning").AsInt32().NotNullable()
                .WithColumn("RequestsInFlight").AsInt32().NotNullable()
                .WithColumn("Quiesced").AsBoolean().NotNullable()
                .WithColumn("Stopped").AsBoolean().NotNullable().WithDefaultValue(false);

            migration.Create.Index("UX_PlatformHoldNode_Instance").OnTable("PlatformHoldNode").OnColumn("Instance")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "PlatformHoldNode",
                "What each node of the platform reports about the platform hold: one row per instance (the host name of the node). A node writes its row when its report changes and refreshes its date every thirty seconds as a heartbeat. A landlord waits for Quiesced on every live node before migrating a store; a node that is marked Stopped, or whose date is older than two minutes, is ignored. Rows of an instance that has stopped remain, with the date it last reported. Nothing in this table is ever removed physically.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "Instance",
                "The host name of the node that reports.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "ReportedDate",
                "UTC. When the node last wrote this row. A node writes when its report changes and otherwise refreshes the date every thirty seconds, which is the heartbeat that tells a running node from one that crashed.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "AppliedVersion",
                "The version of the platform hold switch the node has applied to itself.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "Held",
                "True when the node is itself holding, false when it is running as normal.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "InvokeInFlight",
                "The number of transactions past the gate and being processed on the node.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "JobsRunning",
                "The number of runs of background jobs in flight on the node, not counting the platform hold monitor and the environment settings refresh, which are exempt from the hold.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "RequestsInFlight",
                "The number of interactive requests being served by the node.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "Quiesced",
                "True when the node is held and no transaction, background job run or interactive request is in flight on it, so it is safe to migrate a store underneath it.");
            SchemaComment.OnColumn(migration, "PlatformHoldNode", "Stopped",
                "True when the node was stopped in an orderly way and marked its own row on the way out, so it is ignored when deciding whether it is safe to migrate a store. Cleared again when the node starts. A node that crashed cannot mark its row: it is ignored instead once ReportedDate is older than the same two minutes the model synchronisation page allows a node.");
        }

        private static void CreatePlatformHoldVersion(Migration migration)
        {
            migration.Create.Table("PlatformHoldVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("PlatformHoldId").AsInt32().NotNullable()
                .WithColumn("Held").AsBoolean().NotNullable()
                .WithColumn("Reason").AsString(500).Nullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable();

            migration.Create.Index("UX_PlatformHoldVersion_PlatformHoldId_Version").OnTable("PlatformHoldVersion")
                .OnColumn("PlatformHoldId").Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "PlatformHoldVersion",
                "The append only history of every change made to the platform hold switch: one row per hold and per release, with who made it, when and why. The (platform hold, version) pair is unique, which is what stops two landlords saving over each other silently.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "PlatformHoldId",
                "The switch row the change was made to, matching PlatformHold.Id.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "Held",
                "True when the change held the platform, false when it released it.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "Reason",
                "The reason given with the change. Null for a release made without one.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "Version", "The number of the change.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "CreatedDate", "UTC. When the change was made.");
            SchemaComment.OnColumn(migration, "PlatformHoldVersion", "CreatedUser",
                "The landlord user who made the change.");
        }

        private static void CreateRagHash(Migration migration)
        {
            migration.Create.Table("RagHash")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("HostName").AsString(450).NotNullable()
                .WithColumn("Sha256").AsString(64).NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("FailureId").AsInt16().Nullable()
                .WithColumn("StartedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().NotNullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable()
                .WithColumn("FileCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("FilesRead").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ChunkCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("PendingCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("InsertPlannedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("UpdatePlannedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("RemovePlannedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("InsertedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("UpdatedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("RemovedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("UnchangedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_RagHash_Guid").OnTable("RagHash").OnColumn("Guid").Ascending().WithOptions()
                .Unique();

            SchemaComment.OnTable(migration, "RagHash",
                "One row for each run of the RAG corpus sync job, which compares the corpus directory shipped with the application against AskJoobyRagChunk when a node with EnableRagCorpusSync switched on starts. A run that finds the directory digest already applied writes no row. A run that has work to do writes a row as it starts, updates its counters as it goes and finishes it as Applied or Failed, so the table is both the history of every sync and the record of which corpus the database holds: the corpus held is the latest Applied row. It has no connection to any tenant.");
            SchemaComment.OnColumn(migration, "RagHash", "Id", "Server-assigned identity of the run.");
            SchemaComment.OnColumn(migration, "RagHash", "Guid", "The public identity of the run.");
            SchemaComment.OnColumn(migration, "RagHash", "HostName",
                "The name of the machine that ran the sync, as the operating system reports it.");
            SchemaComment.OnColumn(migration, "RagHash", "Sha256",
                "The digest of the corpus directory the run applied or tried to apply, as 64 lower case hexadecimal characters. It is the SHA-256 of every corpus file in the directory taken in path order, each preceded by its path and length. A corpus file holds every chunk of one source file with its parent, lines, route, routing domain, source hash, text and vector, so the digest changes when a source changes, a chunk is added, removed or moved, or a chunk is newly embedded.");
            SchemaComment.OnColumn(migration, "RagHash", "StatusId",
                "Enumeration (RagCorpusSyncStatus): 1 Running, 2 Applied, the corpus with this digest is now what AskJoobyRagChunk holds, 3 Failed.");
            SchemaComment.OnColumn(migration, "RagHash", "FailureId",
                "Enumeration (RagCorpusSyncFailure), null unless the run failed or was cancelled: 1 Corpus missing, 2 A corpus file could not be read or does not match its path, 3 A corpus file went missing while the run read it, 4 A chunk in a corpus file is invalid or does not match its hash, 6 A chunk is in two corpus files, 7 The corpus is implausibly small against the table, 8 A different corpus was applied after this one so this node holds an older corpus, 9 The database refused a statement, 10 The run was cancelled or abandoned. Never database error text.");
            SchemaComment.OnColumn(migration, "RagHash", "StartedDate", "UTC. When the run started.");
            SchemaComment.OnColumn(migration, "RagHash", "UpdatedDate",
                "UTC. When the run last wrote its progress counters.");
            SchemaComment.OnColumn(migration, "RagHash", "CompletedDate",
                "UTC. When the run finished as Applied or Failed. Null while it is running or if it was abandoned.");
            SchemaComment.OnColumn(migration, "RagHash", "FileCount",
                "How many corpus files the corpus holds, one for each source file, which is how many the run has to read.");
            SchemaComment.OnColumn(migration, "RagHash", "FilesRead",
                "How many of those corpus files the run has read so far.");
            SchemaComment.OnColumn(migration, "RagHash", "ChunkCount",
                "How many chunks the corpus holds in all its corpus files.");
            SchemaComment.OnColumn(migration, "RagHash", "PendingCount",
                "How many chunks of the corpus are match targets that do not have a vector yet, which search finds by text only until a later corpus carries their vectors.");
            SchemaComment.OnColumn(migration, "RagHash", "InsertPlannedCount",
                "How many chunks the run found that AskJoobyRagChunk lacked, held only as logically deleted, or held without the vector the corpus now has, and so has to insert or revive.");
            SchemaComment.OnColumn(migration, "RagHash", "UpdatePlannedCount",
                "How many chunks the run found that the table holds with a different parent, source file, lines, route, routing domain or source hash, and so has to update.");
            SchemaComment.OnColumn(migration, "RagHash", "RemovePlannedCount",
                "How many live chunks of the table are in no corpus file, and so have to be logically deleted.");
            SchemaComment.OnColumn(migration, "RagHash", "InsertedCount",
                "How many chunks the run has inserted, revived or given the vector the corpus now has so far.");
            SchemaComment.OnColumn(migration, "RagHash", "UpdatedCount",
                "How many chunks the run has given new metadata so far.");
            SchemaComment.OnColumn(migration, "RagHash", "RemovedCount",
                "How many chunks the run has logically deleted so far, clearing their vectors.");
            SchemaComment.OnColumn(migration, "RagHash", "UnchangedCount",
                "How many chunks of the corpus the table already held exactly, which the run did not write.");
            SchemaComment.OnColumn(migration, "RagHash", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so a run is never removed physically by the application.");
            SchemaComment.OnColumn(migration, "RagHash", "DeletedDate", "UTC. When the row was logically deleted.");
            SchemaComment.OnColumn(migration, "RagHash", "DeletedUser",
                "The user or process that logically deleted the row.");
        }

        private static void CreateRespOrchestratorEvent(Migration migration)
        {
            migration.Create.Table("RespOrchestratorEvent")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("OccurredDate").AsDateTime().Nullable()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("ClusterName").AsString(64).Nullable()
                .WithColumn("Term").AsInt64().Nullable()
                .WithColumn("EventTypeId").AsInt32().Nullable()
                .WithColumn("NodeEndpoint").AsString(255).Nullable()
                .WithColumn("NodeKey").AsString(255).Nullable()
                .WithColumn("PreviousValue").AsString(255).Nullable()
                .WithColumn("NewValue").AsString(255).Nullable()
                .WithColumn("ReasonId").AsInt32().Nullable()
                .WithColumn("PartyId").AsInt32().Nullable()
                .WithColumn("EvidenceId").AsInt32().Nullable()
                .WithColumn("DegradedQuorum").AsBoolean().Nullable()
                .WithColumn("CandidateOffset").AsInt64().Nullable()
                .WithColumn("LastPrimaryOffset").AsInt64().Nullable()
                .WithColumn("EstimatedLossBytes").AsInt64().Nullable()
                .WithColumn("Detail").AsString(2048).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_ClusterName_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("ClusterName")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_Detail_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("Detail")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorEvent_EventTypeId").OnTable("RespOrchestratorEvent")
                .OnColumn("EventTypeId").Ascending();

            migration.Create.Index("IX_RespOrchestratorEvent_EvidenceId").OnTable("RespOrchestratorEvent")
                .OnColumn("EvidenceId").Ascending();

            migration.Create.Index("IX_RespOrchestratorEvent_Instance").OnTable("RespOrchestratorEvent")
                .OnColumn("Instance").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_Instance_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("Instance")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_NewValue_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NewValue")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_NodeEndpoint_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NodeEndpoint")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_NodeKey_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("NodeKey")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorEvent_OccurredDate").OnTable("RespOrchestratorEvent")
                .OnColumn("OccurredDate").Ascending();

            migration.Create.Index("IX_RespOrchestratorEvent_PartyId").OnTable("RespOrchestratorEvent")
                .OnColumn("PartyId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorEvent_PreviousValue_Trgm" ON "RespOrchestratorEvent" USING gin ((lower("PreviousValue")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorEvent_ReasonId").OnTable("RespOrchestratorEvent")
                .OnColumn("ReasonId").Ascending();

            SchemaComment.OnTable(migration, "RespOrchestratorEvent",
                "What the RESP orchestrator decided and did: leadership, formation, failovers with the estimated loss, attachment of replicas and the loss and return of quorum. Appended by the instance that raised the event.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "Id", "Server assigned identifier of the row.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "OccurredDate", "UTC. When the event happened.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "Instance",
                "Host name of the instance that raised the event.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "ClusterName",
                "The orchestrator cluster name that scopes the keys in etcd.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "Term",
                "The leadership term at the time. Empty when the instance saw no leader.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "EventTypeId",
                "Enumeration (RespOrchestratorEventType): 1 Leadership acquired, 2 Leadership lost, 3 Primary adopted, 4 Topology formed, 5 Failover withheld, 6 Failover started, 7 Failover completed, 8 Failover timed out, 9 Ownership restored, 10 Generation hardened, 11 Node met, 12 Node forgotten, 13 Replica attached, 14 Replica lagging, 15 Stale primary demoted, 16 Split ownership, 17 State foreign, 18 Quorum degraded, 19 Quorum lost, 20 Quorum restored, 21 Roster shrunk, 22 External manager detected, 23 Action not converging, 24 Disabled on instance, 25 Primary role lost. What happened.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "NodeEndpoint",
                "Host and port of the store node the event is about. Empty when it is about no node.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "NodeKey", "The identity of that node.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "PreviousValue",
                "The value before the change, such as the previous primary.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "NewValue",
                "The value after the change, such as the new primary.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "ReasonId",
                "Enumeration (RespOrchestratorWithheldReason): 1 Observer quorum not met, 2 Observers disagree, 3 Confirm window not elapsed, 4 Cooldown, 5 No candidate, 6 Etcd unavailable, 7 Strict quorum, 8 Candidate not synchronised, 9 Abandoned target unsettled. Why a failover was withheld. Empty for other events.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "PartyId",
                "Enumeration (RespOrchestratorQuorumParty): 1 Etcd, 2 Observers, 3 Store witnesses, 4 Redundancy, 5 Leader. The quorum party the event is about. Empty for other events.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "EvidenceId",
                "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence that the primary was dead. Empty for other events.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "DegradedQuorum",
                "True when the decision was taken on a degraded observer quorum.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "CandidateOffset",
                "The replication offset of the replica chosen for promotion.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "LastPrimaryOffset",
                "The last replication offset seen on the primary that failed.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "EstimatedLossBytes",
                "The estimated writes lost by the failover, last primary offset less candidate offset.");
            SchemaComment.OnColumn(migration, "RespOrchestratorEvent", "Detail", "Further text about the event.");
        }

        private static void CreateRespOrchestratorQuorum(Migration migration)
        {
            migration.Create.Table("RespOrchestratorQuorum")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("ClusterName").AsString(64).Nullable()
                .WithColumn("Enabled").AsBoolean().Nullable()
                .WithColumn("TopologyKindId").AsInt32().Nullable()
                .WithColumn("ModeId").AsInt32().Nullable()
                .WithColumn("IsLeader").AsBoolean().Nullable()
                .WithColumn("LeaderInstance").AsString(255).Nullable()
                .WithColumn("Term").AsInt64().Nullable()
                .WithColumn("EtcdReachable").AsBoolean().Nullable()
                .WithColumn("EtcdMembersConfigured").AsInt32().Nullable()
                .WithColumn("EtcdMembersHealthy").AsInt32().Nullable()
                .WithColumn("EtcdQuorumMet").AsBoolean().Nullable()
                .WithColumn("ObserverRoster").AsInt32().Nullable()
                .WithColumn("ObserversLive").AsInt32().Nullable()
                .WithColumn("ObserverQuorumRequired").AsInt32().Nullable()
                .WithColumn("ObserverQuorumBasisId").AsInt32().Nullable()
                .WithColumn("ObserverQuorumMet").AsBoolean().Nullable()
                .WithColumn("ObserversReportingPrimaryUnreachable").AsInt32().Nullable()
                .WithColumn("PrimaryEndpoint").AsString(255).Nullable()
                .WithColumn("PrimaryReachable").AsBoolean().Nullable()
                .WithColumn("EvidenceId").AsInt32().Nullable()
                .WithColumn("NodesConfigured").AsInt32().Nullable()
                .WithColumn("NodesReachable").AsInt32().Nullable()
                .WithColumn("ReplicasAttached").AsInt32().Nullable()
                .WithColumn("RedundancyId").AsInt32().Nullable()
                .WithColumn("MaximumReplicaLagBytes").AsInt64().Nullable()
                .WithColumn("CandidateEndpoint").AsString(255).Nullable()
                .WithColumn("QuorumStateId").AsInt32().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorQuorum_ClusterName_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("ClusterName")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorQuorum_CreatedDate").OnTable("RespOrchestratorQuorum")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_RespOrchestratorQuorum_EvidenceId").OnTable("RespOrchestratorQuorum")
                .OnColumn("EvidenceId").Ascending();

            migration.Create.Index("IX_RespOrchestratorQuorum_Instance").OnTable("RespOrchestratorQuorum")
                .OnColumn("Instance").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorQuorum_Instance_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("Instance")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorQuorum_LeaderInstance_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("LeaderInstance")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorQuorum_ModeId").OnTable("RespOrchestratorQuorum")
                .OnColumn("ModeId").Ascending();

            migration.Create.Index("IX_RespOrchestratorQuorum_ObserverQuorumBasisId").OnTable("RespOrchestratorQuorum")
                .OnColumn("ObserverQuorumBasisId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorQuorum_PrimaryEndpoint_Trgm" ON "RespOrchestratorQuorum" USING gin ((lower("PrimaryEndpoint")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorQuorum_QuorumStateId").OnTable("RespOrchestratorQuorum")
                .OnColumn("QuorumStateId").Ascending();

            migration.Create.Index("IX_RespOrchestratorQuorum_RedundancyId").OnTable("RespOrchestratorQuorum")
                .OnColumn("RedundancyId").Ascending();

            migration.Create.Index("IX_RespOrchestratorQuorum_TopologyKindId").OnTable("RespOrchestratorQuorum")
                .OnColumn("TopologyKindId").Ascending();

            SchemaComment.OnTable(migration, "RespOrchestratorQuorum",
                "What one instance could see of every party to a RESP failover at one moment: etcd, the observers, the replicas of the primary and the redundancy of the store. One row per instance per sample interval and one at once when a quorum state of that instance changes, written by every instance whether or not it is the leader.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "Id", "Server assigned identifier of the row.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "CreatedDate",
                "UTC. When the instance evaluated what this row records.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "Instance",
                "Host name of the instance that took the sample.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ClusterName",
                "The orchestrator cluster name that scopes the keys in etcd.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "Enabled",
                "True when the orchestrator is switched on for the instance.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "TopologyKindId",
                "Enumeration (RespOrchestratorTopologyKind): 0 Unknown, 1 Single node, 2 Garnet cluster, 3 Garnet standalone, 4 RESP replication, 5 Sentinel managed, 6 Redis Cluster. What the instance detected the store to be.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ModeId",
                "Enumeration (RespOrchestratorMode): 1 Act, 2 Observe only, 3 Idle, 4 Refused. What the orchestrator does with that store.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "IsLeader",
                "True when this instance holds the leader key.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "LeaderInstance",
                "Host name of the instance this one sees as leader. Empty when it sees none.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "Term",
                "The leadership term, the etcd create revision of the leader key. Empty when there is no leader.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "EtcdReachable",
                "True when this instance completed a keepalive or a transaction with etcd recently enough.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "EtcdMembersConfigured",
                "How many etcd members this instance resolved.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "EtcdMembersHealthy",
                "How many of those members answered their health check as healthy.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "EtcdQuorumMet",
                "True when more than half of the etcd members are healthy and this instance reached etcd.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserverRoster",
                "How many instances are in the roster, the denominator of the observer quorum.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserversLive",
                "How many instances in the roster have a present observation.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserverQuorumRequired",
                "How many observers must report the primary unreachable before a failover.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserverQuorumBasisId",
                "Enumeration (RespOrchestratorQuorumBasis): 1 Roster (a majority of the roster), 2 Degraded (unanimity of the instances still live). How the required number was reached.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserverQuorumMet",
                "True when enough observers are live to decide that the primary is unreachable.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ObserversReportingPrimaryUnreachable",
                "How many observers report the primary as unreachable.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "PrimaryEndpoint",
                "Host and port of the primary recorded in the orchestrator state.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "PrimaryReachable",
                "True when this instance reached the primary and it answered with the recorded identity.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "EvidenceId",
                "Enumeration (RespOrchestratorEvidence): 1 Hard (the links of every reachable replica to the primary are down), 2 Silent (the primary does not answer). The kind of evidence held that the primary is dead. Empty while the primary is reachable.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "NodesConfigured",
                "How many store nodes the connection string names.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "NodesReachable",
                "How many of those nodes this instance reached.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "ReplicasAttached",
                "How many replicas are attached to the primary with their link up.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "RedundancyId",
                "Enumeration (RespOrchestratorRedundancy): 1 Full, 2 Degraded, 3 None, 4 No primary. How much redundancy the store has.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "MaximumReplicaLagBytes",
                "The largest lag of a replica behind the primary, primary offset less replica offset. Empty when there is no replica to measure.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "CandidateEndpoint",
                "Host and port of the replica that would be promoted if the primary died now. Empty when there is no candidate.");
            SchemaComment.OnColumn(migration, "RespOrchestratorQuorum", "QuorumStateId",
                "Enumeration (RespOrchestratorQuorumState): 1 Healthy, 2 Degraded, 3 Lost. The worst state of any party.");
        }

        private static void CreateRespOrchestratorStatus(Migration migration)
        {
            migration.Create.Table("RespOrchestratorStatus")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Instance").AsString(255).Nullable()
                .WithColumn("ClusterName").AsString(64).Nullable()
                .WithColumn("Term").AsInt64().Nullable()
                .WithColumn("NodeEndpoint").AsString(255).Nullable()
                .WithColumn("NodeKey").AsString(255).Nullable()
                .WithColumn("RoleId").AsInt32().Nullable()
                .WithColumn("Reachable").AsBoolean().Nullable()
                .WithColumn("Generation").AsInt64().Nullable()
                .WithColumn("ReplicationOffset").AsInt64().Nullable()
                .WithColumn("LagBytes").AsInt64().Nullable()
                .WithColumn("PrimaryLinkUp").AsBoolean().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorStatus_ClusterName_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("ClusterName")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorStatus_CreatedDate").OnTable("RespOrchestratorStatus")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_RespOrchestratorStatus_Instance").OnTable("RespOrchestratorStatus")
                .OnColumn("Instance").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorStatus_Instance_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("Instance")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorStatus_NodeEndpoint_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("NodeEndpoint")) gin_trgm_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_RespOrchestratorStatus_NodeKey_Trgm" ON "RespOrchestratorStatus" USING gin ((lower("NodeKey")) gin_trgm_ops)""");

            migration.Create.Index("IX_RespOrchestratorStatus_RoleId").OnTable("RespOrchestratorStatus")
                .OnColumn("RoleId").Ascending();

            SchemaComment.OnTable(migration, "RespOrchestratorStatus",
                "A sample of one store node as the leader saw it: its role, whether it answered, its generation, replication offset, lag behind the primary and primary link. Written by the leader only, one row per node per sample interval.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "Id", "Server assigned identifier of the row.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "CreatedDate",
                "UTC. When the node was sampled.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "Instance",
                "Host name of the leader instance that took the sample.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "ClusterName",
                "The orchestrator cluster name that scopes the keys in etcd.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "Term",
                "The leadership term of the instance that took the sample.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "NodeEndpoint",
                "Host and port of the store node.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "NodeKey",
                "The identity of the node: its cluster node id on a Garnet cluster, otherwise its endpoint.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "RoleId",
                "Enumeration (RespOrchestratorNodeRole): 1 Primary, 2 Replica, 3 Unassigned, 4 Unreachable. The role of the node.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "Reachable", "True when the node answered.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "Generation",
                "The configuration epoch of the node on a Garnet cluster. Empty where the store has none.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "ReplicationOffset",
                "The replication offset of the node.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "LagBytes",
                "How far the node is behind the primary, primary offset less its own. Empty for the primary and for a node that cannot be measured.");
            SchemaComment.OnColumn(migration, "RespOrchestratorStatus", "PrimaryLinkUp",
                "For a replica, true when it reports its link to the primary as up. Empty for a node that is not a replica.");
        }

        private static void CreateUploadScanEvent(Migration migration)
        {
            migration.Create.Table("UploadScanEvent")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("SourceId").AsInt16().NotNullable()
                .WithColumn("OutcomeId").AsInt16().NotNullable()
                .WithColumn("ProviderId").AsInt16().NotNullable()
                .WithColumn("SignatureName").AsString(128).Nullable()
                .WithColumn("ContentSha256").AsCustom("character(64)").Nullable()
                .WithColumn("SizeBytes").AsInt64().Nullable()
                .WithColumn("Extension").AsString(16).Nullable()
                .WithColumn("DurationMilliseconds").AsInt32().NotNullable()
                .WithColumn("Instance").AsString().NotNullable();

            migration.Create.Index("IX_UploadScanEvent_CreatedDate").OnTable("UploadScanEvent").OnColumn("CreatedDate")
                .Ascending();

            SchemaComment.OnTable(migration, "UploadScanEvent",
                "One upload refused by the optional upload scan, or one reachability probe of the scanner that failed. Clean scans are not stored. No content and no file name is ever recorded.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "Guid", "The public identity of the row.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "CreatedDate",
                "UTC. When the upload was refused or the probe failed.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "TenantRegistryId",
                "The tenant of the user whose upload was refused. Null for the sanctions loader and for the probe.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "CreatedUser",
                "The user whose upload was refused. Null for the sanctions loader and for the probe.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "SourceId",
                "Where the content came from: 1 case file, 2 Ask Jooby file, 3 Exhaustive dataset, 4 sanctions list upload, 5 sanctions list download, 6 sanctions directory file, 7 preservation package, 8 List CSV, 9 Dictionary CSV, 10 process definition, 11 reachability probe.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "OutcomeId",
                "Why it was refused: 2 infected, 3 blocked by the gateway without a named threat, 4 scanner unavailable, 5 timed out, 6 too large to be scanned, 7 scanner error. 1 means clean and is never stored.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "ProviderId",
                "The scanner protocol in use: 1 ClamAv (clamd), 2 Icap.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "SignatureName",
                "The name the scanner gave the threat, when it gave one.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "ContentSha256",
                "The SHA-256 of the refused content in hexadecimal. Null for the probe and for content too large to be sent.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "SizeBytes",
                "The size of the refused content in bytes. Null for the probe.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "Extension",
                "The file extension only. The file name is never recorded.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "DurationMilliseconds",
                "How long the scan or the probe took.");
            SchemaComment.OnColumn(migration, "UploadScanEvent", "Instance",
                "The host name of the node that made the scan.");
        }
    }
}