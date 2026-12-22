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

    public static class ProcessSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseDecisionRequest(migration);
            CreateProcessBinding(migration);
            CreateProcessDecisionLog(migration);
            CreateProcessDefinition(migration);
            CreateProcessDefinitionVersion(migration);
            CreateProcessEmission(migration);
            CreateProcessHook(migration);
            CreateProcessInstance(migration);
            CreateProcessOffer(migration);
            CreateProcessOutbox(migration);
            CreateProcessStepLedger(migration);
            CreateProcessTaskClaim(migration);
            CreateProcessTaskCompletion(migration);
            CreateProcessTaskEmail(migration);
            CreateWorkingCalendar(migration);
            CreateWorkingCalendarDay(migration);
            CreateWorkingCalendarHoliday(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_ProcessDefinitionVersion_ProcessDefinitionId_ProcessDefiniti")
                .FromTable("ProcessDefinitionVersion").ForeignColumn("ProcessDefinitionId")
                .ToTable("ProcessDefinition").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_ProcessInstance_DefinitionVersionId_ProcessDefinitionVersion")
                .FromTable("ProcessInstance").ForeignColumn("DefinitionVersionId")
                .ToTable("ProcessDefinitionVersion").PrimaryColumn("Id");
        }

        public static void CreateEngineSchema(Migration migration)
        {
            migration.Execute.Sql("CREATE SCHEMA IF NOT EXISTS fluxnova");
        }

        private static void CreateCaseDecisionRequest(Migration migration)
        {
            migration.Create.Table("CaseDecisionRequest")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("PayloadJson").AsCustom("jsonb").NotNullable()
                .WithColumn("FingerprintJson").AsCustom("jsonb").Nullable()
                .WithColumn("Requester").AsString(200).NotNullable()
                .WithColumn("ProcessInstanceId").AsInt64().Nullable()
                .WithColumn("DecidedUser").AsString(200).Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionReason").AsString(2000).Nullable()
                .WithColumn("ErrorCode").AsString(64).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("ExpiresDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseDecisionRequest_Case" ON "CaseDecisionRequest" ("CaseId", "Id" DESC)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseDecisionRequest_Expiry" ON "CaseDecisionRequest" ("ExpiresDate") WHERE "StateId" = 1 AND "ExpiresDate" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseDecisionRequest_PayloadJson" ON "CaseDecisionRequest" USING gin ("PayloadJson" jsonb_path_ops)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseDecisionRequest_Tenant_State" ON "CaseDecisionRequest" ("TenantRegistryId", "StateId", "Id" DESC)""");

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_CaseDecisionRequest_PendingKind" ON "CaseDecisionRequest" ("CaseId", "KindId") WHERE "StateId" = 1""");

            SchemaComment.OnTable(migration, "CaseDecisionRequest",
                "A decision on a case that an analyst asked for and that a process is driving to a final state, instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held payment, submitting a form or running a macro. The row holds exactly what the action would have applied, who asked, and what became of it. At most one request of each kind is pending on a case.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "CaseId",
                "The case the decision is about, matching Case.Id.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "KindId",
                "What was asked for: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "StateId",
                "1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn. Only a pending request can move, and once it has moved it never changes again.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "PayloadJson",
                "What the action would have applied, as the action's own arguments, kept as jsonb so it can be searched.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "FingerprintJson",
                "The case's state when the request was made (status, lock holder and the like). Applying the request compares it with the case now, so a request is never applied over a case that moved on.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "Requester",
                "The user who asked for the decision.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "ProcessInstanceId",
                "The ProcessInstance.Id of the process driving the decision. Null when no process is.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "DecidedUser",
                "Who or what decided the request, once it is no longer pending.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "DecidedDate",
                "When the request stopped being pending (UTC). Null while it is pending.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "DecisionReason",
                "The reason given when the request was rejected, withdrawn or expired.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "ErrorCode",
                "Why a failed request failed, as a short code, never error text.");
            SchemaComment.OnColumn(migration, "CaseDecisionRequest", "ExpiresDate",
                "When a request still pending is expired by the sweeper. Null means it does not expire by itself.");
        }

        private static void CreateProcessBinding(Migration migration)
        {
            migration.Create.Table("ProcessBinding")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityKindId").AsInt16().NotNullable()
                .WithColumn("EntityGuid").AsGuid().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("ModeId").AsInt16().NotNullable()
                .WithColumn("VariableMappingJson").AsString().Nullable()
                .WithColumn("ReEntrant").AsBoolean().NotNullable()
                .WithColumn("Enabled").AsBoolean().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(200).Nullable()
                .WithColumn("DecisionKindId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("CompletionPolicyId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ExpireAfterHours").AsInt32().Nullable()
                .WithColumn("RequiredApprovers").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("AllowOutside").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("ExpireAfterInterval").AsString().Nullable()
                .WithColumn("ExpireAfterValue").AsInt32().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessBinding_Entity" ON "ProcessBinding" ("TenantRegistryId", "EntityKindId", "EntityGuid", "DecisionKindId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessBinding",
                "A process attached to one case workflow form, macro or status, or a process that decides closing the cases of a case workflow, set up on that entity and elective: nothing happens until a row exists and is enabled. Keyed by the entity's stable guid, which is the same across its versions, so the versioned entity tables are untouched. A form, macro or status binding maintains one managed hook that does the starting; a case workflow binding has no hook and is consulted when a case is closed.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "EntityKindId",
                "Enumeration (ProcessBindingEntityKind): 1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action (the category a note is filed under), 6 model, 7 release hook of a model.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "EntityGuid",
                "The guid of the form, macro, status or case workflow the process is attached to.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "DefinitionKey",
                "The BPMN process id the binding starts or asks to decide. Its latest version must be approved.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ModeId",
                "1 starts a process when the entity is used (form submitted, macro run, case moved into the status). 2 asks a process to decide: closing a case of the workflow becomes a decision request that the process applies or rejects.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "VariableMappingJson",
                "JSON that maps values of the event to the variables the process is started with. Null passes the standard variables only.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ReEntrant",
                "True lets the binding react to a use of the entity that was itself caused by a process step. False prevents loops.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "Enabled",
                "False switches the binding off without removing it.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "DecisionKindId",
                "0 for a process started when the entity is used. Otherwise the decision a process takes in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note, as in CaseDecisionRequest.KindId, and 9 the approval of a change to a model or to its configuration. One binding per entity and decision.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "CompletionPolicyId",
                "For a binding that starts a process (decision 0): 0 nothing, 1 the case may not be closed while the process it started is running, 2 (status bindings only) the case may not leave the status while it is running. Copied to the managed hook.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ExpireAfterHours",
                "Calculated by the application from ExpireAfterInterval and ExpireAfterValue on every write; kept for queries. For a binding that decides an action: the hours after which a request still waiting is expired. Null means it never expires by itself.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "RequiredApprovers",
                "For a binding that decides an action: the number of different people, other than the requester, who must have completed a task of the process before its apply step will act. At least 1. The diagram can ask for more through the requiredApprovers variable and never fewer.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "AllowOutside",
                "For a binding that puts a model's approvals in the hands of a process: whether the ordinary Approve and Reject buttons still work beside the process. True leaves them usable.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ExpireAfterInterval",
                "Unit of the wait before a request expires: h hours, d days. Read with ExpireAfterValue.");
            SchemaComment.OnColumn(migration, "ProcessBinding", "ExpireAfterValue",
                "How many ExpireAfterInterval units the wait before a request expires lasts. Null means a waiting request never expires by itself.");
        }

        private static void CreateProcessDecisionLog(Migration migration)
        {
            migration.Create.Table("ProcessDecisionLog")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().Nullable()
                .WithColumn("CaseKeyValue").AsString(400).Nullable()
                .WithColumn("ProcessInstanceId").AsInt64().Nullable()
                .WithColumn("EngineInstanceId").AsString(64).Nullable()
                .WithColumn("StepKey").AsString(100).Nullable()
                .WithColumn("DecisionKey").AsString(100).NotNullable()
                .WithColumn("DefinitionVersion").AsInt32().NotNullable()
                .WithColumn("InputsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("OutputsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("MatchedRuleIdsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("EvaluatedUser").AsString(255).Nullable()
                .WithColumn("EvaluatedDate").AsDateTime().NotNullable()
                .WithColumn("EngineDecisionInstanceId").AsString(64).Nullable()
                .WithColumn("EngineDeletedDate").AsDateTime().Nullable()
                .WithColumn("EngineDeleteAttempts").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("EngineDeleteReason").AsString(64).Nullable()
                .WithColumn("EngineDeleteLastAttemptDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_ProcessDecisionLog_CreatedDate").OnTable("ProcessDecisionLog")
                .OnColumn("CreatedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessDecisionLog_EngineHistoryPending" ON "ProcessDecisionLog" ("Id") WHERE "EngineDecisionInstanceId" IS NOT NULL AND "EngineDeletedDate" IS NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessDecisionLog_Tenant_Case" ON "ProcessDecisionLog" ("TenantRegistryId", "CaseId", "Id" DESC)""");

            migration.Create.Index("IX_ProcessDecisionLog_Tenant_Instance").OnTable("ProcessDecisionLog")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("ProcessInstanceId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessDecisionLog_Tenant_EngineDecisionInstance" ON "ProcessDecisionLog" ("TenantRegistryId", "EngineDecisionInstanceId") WHERE "EngineDecisionInstanceId" IS NOT NULL""");

            SchemaComment.OnTable(migration, "ProcessDecisionLog",
                "The record of every decision table evaluation made for a case, kept by Jube so that the engine does not have to keep it. Jube writes one row for each evaluation, a decision task inside a process or a standalone evaluation, with the inputs, the outputs and the rules that matched, and then deletes the engine's own history of the evaluation, because the engine history carries case values and cannot be found by case when a data subject asks for erasure. Erasing a case deletes its rows. Tenant scoped; read on the case page by anyone who can see the case.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "CaseId",
                "The case the evaluation was about, taken from the business key of the process instance or supplied by the caller of a standalone evaluation. Empty only when the evaluation could not be tied to a case.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "CaseKeyValue",
                "The key value of the case when the row was written, so that an erasure of the subject finds the row even when the case row itself is gone.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "ProcessInstanceId",
                "The Jube process instance that made the evaluation. Empty for a standalone evaluation.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineInstanceId",
                "The engine's own id of that process instance. Empty for a standalone evaluation.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "StepKey",
                "The id of the decision task in the diagram that made the evaluation. Empty for a standalone evaluation.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "DecisionKey",
                "The key of the decision definition that was evaluated.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "DefinitionVersion",
                "The version of the decision definition at the time of the evaluation, as the engine numbered it.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "InputsJson",
                "The inputs of the evaluation as a json array of clause name, type and value.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "OutputsJson",
                "The outputs of the evaluation as a json array of rule id, variable name, type and value.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "MatchedRuleIdsJson",
                "The ids of the rules of the decision table that matched, as a json array of text.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EvaluatedUser",
                "The user the process ran as when the decision was evaluated.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EvaluatedDate",
                "When the engine evaluated the decision, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineDecisionInstanceId",
                "The id of the engine's history record of this evaluation, which Jube deletes once the row is written. Also the key that stops one evaluation being recorded twice. Empty for a standalone evaluation that Jube made itself, because the engine does not return the id.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineDeletedDate",
                "When the engine's history record was deleted. Empty while the deletion is outstanding, which the process status page reports as a problem to act on.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineDeleteAttempts",
                "How many times the deletion of the engine's history record has been tried.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineDeleteReason",
                "Why the last attempt to delete the engine's history record failed, as a short code; never error text.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "EngineDeleteLastAttemptDate",
                "When the deletion of the engine's history record was last tried, in UTC, which the back-off between attempts is measured from.");
            SchemaComment.OnColumn(migration, "ProcessDecisionLog", "Deleted",
                "1 when the row has been logically deleted; Jube never physically deletes it. Every query filters it. Only the erasure of a data subject, running as the purge role, removes rows physically.");
        }

        private static void CreateProcessDefinition(Migration migration)
        {
            migration.Create.Table("ProcessDefinition")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("ProcessTypeId").AsInt16().Nullable()
                .WithColumn("DefaultTemplateGuid").AsGuid().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessDefinition_Tenant_Kind_Key" ON "ProcessDefinition" ("TenantRegistryId", "KindId", "DefinitionKey") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessDefinition",
                "A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind and its process or decision id (DefinitionKey). The catalogue, not the process engine, is the source of truth for definitions: the engine holds only what was deployed from here, and a rebuilt engine is repopulated from the approved versions. One row per key; every edit is a new ProcessDefinitionVersion.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "DefinitionKey",
                "The BPMN process id or DMN decision id the definition is known by.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "KindId",
                "1 for a BPMN process, 2 for a DMN decision table.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "ProcessTypeId",
                "What the process is for, which decides where it is offered and which steps it may use: 1 a case (case events, case forms, case and decision steps), 2 the approval of a change to a model (approval steps), 3 Ask Jooby (agent steps, no case and no forms), 4 a transaction matched by an activation rule (no case and no forms). Null for a process with no type, which is offered everywhere except to a model approval. Set when the process is first saved and never changed.");
            SchemaComment.OnColumn(migration, "ProcessDefinition", "DefaultTemplateGuid",
                "The Guid of the DefaultProcessDefinition template this definition was copied from or adopted into when the default processes were provisioned or reset. Non-null means the definition is a default of the platform; NULL means a person authored it. Never changed by editing the definition and never shown in the form.");
        }

        private static void CreateProcessDefinitionVersion(Migration migration)
        {
            migration.Create.Table("ProcessDefinitionVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("ProcessDefinitionId").AsInt32().NotNullable()
                .WithColumn("VersionNumber").AsInt32().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Content").AsString().NotNullable()
                .WithColumn("ContentHash").AsString(64).NotNullable()
                .WithColumn("GuardVersion").AsInt32().NotNullable()
                .WithColumn("HistoryTimeToLiveDays").AsInt32().Nullable()
                .WithColumn("TopicsJson").AsString().Nullable()
                .WithColumn("CalledKeysJson").AsString().Nullable()
                .WithColumn("DecisionKeysJson").AsString().Nullable()
                .WithColumn("RunAsUser").AsString(255).Nullable()
                .WithColumn("RequiredPermissionsJson").AsString().Nullable()
                .WithColumn("SubmittedUser").AsString(255).Nullable()
                .WithColumn("SubmittedDate").AsDateTime().Nullable()
                .WithColumn("DecidedUser").AsString(255).Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionReason").AsString(1000).Nullable()
                .WithColumn("DeploymentId").AsString(100).Nullable()
                .WithColumn("EngineDefinitionId").AsString(255).Nullable()
                .WithColumn("DeployedDate").AsDateTime().Nullable()
                .WithColumn("RetiredDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Create.Index("IX_ProcessDefinitionVersion_StatusId").OnTable("ProcessDefinitionVersion")
                .OnColumn("StatusId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessDefinitionVersion_Definition_Number" ON "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessDefinitionVersion",
                "One uploaded revision of a definition and where it stands in maker-checker approval. Only a version that passed the deployment guard can be stored, and only an approved version is deployed to the engine. Approval covers the authority too: RunAsUser is the service account the process's service tasks act as, and RequiredPermissions are the permissions a user must hold to start it.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "ProcessDefinitionId",
                "The definition the version belongs to, matching ProcessDefinition.Id.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "VersionNumber",
                "The version number within the definition, starting at 1.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "StatusId",
                "Enumeration (ProcessDefinitionVersionStatus): 1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 retired when its definition was deleted, 6 superseded by a later approved version, 7 suspended because the stored document no longer passes the deployment guard or no longer matches the hash recorded at upload. A draft or rejected version can be replaced by uploading again; an approved version is never edited.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "Content",
                "The BPMN or DMN document itself, as text.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "ContentHash",
                "SHA-256 of Content as lower case hex. Approval and deployment re-inspect the stored bytes with the guard and refuse to continue unless the hash is unchanged, so the bytes approved are the bytes deployed.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "GuardVersion",
                "The version of the deployment guard that accepted this document at upload. Approval re-runs the current guard, so a document accepted by an older guard that the current one refuses cannot be approved.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "HistoryTimeToLiveDays",
                "How many days the engine keeps the history of the instances of this version.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "TopicsJson",
                "JSON array of the external task topics the document uses, as reported by the guard.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "CalledKeysJson",
                "JSON array of the process ids the document calls, as reported by the guard.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DecisionKeysJson",
                "JSON array of the decision ids the document refers to, as reported by the guard.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "RunAsUser",
                "The Jube user the process's service tasks run as, fixed at submission and covered by approval. Null for a decision table.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "RequiredPermissionsJson",
                "JSON array of PermissionSpecification ids a user must hold all of to start the process or see its instances, in the same way an agent definition lists the permissions it requires.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "SubmittedUser",
                "The user who submitted the version for approval.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "SubmittedDate",
                "When the version was submitted for approval (UTC).");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DecidedUser",
                "The user who approved or rejected the version.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DecidedDate",
                "When the version was approved or rejected (UTC). Null while it is undecided.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DecisionReason",
                "The reason given for a rejection.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DeploymentId",
                "The engine's id for the deployment made when the version was approved. Null until deployed.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "EngineDefinitionId",
                "The id the process engine gave the deployed definition. Null until deployed.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DeployedDate",
                "When the version was deployed to the engine (UTC). Null until deployed.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "RetiredDate",
                "When the version was retired because its definition was deleted (UTC). Null for a version that has not been retired.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "ProcessDefinitionVersion", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }

        private static void CreateProcessEmission(Migration migration)
        {
            migration.Create.Table("ProcessEmission")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("BusinessKey").AsString(100).Nullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("OutboxId").AsInt64().Nullable()
                .WithColumn("ReasonCode").AsString(64).Nullable()
                .WithColumn("EventJson").AsCustom("jsonb").NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_ProcessEmission_CreatedDate").OnTable("ProcessEmission").OnColumn("CreatedDate")
                .Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessEmission_EventJson" ON "ProcessEmission" USING gin ("EventJson" jsonb_path_ops)""");

            migration.Create.Index("IX_ProcessEmission_TenantRegistryId_BusinessKey").OnTable("ProcessEmission")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("BusinessKey").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessEmission_TenantRegistryId_StatusId_Id" ON "ProcessEmission" ("TenantRegistryId", "StatusId", "Id" DESC)""");

            SchemaComment.OnTable(migration, "ProcessEmission",
                "A record of every attempt to hand a platform event to the process machinery, kept so that nothing that was meant to start or advance a process can go missing without a trace. One row is written for each event that reaches the outbox, and one for each event that could not be recorded or that was dropped before reaching it, with a reason code. The full event is kept as jsonb so it can be searched by any field.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "EventKindId",
                "The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "BusinessKey",
                "The business key of the event, such as the case id.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "StatusId",
                "1 recorded in the process outbox, 2 failed to be recorded, 3 skipped because the case could not be tied to a tenant or was not found.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "OutboxId",
                "The process outbox row the event became, when it was recorded.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "ReasonCode",
                "Why an emission failed or was skipped, as a short code such as the failure's type name; never error text.");
            SchemaComment.OnColumn(migration, "ProcessEmission", "EventJson",
                "The event: kind, case id, business key, actor, originating process instance and the declared variables, or what was known when it could not be completed.");
        }

        private static void CreateProcessHook(Migration migration)
        {
            migration.Create.Table("ProcessHook")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("ScopeId").AsInt32().Nullable()
                .WithColumn("ModeId").AsInt16().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("MessageName").AsString(100).Nullable()
                .WithColumn("VariableMappingJson").AsString().Nullable()
                .WithColumn("ReEntrant").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("Enabled").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("DedupePerBusinessKey").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("MaxStartsPerMinute").AsInt32().NotNullable().WithDefaultValue(60)
                .WithColumn("MaxConcurrentInstances").AsInt32().NotNullable().WithDefaultValue(100)
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable()
                .WithColumn("FormGuid").AsGuid().Nullable()
                .WithColumn("BindingId").AsInt32().Nullable()
                .WithColumn("CompletionPolicyId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_ProcessHook_BindingId").OnTable("ProcessHook").OnColumn("BindingId").Ascending();

            migration.Create.Index("IX_ProcessHook_TenantRegistryId_EventKindId").OnTable("ProcessHook")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EventKindId").Ascending();

            SchemaComment.OnTable(migration, "ProcessHook",
                "A case event: a rule that starts a process, or correlates a message into a waiting one, when a platform event of a given kind happens, for example when a case is created. Case events are the only way events reach the process engine. A case event may name only a definition whose latest version is approved, and may map only the variables the event is declared to expose.");
            SchemaComment.OnColumn(migration, "ProcessHook", "EventKindId",
                "The platform event the case event listens to. The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.");
            SchemaComment.OnColumn(migration, "ProcessHook", "ScopeId",
                "The case workflow the case event belongs to, by id. For activation rule matched, a model id. Null on an older case event that applies to every scope.");
            SchemaComment.OnColumn(migration, "ProcessHook", "ModeId",
                "1 starts a new process instance, 2 correlates a message into the instance already waiting for the case.");
            SchemaComment.OnColumn(migration, "ProcessHook", "DefinitionKey",
                "The BPMN process id the case event starts, or for mode 2 the process expected to be waiting. Its latest version must be approved.");
            SchemaComment.OnColumn(migration, "ProcessHook", "MessageName",
                "The message to correlate, for mode 2 only.");
            SchemaComment.OnColumn(migration, "ProcessHook", "VariableMappingJson",
                "JSON that maps values of the event to the variables passed to the process. Null passes the standard variables only.");
            SchemaComment.OnColumn(migration, "ProcessHook", "ReEntrant",
                "False means the case event ignores events that were caused by a process step, which is what stops a process that changes a case from starting itself again through the same case event.");
            SchemaComment.OnColumn(migration, "ProcessHook", "Enabled",
                "False pauses the case event; events that arrive meanwhile are not queued for it.");
            SchemaComment.OnColumn(migration, "ProcessHook", "DedupePerBusinessKey",
                "True means one instance per case from this case event however many times the event arrives; false means one per delivered event.");
            SchemaComment.OnColumn(migration, "ProcessHook", "MaxStartsPerMinute",
                "The most instances the case event may start in a minute. Events beyond it are retried later rather than dropped.");
            SchemaComment.OnColumn(migration, "ProcessHook", "MaxConcurrentInstances",
                "The most instances of the case event's definition that may be running at once. Events beyond it are retried later rather than dropped.");
            SchemaComment.OnColumn(migration, "ProcessHook", "FormGuid",
                "The case workflow form this case event belongs to, by the form's stable guid, which is the same across the form's versions. When set the case event fires only for a submission of that form, starting one process for each submission; this is how a form runs a process. Null for an ordinary case event.");
            SchemaComment.OnColumn(migration, "ProcessHook", "BindingId",
                "Set when the case event is managed by a process binding on a form, macro or status; such a case event is changed only by changing the binding.");
            SchemaComment.OnColumn(migration, "ProcessHook", "CompletionPolicyId",
                "What the case may not do while an instance this case event started for it is still running: 0 nothing, 1 it may not be closed, 2 it may not leave the status the case event's binding is on.");
            SchemaComment.OnColumn(migration, "ProcessHook", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessHook", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessHook", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "ProcessHook", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "ProcessHook", "Description",
                "Optional free text the user enters to describe what this case event is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void CreateProcessInstance(Migration migration)
        {
            migration.Create.Table("ProcessInstance")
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
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("EndedDate").AsDateTime().Nullable()
                .WithColumn("EndedUser").AsString(200).Nullable()
                .WithColumn("EndedNote").AsString(2000).Nullable()
                .WithColumn("CurrentStepKey").AsString(100).Nullable()
                .WithColumn("CurrentStepName").AsString(200).Nullable()
                .WithColumn("WaitingOnKindId").AsInt16().Nullable()
                .WithColumn("WaitingOnName").AsString(200).Nullable()
                .WithColumn("WaitingSince").AsDateTime().Nullable()
                .WithColumn("DueDate").AsDateTime().Nullable()
                .WithColumn("Overdue").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("HasIncident").AsBoolean().NotNullable().WithDefaultValue(false)
                .WithColumn("LastChangeDate").AsDateTime().Nullable()
                .WithColumn("Outcome").AsString(200).Nullable()
                .WithColumn("MirroredDate").AsDateTime().Nullable()
                .WithColumn("StartedVia").AsString(50).Nullable();

            migration.Create.Index("IX_ProcessInstance_CreatedDate").OnTable("ProcessInstance").OnColumn("CreatedDate")
                .Ascending();

            migration.Create.Index("IX_ProcessInstance_DefinitionVersionId").OnTable("ProcessInstance")
                .OnColumn("DefinitionVersionId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessInstance_EndedDate_Ended" ON "ProcessInstance" ("EndedDate") WHERE "EndedDate" IS NOT NULL""");

            migration.Create.Index("IX_ProcessInstance_HookId").OnTable("ProcessInstance").OnColumn("HookId")
                .Ascending();

            migration.Create.Index("IX_ProcessInstance_Running").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("BusinessKey").Ascending().OnColumn("StateId")
                .Ascending();

            migration.Create.Index("IX_ProcessInstance_TenantRegistryId_BusinessKey").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("BusinessKey").Ascending();

            migration.Create.Index("IX_ProcessInstance_Tenant_State_DefinitionKey").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StateId").Ascending().OnColumn("DefinitionKey")
                .Ascending();

            migration.Create.Index("UX_ProcessInstance_Tenant_DedupKey").OnTable("ProcessInstance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("DedupKey").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "ProcessInstance",
                "One process Jube started on the process engine, for a business key such as a case id. StateId is 1 running, 2 completed, 3 terminated, 4 cancelled. The columns from CurrentStepKey to MirroredDate are a searchable copy of what the engine knows, refreshed about every 30 seconds while the instance runs, so it can be filtered and sorted without asking the engine; they can lag the engine by that long.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "DefinitionKey",
                "The BPMN process id the instance runs.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "DefinitionVersionId",
                "The approved version of the definition the instance was started on, matching ProcessDefinitionVersion.Id.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "BusinessKey",
                "What the instance is about, such as a case id.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "DedupKey",
                "Idempotency key for the start. Null engine instance id means the start was recorded but the engine has not yet confirmed it; a retry looks the instance up by business key before starting again.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "EngineInstanceId",
                "The id the process engine gave the instance. Null until the engine has confirmed the start.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "StartedUser",
                "The user a manual start was made by, or the run-as account for a start made by a hook. Agent steps run as this user.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "RunAsUser",
                "The Jube user the service tasks of the instance run as, copied from the definition version it was started on.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "HookId",
                "The hook that started the instance, matching ProcessHook.Id. Null for a manual start.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "OutboxId",
                "The outbox event that started the instance, matching ProcessOutbox.Id. Null for a manual start.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "StateId",
                "1 running, 2 completed, 3 terminated by the engine, 4 cancelled by a person. Refreshed from the engine when a completion policy is checked.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "EndedDate",
                "When the instance was seen to have ended.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "EndedUser",
                "Who cancelled the instance, when a person did.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "EndedNote",
                "The reason given when a person cancelled the instance.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "CurrentStepKey",
                "The BPMN element id of the step the instance is at now, from the open task or the engine's open activity. Null before the first refresh.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "CurrentStepName",
                "The name of the step the instance is at now, as shown to people. Falls back to the element id when the diagram gives no name.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "WaitingOnKindId",
                "What the instance waits for: 1 a role (an unclaimed task for a candidate group), 2 a person (a claimed task), 3 a timer, 4 a message or reply, 5 nothing (the engine or a Jube step is working). Null before the first refresh.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "WaitingOnName",
                "The role name for a role wait, the user name for a person wait, otherwise null.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "WaitingSince",
                "When the current wait began: the task created time, or the start of the open activity.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "DueDate",
                "When the open task falls due, from the due period on the task in the diagram. Null when the step has no due period.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "Overdue",
                "True when the open task is past its DueDate at the last refresh.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "HasIncident",
                "True when a step of the instance failed and has not been put right, taken from the step ledger at the last refresh.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "LastChangeDate",
                "When the instance last moved to a different step or a different wait. Falls back to CreatedDate when never changed.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "Outcome",
                "The value of the process variable named outcome when the instance ended, otherwise null.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "MirroredDate",
                "When the searchable columns were last refreshed from the engine. Show it as the as of time of any list built on them.");
            SchemaComment.OnColumn(migration, "ProcessInstance", "StartedVia",
                "How the instance was started: ui, api or ask-jooby by a person, or activation-rule when an Activation Rule match started it. Null for a start made by a hook, a binding or a demonstration seed.");
        }

        private static void CreateProcessOffer(Migration migration)
        {
            migration.Create.Table("ProcessOffer")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityKindId").AsInt16().NotNullable()
                .WithColumn("EntityGuid").AsGuid().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("SortOrder").AsInt32().NotNullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessOffer_Entity_DefinitionKey" ON "ProcessOffer" ("TenantRegistryId", "EntityKindId", "EntityGuid", "DefinitionKey") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessOffer",
                "A process offered to people working a case in one case workflow status, or in a case workflow as the default for every status that offers nothing of its own. The offered processes are the only ones that can be started by hand on a case in that status. Keyed by the stable guid of the status or workflow. When nothing is offered for a case, none can be started by hand unless the ProcessOfferAnyWhenNoneConfigured setting is True.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "Guid", "The stable identifier of the offer.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "TenantRegistryId", "The tenant the offer belongs to.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "EntityKindId",
                "What the offer is attached to: 3 a case workflow status, 4 a case workflow (the default for statuses that offer nothing).");
            SchemaComment.OnColumn(migration, "ProcessOffer", "EntityGuid",
                "The guid of the status or case workflow the process is offered on.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "DefinitionKey",
                "The key of the approved BPMN process offered, the same key a process definition carries.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "SortOrder",
                "The position of the process in the list shown to people, lowest first.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "CreatedUser",
                "The user who saved the list of offers this row belongs to.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "CreatedDate", "When the offer was saved.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "ProcessOffer", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }

        private static void CreateProcessOutbox(Migration migration)
        {
            migration.Create.Table("ProcessOutbox")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EventKindId").AsInt16().NotNullable()
                .WithColumn("ScopeId").AsInt32().Nullable()
                .WithColumn("BusinessKey").AsString(100).NotNullable()
                .WithColumn("VariablesJson").AsString().Nullable()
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

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessOutbox_CreatedDate" ON "ProcessOutbox" ("CreatedDate") WHERE "StatusId" = 3""");

            migration.Create.Index("IX_ProcessOutbox_StatusId_NextAttemptDate").OnTable("ProcessOutbox")
                .OnColumn("StatusId").Ascending().OnColumn("NextAttemptDate").Ascending();

            SchemaComment.OnTable(migration, "ProcessOutbox",
                "Durable queue of platform events waiting to be matched to hooks. A host writes a row in the same database transaction as the change that caused it, so the event is never lost, and a background starter drains the table with retry and back-off. Dead rows are visible with a reason code.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "EventKindId",
                "The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "ScopeId",
                "The scope of the event that hooks can be narrowed to, such as the case workflow id. Null when the event has none.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "BusinessKey",
                "The business key of the event, such as the case id.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "VariablesJson",
                "JSON of the values of the event offered to hooks as process variables.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "Actor", "The user whose action caused the event.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "OriginProcessInstanceId",
                "Set when the event was caused by a step of a running process. Hooks that are not re-entrant ignore such events.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "CorrelationId",
                "Identifier that ties the event to the instances and emissions that follow from it.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "StatusId",
                "1 pending, 2 processing, 3 done, 4 dead after repeated failure.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "Attempts",
                "How many times handling has been attempted.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "NextAttemptDate",
                "When the event will next be tried (UTC).");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "LockedUntilDate",
                "Until when the starter that picked the event up holds it (UTC), after which another may take it. Null when it is not held.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "ReasonCode",
                "Why the row is dead or last failed, as a short code rather than error text.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "HooksMatched",
                "How many hooks matched the event, once handled.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "HooksFired",
                "How many of the matched hooks started or correlated a process.");
            SchemaComment.OnColumn(migration, "ProcessOutbox", "CompletedDate",
                "When handling finished (UTC). Null until then.");
        }

        private static void CreateProcessStepLedger(Migration migration)
        {
            migration.Create.Table("ProcessStepLedger")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("ExternalTaskId").AsString(100).NotNullable()
                .WithColumn("Topic").AsString(200).NotNullable()
                .WithColumn("ProcessInstanceId").AsString(100).NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("ActivityId").AsString(255).Nullable()
                .WithColumn("BusinessKey").AsString(100).Nullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Attempts").AsInt32().NotNullable()
                .WithColumn("ResultJson").AsString().Nullable()
                .WithColumn("ErrorCode").AsString(64).Nullable()
                .WithColumn("Message").AsString(500).Nullable()
                .WithColumn("WorkerId").AsString(100).Nullable()
                .WithColumn("StartedDate").AsDateTime().NotNullable()
                .WithColumn("FinishedDate").AsDateTime().Nullable()
                .WithColumn("AcknowledgedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessStepLedger_FinishedDate" ON "ProcessStepLedger" ("FinishedDate") WHERE "FinishedDate" IS NOT NULL""");

            migration.Create.Index("IX_ProcessStepLedger_TenantRegistryId_ProcessInstanceId")
                .OnTable("ProcessStepLedger")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("ProcessInstanceId").Ascending();

            migration.Create.Index("UX_ProcessStepLedger_Tenant_ExternalTask").OnTable("ProcessStepLedger")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("ExternalTaskId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "ProcessStepLedger",
                "One row for each process engine external task a Jube worker has picked up, written before the step runs and finished before the engine is told. It is what makes a step run once: when the engine redelivers a task whose lock expired, the stored outcome is replayed to the engine instead of repeating the step's side effects.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "ExternalTaskId",
                "The id the process engine gave the external task.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "Topic",
                "The external task topic, which names the step the worker runs.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "ProcessInstanceId",
                "The id the process engine gave the instance the task belongs to.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "DefinitionKey",
                "The BPMN process id of the instance.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "ActivityId",
                "The BPMN activity id of the step in the definition.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "BusinessKey",
                "The business key of the instance, such as the case id.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "StatusId",
                "1 running, 2 completed, 3 ended with a modelled BPMN error, 4 failed and may be retried. A task found still running when it is redelivered has an unknown outcome and is failed for a person to decide.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "Attempts",
                "How many times the task has been delivered to a worker.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "ResultJson",
                "JSON object of the variables the step returned to the process, before they were prefixed with the activity id.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "ErrorCode",
                "The BPMN error code raised, or a short failure code; never error text from the engine or the database.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "Message",
                "A short account of the outcome, for a person reading the ledger.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "WorkerId", "The worker that picked the task up.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "StartedDate",
                "When the worker began the step (UTC).");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "FinishedDate",
                "When the step finished with an outcome (UTC). Null while it is running.");
            SchemaComment.OnColumn(migration, "ProcessStepLedger", "AcknowledgedDate",
                "When the engine accepted the outcome. Null with a finished outcome means the engine has not yet been told, and the next delivery of the task reports it.");
        }

        private static void CreateProcessTaskClaim(Migration migration)
        {
            migration.Create.Table("ProcessTaskClaim")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("ClaimedUser").AsString(200).NotNullable()
                .WithColumn("ClaimedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessTaskClaim_Task" ON "ProcessTaskClaim" ("TenantRegistryId", "EngineTaskId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessTaskClaim",
                "Who claimed a process task and when, so a task held too long can be released and a supervisor can see how long it has been held. A row exists only while the task is claimed.");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "EngineTaskId",
                "The id the process engine gave the user task.");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "ClaimedUser", "The user who holds the task.");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "ClaimedDate", "When the task was claimed (UTC).");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessTaskClaim", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
        }

        private static void CreateProcessTaskCompletion(Migration migration)
        {
            migration.Create.Table("ProcessTaskCompletion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("ProcessInstanceId").AsString(100).NotNullable()
                .WithColumn("FormEntryId").AsInt32().Nullable()
                .WithColumn("CompletedUser").AsString(255).NotNullable()
                .WithColumn("StartedDate").AsDateTime().NotNullable()
                .WithColumn("AcknowledgedDate").AsDateTime().Nullable()
                .WithColumn("TaskDefinitionKey").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ProcessTaskCompletion_AcknowledgedDate" ON "ProcessTaskCompletion" ("AcknowledgedDate") WHERE "AcknowledgedDate" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_ProcessTaskCompletion_Tenant_EngineTask" ON "ProcessTaskCompletion" ("TenantRegistryId", "EngineTaskId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "ProcessTaskCompletion",
                "One row for each process user task a person has completed through Jube, keyed by the engine's task id. It is what makes completing a task safe to retry: the form entry is saved once and its id is recorded here, so a retry after the engine call failed completes the task without saving the entry again.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "EngineTaskId",
                "The id the process engine gave the user task.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "ProcessInstanceId",
                "The id the process engine gave the instance the task belongs to.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "FormEntryId",
                "The case form entry the person submitted for the task, once saved. Null for a task with no form or before the entry was saved.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "CompletedUser",
                "The user who completed the task.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "StartedDate",
                "When the completion was first attempted (UTC).");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "AcknowledgedDate",
                "When the engine accepted the completion. Null means the engine has not yet been told, and the next attempt reports it.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "TaskDefinitionKey",
                "The id of the step in the process diagram that the person completed. A step that requires a different person refuses someone who completed any other step of the instance, but not someone who completed this same step on an earlier turn of a rework loop. Null on rows written before the column existed, which are treated as other steps.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "ProcessTaskCompletion", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
        }

        private static void CreateProcessTaskEmail(Migration migration)
        {
            migration.Create.Table("ProcessTaskEmail")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EngineTaskId").AsString(100).NotNullable()
                .WithColumn("RecipientUser").AsString(255).NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_ProcessTaskEmail_CreatedDate").OnTable("ProcessTaskEmail")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("UX_ProcessTaskEmail_Tenant_Task_Recipient_Kind").OnTable("ProcessTaskEmail")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EngineTaskId").Ascending().OnColumn("RecipientUser")
                .Ascending().OnColumn("KindId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "ProcessTaskEmail",
                "One row for each email the process task notifier has sent, or tried to send, to one person about one process user task. A row is written before the email is sent, so a restart can never send the same email twice: a task is told about at most once per person per kind. Used only when the ProcessTaskEmail setting is True. Holds no email text and no address.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "TenantRegistryId", "The tenant of the task.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "EngineTaskId",
                "The process engine's identifier of the user task the email was about.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "RecipientUser",
                "The Jube user name the email was sent to.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "KindId",
                "Why the email was sent: 1 the task was created for the person or their role, 2 the task became overdue.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "StatusId",
                "What happened: 1 sent, 2 the mail server refused or failed and the email is not retried.");
            SchemaComment.OnColumn(migration, "ProcessTaskEmail", "CreatedDate",
                "When the notifier claimed the email, in UTC.");
        }

        private static void CreateWorkingCalendar(Migration migration)
        {
            migration.Create.Table("WorkingCalendar")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("TimeZoneId").AsString(100).NotNullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(200).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_WorkingCalendar_Tenant" ON "WorkingCalendar" ("TenantRegistryId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "WorkingCalendar",
                "The working calendar of one tenant, one row per tenant: the time zone in which working hours are read. A process step that declares its due time in working hours (the jube.dueBusiness property) counts only the time inside the working days and holidays recorded against this calendar. A tenant with no row uses Monday to Friday 09:00 to 17:00 UTC with no holidays.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "Guid", "The stable identifier of the calendar.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "TenantRegistryId",
                "The tenant the calendar belongs to. A tenant has at most one.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "TimeZoneId",
                "The IANA time zone name, such as Europe/London, in which the working day start and end times and the holidays are read. Daylight saving changes follow the zone.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "CreatedUser",
                "The user who first saved the calendar, or null for the seeded default.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "CreatedDate",
                "When the calendar was first saved, in UTC.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "UpdatedUser",
                "The user who last saved the calendar.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "UpdatedDate",
                "When the calendar was last saved, in UTC.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "WorkingCalendar", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }

        private static void CreateWorkingCalendarDay(Migration migration)
        {
            migration.Create.Table("WorkingCalendarDay")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("WorkingCalendarId").AsInt32().NotNullable()
                .WithColumn("DayOfWeekId").AsInt16().NotNullable()
                .WithColumn("StartMinute").AsInt16().NotNullable()
                .WithColumn("EndMinute").AsInt16().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Create.Index("IX_WorkingCalendarDay_Calendar").OnTable("WorkingCalendarDay")
                .OnColumn("WorkingCalendarId").Ascending();

            SchemaComment.OnTable(migration, "WorkingCalendarDay",
                "One working period of one weekday in a working calendar. A weekday with no row is not a working day, and a weekday may have several rows, for example a morning and an afternoon either side of a break.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "WorkingCalendarId",
                "The working calendar the period belongs to.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "DayOfWeekId",
                "The weekday: 0 Sunday, 1 Monday, 2 Tuesday, 3 Wednesday, 4 Thursday, 5 Friday, 6 Saturday, the same numbering as the .NET DayOfWeek.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "StartMinute",
                "When the period starts, in minutes after local midnight in the calendar's time zone, 0 to 1439. 540 is 09:00.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "EndMinute",
                "When the period ends, in minutes after local midnight in the calendar's time zone, 1 to 1440 and after the start. 1020 is 17:00.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "WorkingCalendarDay", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }

        private static void CreateWorkingCalendarHoliday(Migration migration)
        {
            migration.Create.Table("WorkingCalendarHoliday")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("WorkingCalendarId").AsInt32().NotNullable()
                .WithColumn("HolidayDate").AsDate().NotNullable()
                .WithColumn("Name").AsString(200).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_WorkingCalendarHoliday_Calendar_Date" ON "WorkingCalendarHoliday" ("WorkingCalendarId", "HolidayDate") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "WorkingCalendarHoliday",
                "A whole day on which a working calendar does not work, whatever the weekday. The date is a local calendar date in the time zone of the calendar.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "WorkingCalendarId",
                "The working calendar the holiday belongs to.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "HolidayDate",
                "The local calendar date, in the calendar's time zone, on which nobody works.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "Name",
                "What the holiday is called, such as Christmas Day. For people only.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "DeletedUser",
                "The user who logically deleted the row, or the user who ran the Preservation import that cleared it.");
            SchemaComment.OnColumn(migration, "WorkingCalendarHoliday", "ImportId",
                "The Preservation import that logically deleted the row as the first step of replacing the tenant's process configuration, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }
    }
}