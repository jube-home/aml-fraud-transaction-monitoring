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

    public static class CaseSuppressionSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseSuppression(migration);
            CreateCaseSuppressionApproval(migration);
            CreateCaseSuppressionTarget(migration);
            CreateCaseSuppressionTransaction(migration);
            CreateCaseSuppressionVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_CaseSuppression_CaseId_Case_Id").FromTable("CaseSuppression")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseSuppressionApproval_CaseSuppressionId_CaseSuppression_Id")
                .FromTable("CaseSuppressionApproval").ForeignColumn("CaseSuppressionId")
                .ToTable("CaseSuppression").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseSuppressionTarget_CaseSuppressionId_CaseSuppression_Id")
                .FromTable("CaseSuppressionTarget").ForeignColumn("CaseSuppressionId")
                .ToTable("CaseSuppression").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseSuppressionTransaction_CaseSuppressionId_CaseSuppression")
                .FromTable("CaseSuppressionTransaction").ForeignColumn("CaseSuppressionId")
                .ToTable("CaseSuppression").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseSuppressionVersion_CaseSuppressionId_CaseSuppression_Id")
                .FromTable("CaseSuppressionVersion").ForeignColumn("CaseSuppressionId")
                .ToTable("CaseSuppression").PrimaryColumn("Id");
        }

        private static void CreateCaseSuppression(Migration migration)
        {
            migration.Create.Table("CaseSuppression")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseKey").AsString().Nullable()
                .WithColumn("CaseKeyValue").AsString().Nullable()
                .WithColumn("OverrideKey").AsString(256).NotNullable()
                .WithColumn("OverrideKeyValue").AsString(256).NotNullable()
                .WithColumn("PathId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Reason").AsString().Nullable()
                .WithColumn("ExpiryDate").AsDateTime().NotNullable()
                .WithColumn("StateId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("SourceId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("CountInCase").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("FirstSeenDate").AsDateTime().Nullable()
                .WithColumn("LastSeenDate").AsDateTime().Nullable()
                .WithColumn("WiderCountStateId").AsInt32().NotNullable().WithDefaultValue(2)
                .WithColumn("WiderTransactions").AsInt32().Nullable()
                .WithColumn("WiderKeys").AsInt32().Nullable()
                .WithColumn("WiderCapped").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecidedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseSuppression_CaseId").OnTable("CaseSuppression").OnColumn("CaseId")
                .Ascending();

            migration.Create.Index("IX_CaseSuppression_CaseKey_CaseKeyValue").OnTable("CaseSuppression")
                .OnColumn("CaseKey").Ascending().OnColumn("CaseKeyValue").Ascending();

            migration.Create.Index("IX_CaseSuppression_StateId_CreatedDate").OnTable("CaseSuppression")
                .OnColumn("StateId").Ascending().OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "CaseSuppression",
                "A request, made from a case, to suppress or force an override key and value on models and activation rules. Nothing reaches the engine until enough different people have approved it; approval applies it through the override services in one transaction. The override tables are untouched until then. Not a kind of note and not an extension of the override tables.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "CaseId",
                "The case the request was made from; tenant and role visibility follow the case.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "CaseKey", "Copied from the case.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "CaseKeyValue", "Copied from the case.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "OverrideKey",
                "The name of the request XPath (flagged Enable Override) the suppression matches on, for example an IP address field.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "OverrideKeyValue",
                "The value of the override key, resolved by the server from the case journal, never supplied freely by the browser.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "PathId",
                "How the key was chosen. 1 CaseKey (the case key and value of the case itself), 2 Transaction (a value picked from the distinct values of the case key journal).");
            SchemaComment.OnColumn(migration, "CaseSuppression", "Reason",
                "Why, required. Pre-filled by the interface from facts, editable.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "ExpiryDate",
                "When the override created on approval is removed by the engine. Required and in the future when requested. Requests do not lapse.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "StateId",
                "Where the request is. 1 Pending (awaiting approval, no engine effect), 2 Approved (applied), 3 Rejected (a version ended by a rejection), 4 Retracted (withdrawn by the maker). Whether an approved request has since expired or been removed is resolved against the override rows, not stored.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "SourceId",
                "Who raised it. 1 User (a person through the Decide Suppress lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "Version",
                "Increases each time the maker resubmits; each version has its own approvals.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "CountInCase",
                "Transactions in the case key journal (and merged lanes) that carried the value when the request was made.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "FirstSeenDate", "Earliest of those transactions.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "LastSeenDate", "Latest of those transactions.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "WiderCountStateId",
                "Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).");
            SchemaComment.OnColumn(migration, "CaseSuppression", "WiderTransactions",
                "Transactions in the model archive carrying the value, capped; null when not counted.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "WiderKeys",
                "Distinct case keys among those transactions, capped; null when not counted.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "WiderCapped",
                "1 when the wider count stopped at its cap and the true figure is higher.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "CreatedUser",
                "The maker. For AskJooby, the user it acted for.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "DecidedDate",
                "When the request was approved or rejected (UTC). Null while it is undecided.");
            SchemaComment.OnColumn(migration, "CaseSuppression", "DecidedUser",
                "The user whose decision last moved the request: the approver, the rejecter or the retracting maker.");
        }

        private static void CreateCaseSuppressionApproval(Migration migration)
        {
            migration.Create.Table("CaseSuppressionApproval")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseSuppressionId").AsInt32().NotNullable()
                .WithColumn("SuppressionVersion").AsInt32().NotNullable()
                .WithColumn("DecisionId").AsInt32().NotNullable()
                .WithColumn("Note").AsString(1000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseSuppressionApproval_CaseSuppressionId_SuppressionVersion")
                .OnTable("CaseSuppressionApproval")
                .OnColumn("CaseSuppressionId").Ascending().OnColumn("SuppressionVersion").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_CaseSuppressionApproval_OneApprovalPerUser" ON "CaseSuppressionApproval" ("CaseSuppressionId", "SuppressionVersion", "CreatedUser") WHERE "DecisionId" = 1""");

            SchemaComment.OnTable(migration, "CaseSuppressionApproval",
                "One decision on one version of a request. It is recorded only for a request that awaits a decision of its own, which one approval decides; the maker cannot approve, and nobody approves a version twice. A request made now is applied at once and its override is approved on the model, so it records nothing here.");
            SchemaComment.OnColumn(migration, "CaseSuppressionApproval", "CaseSuppressionId",
                "The request the decision is about, matching CaseSuppression.Id.");
            SchemaComment.OnColumn(migration, "CaseSuppressionApproval", "SuppressionVersion",
                "The CaseSuppression version the decision applies to.");
            SchemaComment.OnColumn(migration, "CaseSuppressionApproval", "DecisionId",
                "1 Approved, 2 Rejected, 3 Retracted, 4 Resubmitted.");
            SchemaComment.OnColumn(migration, "CaseSuppressionApproval", "Note",
                "Optional note, up to 1000 characters.");
        }

        private static void CreateCaseSuppressionTarget(Migration migration)
        {
            migration.Create.Table("CaseSuppressionTarget")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseSuppressionId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelGuid").AsGuid().NotNullable()
                .WithColumn("EntityAnalysisModelName").AsString().Nullable()
                .WithColumn("RuleName").AsString().Nullable()
                .WithColumn("OverrideKindId").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AppliedOverrideId").AsInt32().Nullable()
                .WithColumn("AppliedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseSuppressionTarget_AppliedOverrideId").OnTable("CaseSuppressionTarget")
                .OnColumn("AppliedOverrideId").Ascending();

            migration.Create.Index("IX_CaseSuppressionTarget_CaseSuppressionId").OnTable("CaseSuppressionTarget")
                .OnColumn("CaseSuppressionId").Ascending();

            SchemaComment.OnTable(migration, "CaseSuppressionTarget",
                "What a request asks to suppress or force: a whole model (RuleName null) or one activation rule on a model. Once applied, AppliedOverrideId points at the row created in EntityAnalysisModelOverride (no RuleName) or EntityAnalysisModelActivationRuleOverride (RuleName set).");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "CaseSuppressionId",
                "The request the target belongs to, matching CaseSuppression.Id.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "EntityAnalysisModelGuid",
                "The model, by Guid.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "EntityAnalysisModelName",
                "The model name when the request was made, so the request reads after a rename.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "RuleName",
                "The activation rule name, or null for the whole model.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "OverrideKindId",
                "How the override acts. 0 Suppress, 1 Force (permission 62), the same values as the override tables.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "AppliedOverrideId",
                "Id of the override row created or found already in force when the request was approved; null until applied.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTarget", "AppliedDate",
                "When the override was created from the target (UTC). Null until the request is applied.");
        }

        private static void CreateCaseSuppressionTransaction(Migration migration)
        {
            migration.Create.Table("CaseSuppressionTransaction")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseSuppressionId").AsInt32().NotNullable()
                .WithColumn("ArchiveId").AsInt64().NotNullable()
                .WithColumn("ReferenceDate").AsDateTime().Nullable()
                .WithColumn("LaneKey").AsString().Nullable();

            migration.Create.Index("IX_CaseSuppressionTransaction_CaseSuppressionId")
                .OnTable("CaseSuppressionTransaction")
                .OnColumn("CaseSuppressionId").Ascending();

            SchemaComment.OnTable(migration, "CaseSuppressionTransaction",
                "The evidence for a request: the archive transactions the analyst ticked as the reason for suppressing. Kept so the case and the approver see the same context.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTransaction", "CaseSuppressionId",
                "The request the transaction is evidence for, matching CaseSuppression.Id.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTransaction", "ArchiveId",
                "The Archive row. Verified on request to be in the case journal scope and to carry the value.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTransaction", "ReferenceDate",
                "The reference date of the transaction when the request was made.");
            SchemaComment.OnColumn(migration, "CaseSuppressionTransaction", "LaneKey",
                "The merged journal key the transaction came from, or null for the case key itself.");
        }

        private static void CreateCaseSuppressionVersion(Migration migration)
        {
            migration.Create.Table("CaseSuppressionVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseSuppressionId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseKey").AsString().Nullable()
                .WithColumn("CaseKeyValue").AsString().Nullable()
                .WithColumn("OverrideKey").AsString(256).NotNullable()
                .WithColumn("OverrideKeyValue").AsString(256).NotNullable()
                .WithColumn("PathId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Reason").AsString().Nullable()
                .WithColumn("ExpiryDate").AsDateTime().NotNullable()
                .WithColumn("StateId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("SourceId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("CountInCase").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("FirstSeenDate").AsDateTime().Nullable()
                .WithColumn("LastSeenDate").AsDateTime().Nullable()
                .WithColumn("WiderCountStateId").AsInt32().NotNullable().WithDefaultValue(2)
                .WithColumn("WiderTransactions").AsInt32().Nullable()
                .WithColumn("WiderKeys").AsInt32().Nullable()
                .WithColumn("WiderCapped").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecidedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseSuppressionVersion_CaseSuppressionId").OnTable("CaseSuppressionVersion")
                .OnColumn("CaseSuppressionId").Ascending();

            SchemaComment.OnTable(migration, "CaseSuppressionVersion",
                "The earlier state of a CaseSuppression recorded each time it is updated; the live row is in CaseSuppression.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CaseSuppressionId",
                "The request this earlier state belongs to.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CaseId",
                "The case the request was made from; tenant and role visibility follow the case.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CaseKey", "Copied from the case.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CaseKeyValue", "Copied from the case.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "OverrideKey",
                "The name of the request XPath (flagged Enable Override) the suppression matches on, for example an IP address field.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "OverrideKeyValue",
                "The value of the override key, resolved by the server from the case journal, never supplied freely by the browser.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "PathId",
                "How the key was chosen. 1 CaseKey (the case key and value of the case itself), 2 Transaction (a value picked from the distinct values of the case key journal).");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "Reason",
                "Why, required. Pre-filled by the interface from facts, editable.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "ExpiryDate",
                "When the override created on approval is removed by the engine. Required and in the future when requested. Requests do not lapse.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "StateId",
                "Where the request is. 1 Pending (awaiting approval, no engine effect), 2 Approved (applied), 3 Rejected (a version ended by a rejection), 4 Retracted (withdrawn by the maker). Whether an approved request has since expired or been removed is resolved against the override rows, not stored.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "SourceId",
                "Who raised it. 1 User (a person through the Decide Suppress lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "Version",
                "Increases each time the maker resubmits; each version has its own approvals.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CountInCase",
                "Transactions in the case key journal (and merged lanes) that carried the value when the request was made.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "FirstSeenDate",
                "Earliest of those transactions.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "LastSeenDate",
                "Latest of those transactions.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "WiderCountStateId",
                "Whether the wider count could be made. 1 Counted, 2 NotIndexed (the archive index for the key was not ready, the wider impact was unknown).");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "WiderTransactions",
                "Transactions in the model archive carrying the value, capped; null when not counted.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "WiderKeys",
                "Distinct case keys among those transactions, capped; null when not counted.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "WiderCapped",
                "1 when the wider count stopped at its cap and the true figure is higher.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "CreatedUser",
                "The maker. For AskJooby, the user it acted for.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "DecidedDate",
                "When the request was approved or rejected (UTC). Null while it is undecided.");
            SchemaComment.OnColumn(migration, "CaseSuppressionVersion", "DecidedUser",
                "The user whose decision last moved the request: the approver, the rejecter or the retracting maker.");
        }
    }
}