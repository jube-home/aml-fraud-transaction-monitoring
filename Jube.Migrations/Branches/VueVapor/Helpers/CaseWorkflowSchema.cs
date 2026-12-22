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

    public static class CaseWorkflowSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseWorkflowDispatch(migration);
            CreateCaseWorkflowFormValidator(migration);
            CreateCaseWorkflowFormValidatorVersion(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterCaseWorkflow(migration);
            AlterCaseWorkflowAction(migration);
            AlterCaseWorkflowActionVersion(migration);
            AlterCaseWorkflowDisplay(migration);
            AlterCaseWorkflowDisplayVersion(migration);
            AlterCaseWorkflowFilter(migration);
            AlterCaseWorkflowFilterVersion(migration);
            AlterCaseWorkflowForm(migration);
            AlterCaseWorkflowFormEntry(migration);
            AlterCaseWorkflowFormVersion(migration);
            AlterCaseWorkflowMacro(migration);
            AlterCaseWorkflowMacroVersion(migration);
            AlterCaseWorkflowStatus(migration);
            AlterCaseWorkflowStatusVersion(migration);
            AlterCaseWorkflowVersion(migration);
            AlterCaseWorkflowXPath(migration);
            AlterCaseWorkflowXPathVersion(migration);
        }

        private static void CreateCaseWorkflowDispatch(Migration migration)
        {
            migration.Create.Table("CaseWorkflowDispatch")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseId").AsInt32().Nullable()
                .WithColumn("CaseKey").AsString().Nullable()
                .WithColumn("CaseKeyValue").AsString().Nullable()
                .WithColumn("SourceKindId").AsInt16().Nullable()
                .WithColumn("SourceId").AsInt32().Nullable()
                .WithColumn("SourceName").AsString().Nullable()
                .WithColumn("ChannelId").AsInt16().Nullable()
                .WithColumn("ModeId").AsInt16().Nullable()
                .WithColumn("Destination").AsString().Nullable()
                .WithColumn("Subject").AsString().Nullable()
                .WithColumn("Body").AsString().Nullable()
                .WithColumn("OutcomeId").AsInt16().Nullable()
                .WithColumn("Detail").AsString().Nullable()
                .WithColumn("ResponseStatus").AsInt32().Nullable()
                .WithColumn("CorrelationId").AsGuid().Nullable()
                .WithColumn("Rows").AsCustom("jsonb").Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseWorkflowDispatch_CaseId").OnTable("CaseWorkflowDispatch").OnColumn("CaseId")
                .Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseWorkflowDispatch_CaseKey_CaseKeyValue_CreatedDate" ON "CaseWorkflowDispatch" ("CaseKey", "CaseKeyValue", "CreatedDate" DESC)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseWorkflowDispatch_Key_Value_Id" ON "CaseWorkflowDispatch" ("CaseKey", "CaseKeyValue", "Id" DESC)""");

            SchemaComment.OnTable(migration, "CaseWorkflowDispatch",
                "The audit of every email, SMS and HTTP call a case workflow Form, Macro, Action or Status fired for a case: what was rendered and sent, to whom, what came back, and the SQL rows it was drawn from. Written whether the call was sent, failed or was refused before it left. Joins Case by CaseId and by CaseKey and CaseKeyValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "CaseId",
                "The case the call was fired for, matching Case.Id.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "CaseKey",
                "The key name of the case the call was fired for, as on Case.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "CaseKeyValue",
                "The key value of the case the call was fired for, as on Case.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "SourceKindId",
                "What fired the call: 1 Form, a form entry was completed; 2 Macro, a macro was run; 3 Action, a note was added with the action; 4 Status, the case moved to the status; 5 Release hook, a held payment was released or refused.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "SourceId",
                "The id of the Form, Macro, Action or Status named by SourceKindId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "SourceName",
                "Name of the Form, Macro, Action or Status that fired the call, as it was at the time.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "ChannelId",
                "How it was sent: 1 Email, 2 SMS, 3 HTTP POST, 4 HTTP GET.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "ModeId",
                "How it was drawn: 1 Payload, the earlier substitution from the case's stored payload; 2 SQL, rendered from the rows of the record's SQL.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "Destination",
                "The rendered recipients or, for HTTP, the rendered URL.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "Subject", "The rendered subject, for an email.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "Body",
                "The rendered message, or for an HTTP POST the JSON body sent.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "OutcomeId",
                "What happened: 1 Sent, the provider accepted it; 2 Failed, it was sent but failed, see Detail; 3 Refused, it was not sent because the rendered destination or endpoint was not allowed or the SQL failed, see Detail.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "Detail",
                "Why the call failed or was refused. Null when it was sent.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "ResponseStatus",
                "The HTTP status the provider or endpoint answered with. Null when it did not answer.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "CorrelationId",
                "The correlation id sent with an HTTP call, so the call can be found at the other end.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDispatch", "Rows",
                "The rows the SQL returned at the moment of the call, as a JSON array of objects keyed by column name; null when it was drawn from the stored payload.");
        }

        private static void CreateCaseWorkflowFormValidator(Migration migration)
        {
            migration.Create.Table("CaseWorkflowFormValidator")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowFormGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("FieldName").AsString().Nullable()
                .WithColumn("KindId").AsInt16().Nullable()
                .WithColumn("Argument1").AsString().Nullable()
                .WithColumn("Argument2").AsString().Nullable()
                .WithColumn("Sql").AsString().Nullable()
                .WithColumn("Message").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_CaseWorkflowFormValidator_CaseWorkflowFormGuid_Deleted")
                .OnTable("CaseWorkflowFormValidator")
                .OnColumn("CaseWorkflowFormGuid").Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowFormValidator",
                "One server-side validation rule for one field of a CaseWorkflowForm, paired to the HTML element by FieldName. The rules run, in order of Id, when a form entry is submitted and only for fields the template shows for the submitted values. Joins CaseWorkflowForm by CaseWorkflowFormGuid on Guid rather than on Id so that a configuration export carries the rule with the form. A KindId of 9 holds SQL in Sql that must return exactly one row and one column that is boolean true to pass.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "CaseWorkflowFormGuid",
                "Guid of the Case Workflow Form whose submission the validator checks.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "FieldName",
                "The name attribute of the form element the rule validates, matched ignoring case. A rule whose field is no longer in the template is ignored when the form is submitted.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "KindId",
                "The kind of rule: 1 Required, the field must have a value; 2 Required When, the field must have a value when the field named in Argument1 equals Argument2; 3 Range, the value must be between the minimum in Argument1 and the maximum in Argument2 (numbers or ISO dates, either may be blank); 4 Length, the value must be between Argument1 and Argument2 characters (either may be blank); 5 Pattern, the value must match the regular expression in Argument1; 6 Compare, the value must stand in the relation in Argument1 (eq, ne, lt, le, gt, ge) to the field named in Argument2; 7 In List, the value must be in the model list named in Argument1; 8 In Dictionary, the value must be a key of the model dictionary named in Argument1; 9 SQL, the scalar in Sql must be boolean true.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "Argument1",
                "The first argument of the rule; its meaning depends on KindId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "Argument2",
                "The second argument of the rule; its meaning depends on KindId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "Sql",
                "For KindId 9, a single SELECT that returns one boolean. It may use the bound parameters @value, the value of the field, @CaseId, @CaseKeyValue and @ followed by the name of any other field of the form. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as a failed validation.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "Message",
                "Optional text shown to the investigator when the rule fails, in place of the standard message for the kind.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidator", "Description",
                "Optional free text the user enters to describe what this Case Workflow Form Validator is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void CreateCaseWorkflowFormValidatorVersion(Migration migration)
        {
            migration.Create.Table("CaseWorkflowFormValidatorVersion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseWorkflowFormValidatorId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowFormGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("FieldName").AsString().Nullable()
                .WithColumn("KindId").AsInt16().Nullable()
                .WithColumn("Argument1").AsString().Nullable()
                .WithColumn("Argument2").AsString().Nullable()
                .WithColumn("Sql").AsString().Nullable()
                .WithColumn("Message").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_CaseWorkflowFormValidatorVersion_CaseWorkflowFormValidatorId")
                .OnTable("CaseWorkflowFormValidatorVersion")
                .OnColumn("CaseWorkflowFormValidatorId").Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowFormValidatorVersion",
                "The earlier state of a CaseWorkflowFormValidator recorded each time it is updated; the live row is in CaseWorkflowFormValidator.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "CaseWorkflowFormValidatorId",
                "The row this earlier state belongs to, matching CaseWorkflowFormValidator.Id.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "CaseWorkflowFormGuid",
                "Guid of the Case Workflow Form whose submission the validator checks.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "FieldName",
                "The name attribute of the form element the rule validates, matched ignoring case. A rule whose field is no longer in the template is ignored when the form is submitted.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "KindId",
                "The kind of rule: 1 Required, the field must have a value; 2 Required When, the field must have a value when the field named in Argument1 equals Argument2; 3 Range, the value must be between the minimum in Argument1 and the maximum in Argument2 (numbers or ISO dates, either may be blank); 4 Length, the value must be between Argument1 and Argument2 characters (either may be blank); 5 Pattern, the value must match the regular expression in Argument1; 6 Compare, the value must stand in the relation in Argument1 (eq, ne, lt, le, gt, ge) to the field named in Argument2; 7 In List, the value must be in the model list named in Argument1; 8 In Dictionary, the value must be a key of the model dictionary named in Argument1; 9 SQL, the scalar in Sql must be boolean true.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "Argument1",
                "The first argument of the rule; its meaning depends on KindId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "Argument2",
                "The second argument of the rule; its meaning depends on KindId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "Sql",
                "For KindId 9, a single SELECT that returns one boolean. It may use the bound parameters @value, the value of the field, @CaseId, @CaseKeyValue and @ followed by the name of any other field of the form. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as a failed validation.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "Message",
                "Optional text shown to the investigator when the rule fails, in place of the standard message for the kind.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormValidatorVersion", "Description",
                "The Description the Case Workflow Form Validator carried at the moment this superseded version was copied out of the live row in CaseWorkflowFormValidator.");
        }

        private static void AlterCaseWorkflow(Migration migration)
        {
            migration.Alter.Table("CaseWorkflow")
                .AddColumn("ValueField").AsString().Nullable()
                .AddColumn("TypologySeverityId").AsInt16().NotNullable().WithDefaultValue(3)
                .AddColumn("FirstViewTargetMinutes").AsInt32().Nullable()
                .AddColumn("OwnershipTargetMinutes").AsInt32().Nullable()
                .AddColumn("ResolutionTargetMinutes").AsInt32().Nullable()
                .AddColumn("RiskKappa").AsDouble().Nullable()
                .AddColumn("RiskRho").AsDouble().Nullable()
                .AddColumn("RiskPriorStrength").AsDouble().Nullable()
                .AddColumn("RiskBaseRatePrior").AsDouble().Nullable()
                .AddColumn("RiskDeadlineLaneDays").AsInt32().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeDays").AsDouble().Nullable()
                .AddColumn("RiskImpactWeights").AsString(200).Nullable()
                .AddColumn("RiskMoneyBands").AsString(200).Nullable()
                .AddColumn("RiskQaSampleRate").AsDouble().Nullable()
                .AddColumn("DailyGoal").AsInt32().Nullable()
                .AddColumn("EnableNarrative").AsInt16().Nullable()
                .AddColumn("GraphRegistryGuid").AsGuid().Nullable()
                .AddColumn("EnableGraph").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("FirstViewTargetInterval").AsString().Nullable()
                .AddColumn("FirstViewTargetValue").AsInt32().Nullable()
                .AddColumn("OwnershipTargetInterval").AsString().Nullable()
                .AddColumn("OwnershipTargetValue").AsInt32().Nullable()
                .AddColumn("ResolutionTargetInterval").AsString().Nullable()
                .AddColumn("ResolutionTargetValue").AsInt32().Nullable()
                .AddColumn("RiskDeadlineLaneInterval").AsString().Nullable()
                .AddColumn("RiskDeadlineLaneValue").AsInt32().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeInterval").AsString().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeValue").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflow", "ValueField",
                "Name of the field in the case payload that holds the money involved, such as Amount. The case risk impact reads it to place the case in a money band; null means the workflow has no money measure and impact rests on typology alone.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "TypologySeverityId",
                "How severe cases of this workflow are by nature, the typology component of case risk impact. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. A terrorist financing workflow is 5, structuring 3, low-value first-party fraud 2.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "FirstViewTargetMinutes",
                "Calculated by the application from FirstViewTargetInterval and FirstViewTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before anyone first looks at it. Null means no target. Measured from case creation to the first peek, skim or fetch.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "OwnershipTargetMinutes",
                "Calculated by the application from OwnershipTargetInterval and OwnershipTargetValue on every write; kept for queries. Service level: the most minutes a new case may wait before someone takes ownership by locking it. Null means no target. Measured from case creation to the first lock.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "ResolutionTargetMinutes",
                "Calculated by the application from ResolutionTargetInterval and ResolutionTargetValue on every write; kept for queries. Service level: the most minutes a case may stay open from creation to closure. Null means no target.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskKappa",
                "Case ranking: damping applied to every piece of evidence moving a case likelihood, between 0 and 1. Null uses the environment default CaseRiskKappa.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskRho",
                "Case ranking: the weight, between 0 and 1, given to evidence that shares inputs with stronger evidence. Null uses the environment default CaseRiskRho.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskPriorStrength",
                "Case ranking: how many imaginary cases at the prior base rate pull every estimate towards it. Null uses the environment default CaseRiskPriorStrength.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskBaseRatePrior",
                "Case ranking: the confirmed rate assumed before the workflow has closed cases with outcomes, between 0.001 and 0.999. Null uses the environment default CaseRiskBaseRatePrior.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskDeadlineLaneDays",
                "Calculated by the application from RiskDeadlineLaneInterval and RiskDeadlineLaneValue on every write; kept for queries. Case ranking: how many days before a diary deadline a case moves into the deadline near lane. Null uses the environment default CaseRiskDeadlineLaneDays.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskKeyHistoryHalfLifeDays",
                "Calculated by the application from RiskKeyHistoryHalfLifeInterval and RiskKeyHistoryHalfLifeValue on every write; kept for queries. Case ranking: the age in days at which earlier closed cases on the same case key count for half as much. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskImpactWeights",
                "Case ranking: five increasing comma separated weights, one per impact band from Minimal to Severe, multiplying likelihood into expected harm. Null uses the environment default CaseRiskImpactWeights.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskMoneyBands",
                "Case ranking: four increasing comma separated case values that separate the five money bands of impact. Null uses the environment default CaseRiskMoneyBands.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskQaSampleRate",
                "Case ranking: the share, from 0 to 0.5, of the workflow's low-priority cases picked at random for a quality review. 0 turns sampling off. Null uses the environment default CaseRiskQaSampleRate.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "DailyGoal",
                "How many cases each analyst aims to close in a UTC day, from 1 to 1000. It drives the daily progress ring and the streak of days the goal was met on the Cases page. Null means no goal, and a streak is then a run of days with at least one case closed.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "EnableNarrative",
                "When 1, the background job writes an AskJooby narrative note for each open Case in this workflow, about hourly, whenever the case facts have changed since the last one.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "GraphRegistryGuid",
                "The GraphRegistry whose network is shown on cases of this workflow, seeded by the case key. Required when EnableGraph is 1.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "EnableGraph",
                "1 when the case page shows the Network section for cases of this workflow.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "Description",
                "Optional free text the user enters to describe what this Case Workflow is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "FirstViewTargetInterval",
                "Unit of the first view target: n minutes, h hours, d days. Read with FirstViewTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "FirstViewTargetValue",
                "How many FirstViewTargetInterval units the first view target lasts. Null means no target.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "OwnershipTargetInterval",
                "Unit of the ownership target: n minutes, h hours, d days. Read with OwnershipTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "OwnershipTargetValue",
                "How many OwnershipTargetInterval units the ownership target lasts. Null means no target.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "ResolutionTargetInterval",
                "Unit of the resolution target: n minutes, h hours, d days. Read with ResolutionTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "ResolutionTargetValue",
                "How many ResolutionTargetInterval units the resolution target lasts. Null means no target.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskDeadlineLaneInterval",
                "Unit of the deadline near window: d days, m months of 30 days, y years of 365 days. Read with RiskDeadlineLaneValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskDeadlineLaneValue",
                "How many RiskDeadlineLaneInterval units the deadline near window lasts. Null uses the environment default CaseRiskDeadlineLaneDays.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskKeyHistoryHalfLifeInterval",
                "Unit of the key history half life: h hours, d days, m months of 30 days, y years of 365 days. Read with RiskKeyHistoryHalfLifeValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflow", "RiskKeyHistoryHalfLifeValue",
                "How many RiskKeyHistoryHalfLifeInterval units the key history half life lasts. Null uses the environment default CaseRiskKeyHistoryHalfLifeDays.");
        }

        private static void AlterCaseWorkflowAction(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowAction")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowAction", "Sql",
                "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.");
            SchemaComment.OnColumn(migration, "CaseWorkflowAction", "Description",
                "Optional free text the user enters to describe what this Case Workflow Action is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterCaseWorkflowActionVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowActionVersion")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowActionVersion", "Sql",
                "The value of Sql at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowActionVersion", "Description",
                "The Description the Case Workflow Action carried at the moment this superseded version was copied out of the live row in CaseWorkflowAction.");
        }

        private static void AlterCaseWorkflowDisplay(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowDisplay")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("TemplateDialectId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowDisplay", "Sql",
                "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDisplay", "Description",
                "Optional free text the user enters to describe what this Case Workflow Display is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDisplay", "TemplateDialectId",
                "Which template language Html is written in. 1 = version 1 markup, written before the current template language and read by the version 1 reader, which drops the tags and attributes the current language refuses and reads id as the field name where name is absent; such a row can be saved unchanged, and a change must be written in the current language. NULL = the current template language. The upgrade sets 1 on the rows whose Html the current language refuses.");
        }

        private static void AlterCaseWorkflowDisplayVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowDisplayVersion")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("TemplateDialectId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowDisplayVersion", "Sql",
                "The value of Sql at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDisplayVersion", "Description",
                "The Description the Case Workflow Display carried at the moment this superseded version was copied out of the live row in CaseWorkflowDisplay.");
            SchemaComment.OnColumn(migration, "CaseWorkflowDisplayVersion", "TemplateDialectId",
                "The value of TemplateDialectId at the time the version was recorded. 1 = version 1 markup read by the version 1 reader; NULL = the current template language.");
        }

        private static void AlterCaseWorkflowFilter(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowFilter")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowFilter", "Description",
                "Optional free text the user enters to describe what this Case Workflow Filter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterCaseWorkflowFilterVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowFilterVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowFilterVersion", "Description",
                "The Description the Case Workflow Filter carried at the moment this superseded version was copied out of the live row in CaseWorkflowFilter.");
        }

        private static void AlterCaseWorkflowForm(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowForm")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("TemplateDialectId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowForm", "Sql",
                "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.");
            SchemaComment.OnColumn(migration, "CaseWorkflowForm", "Description",
                "Optional free text the user enters to describe what this Case Workflow Form is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "CaseWorkflowForm", "TemplateDialectId",
                "Which template language Html is written in. 1 = version 1 markup, written before the current template language and read by the version 1 reader, which drops the tags and attributes the current language refuses and reads id as the field name where name is absent; such a row can be saved unchanged, and a change must be written in the current language. NULL = the current template language. The upgrade sets 1 on the rows whose Html the current language refuses.");
        }

        private static void AlterCaseWorkflowFormEntry(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowFormEntry")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Template").AsString().Nullable()
                .AddColumn("Rows").AsCustom("jsonb").Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowFormEntry", "Sql",
                "The SQL of the form as it was when the entry was completed, or null for an entry completed before forms were drawn from SQL.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormEntry", "Template",
                "The template text of the form as it was when the entry was completed, so the entry can be drawn exactly as it was completed.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormEntry", "Rows",
                "The rows the form's SQL returned for the case at the moment the entry was completed, as a JSON array of objects keyed by column name. The submitted values are in CaseWorkflowFormEntryValue.");
        }

        private static void AlterCaseWorkflowFormVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowFormVersion")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("TemplateDialectId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowFormVersion", "Sql",
                "The value of Sql at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormVersion", "Description",
                "The Description the Case Workflow Form carried at the moment this superseded version was copied out of the live row in CaseWorkflowForm.");
            SchemaComment.OnColumn(migration, "CaseWorkflowFormVersion", "TemplateDialectId",
                "The value of TemplateDialectId at the time the version was recorded. 1 = version 1 markup read by the version 1 reader; NULL = the current template language.");
        }

        private static void AlterCaseWorkflowMacro(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowMacro")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("SuccessMessage").AsString(300).Nullable()
                .AddColumn("FailureMessage").AsString(300).Nullable();

            SchemaComment.OnTable(migration, "CaseWorkflowMacro",
                "A macro a user may run against a case in this workflow, optionally calling an HTTP endpoint and sending a notification when it runs.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacro", "Javascript",
                "Not used by the platform. A macro runs in the server and holds no script.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacro", "SuccessMessage",
                "Optional message shown to the analyst as a notice on the case page when the macro has run, up to 300 characters. NULL or empty means the case page shows its standard notice.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacro", "FailureMessage",
                "Optional message shown to the analyst as a notice on the case page when the macro could not be run, up to 300 characters. NULL or empty means the case page shows its standard notice.");

            SchemaComment.OnColumn(migration, "CaseWorkflowMacro", "Sql",
                "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacro", "Description",
                "Optional free text the user enters to describe what this Case Workflow Macro is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterCaseWorkflowMacroVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowMacroVersion")
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("SuccessMessage").AsString(300).Nullable()
                .AddColumn("FailureMessage").AsString(300).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowMacroVersion", "Javascript",
                "Not used by the platform. A macro runs in the server and holds no script.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacroVersion", "SuccessMessage",
                "The value of SuccessMessage at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacroVersion", "FailureMessage",
                "The value of FailureMessage at the time the version was recorded.");

            SchemaComment.OnColumn(migration, "CaseWorkflowMacroVersion", "Sql",
                "The value of Sql at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowMacroVersion", "Description",
                "The Description the Case Workflow Macro carried at the moment this superseded version was copied out of the live row in CaseWorkflowMacro.");
        }

        private static void AlterCaseWorkflowStatus(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowStatus")
                .AddColumn("OutcomeId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("MaxDwellMinutes").AsInt32().Nullable()
                .AddColumn("EscalationTriggerId").AsInt16().Nullable()
                .AddColumn("EscalationThreshold").AsInt32().Nullable()
                .AddColumn("EscalationTargetCaseWorkflowStatusGuid").AsGuid().Nullable()
                .AddColumn("EscalationReleaseLock").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MaxDwellInterval").AsString().Nullable()
                .AddColumn("MaxDwellValue").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "OutcomeId",
                "What closing a case in this status says about the alert. 0 Not an outcome (the case is still in progress or the status says nothing about the alert), 1 Confirmed (the alert was real, a true positive), 2 Not confirmed (a false positive). Closed cases in a Confirmed or Not confirmed status are the outcomes the case risk likelihood is calibrated against; suspend-bypass closures are never counted.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "MaxDwellMinutes",
                "Calculated by the application from MaxDwellInterval and MaxDwellValue on every write; kept for queries. Service level: the most minutes a case may stay in this status before it counts as overdue there. Null means no target.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "EscalationTriggerId",
                "Escalation automation: what makes an open case in this status move on by itself. 1 Time in status reaches EscalationThreshold minutes, 2 Case is older than the workflow resolution target, 3 Case lane is at or more urgent than lane EscalationThreshold (1 Live money, 2 Mandatory, 3 Deadline near), 4 Case Priority is at or above EscalationThreshold, 5 The case diary deadline has passed. Null means no automatic escalation.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "EscalationThreshold",
                "Escalation automation: the minutes, lane or Priority that EscalationTriggerId compares against. Unused by triggers 2 and 5.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "EscalationTargetCaseWorkflowStatusGuid",
                "Escalation automation: the status of the same workflow the case moves to. Its priority must be stronger than this status (a lower Priority number), so that automatic escalation can never loop.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "EscalationReleaseLock",
                "Escalation automation: 1 releases the lock held on the case when it moves, so that another analyst may take it. 0 leaves the lock as it is.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "Sql",
                "Optional. A single SELECT run for a case, read only against the tenant's own rows, whose rows the layout and the notification and HTTP templates of this record are drawn from as rows. It may use the bound parameters @Id, the id of the case, and @CaseKeyValue. When it is empty the record keeps the earlier behaviour of drawing from the case's stored payload.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "Description",
                "Optional free text the user enters to describe what this Case Workflow Status is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "MaxDwellInterval",
                "Unit of the longest stay in the status: n minutes, h hours, d days. Read with MaxDwellValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatus", "MaxDwellValue",
                "How many MaxDwellInterval units the longest stay in the status lasts. Null means no target.");
        }

        private static void AlterCaseWorkflowStatusVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowStatusVersion")
                .AddColumn("OutcomeId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("MaxDwellMinutes").AsInt32().Nullable()
                .AddColumn("EscalationTriggerId").AsInt16().Nullable()
                .AddColumn("EscalationThreshold").AsInt32().Nullable()
                .AddColumn("EscalationTargetCaseWorkflowStatusGuid").AsGuid().Nullable()
                .AddColumn("EscalationReleaseLock").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Sql").AsString().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MaxDwellInterval").AsString().Nullable()
                .AddColumn("MaxDwellValue").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "OutcomeId",
                "Version history copy of CaseWorkflowStatus.OutcomeId. 0 Not an outcome, 1 Confirmed, 2 Not confirmed.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "MaxDwellMinutes",
                "Version history copy of CaseWorkflowStatus.MaxDwellMinutes.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "EscalationTriggerId",
                "Version history copy of CaseWorkflowStatus.EscalationTriggerId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "EscalationThreshold",
                "Version history copy of CaseWorkflowStatus.EscalationThreshold.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "EscalationTargetCaseWorkflowStatusGuid",
                "Version history copy of CaseWorkflowStatus.EscalationTargetCaseWorkflowStatusGuid.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "EscalationReleaseLock",
                "Version history copy of CaseWorkflowStatus.EscalationReleaseLock.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "Sql",
                "The value of Sql at the time the version was recorded.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "Description",
                "The Description the Case Workflow Status carried at the moment this superseded version was copied out of the live row in CaseWorkflowStatus.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "MaxDwellInterval",
                "Version history copy of CaseWorkflowStatus.MaxDwellInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowStatusVersion", "MaxDwellValue",
                "Version history copy of CaseWorkflowStatus.MaxDwellValue.");
        }

        private static void AlterCaseWorkflowVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowVersion")
                .AddColumn("ValueField").AsString().Nullable()
                .AddColumn("TypologySeverityId").AsInt16().NotNullable().WithDefaultValue(3)
                .AddColumn("FirstViewTargetMinutes").AsInt32().Nullable()
                .AddColumn("OwnershipTargetMinutes").AsInt32().Nullable()
                .AddColumn("ResolutionTargetMinutes").AsInt32().Nullable()
                .AddColumn("RiskKappa").AsDouble().Nullable()
                .AddColumn("RiskRho").AsDouble().Nullable()
                .AddColumn("RiskPriorStrength").AsDouble().Nullable()
                .AddColumn("RiskBaseRatePrior").AsDouble().Nullable()
                .AddColumn("RiskDeadlineLaneDays").AsInt32().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeDays").AsDouble().Nullable()
                .AddColumn("RiskImpactWeights").AsString(200).Nullable()
                .AddColumn("RiskMoneyBands").AsString(200).Nullable()
                .AddColumn("RiskQaSampleRate").AsDouble().Nullable()
                .AddColumn("DailyGoal").AsInt32().Nullable()
                .AddColumn("EnableNarrative").AsInt16().Nullable()
                .AddColumn("GraphRegistryGuid").AsGuid().Nullable()
                .AddColumn("EnableGraph").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("VisualisationRegistryGuid").AsGuid().Nullable()
                .AddColumn("FirstViewTargetInterval").AsString().Nullable()
                .AddColumn("FirstViewTargetValue").AsInt32().Nullable()
                .AddColumn("OwnershipTargetInterval").AsString().Nullable()
                .AddColumn("OwnershipTargetValue").AsInt32().Nullable()
                .AddColumn("ResolutionTargetInterval").AsString().Nullable()
                .AddColumn("ResolutionTargetValue").AsInt32().Nullable()
                .AddColumn("RiskDeadlineLaneInterval").AsString().Nullable()
                .AddColumn("RiskDeadlineLaneValue").AsInt32().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeInterval").AsString().Nullable()
                .AddColumn("RiskKeyHistoryHalfLifeValue").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "ValueField",
                "Version history copy of CaseWorkflow.ValueField.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "TypologySeverityId",
                "Version history copy of CaseWorkflow.TypologySeverityId. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "FirstViewTargetMinutes",
                "Version history copy of CaseWorkflow.FirstViewTargetMinutes.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "OwnershipTargetMinutes",
                "Version history copy of CaseWorkflow.OwnershipTargetMinutes.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "ResolutionTargetMinutes",
                "Version history copy of CaseWorkflow.ResolutionTargetMinutes.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskKappa",
                "Version history copy of CaseWorkflow.RiskKappa.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskRho",
                "Version history copy of CaseWorkflow.RiskRho.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskPriorStrength",
                "Version history copy of CaseWorkflow.RiskPriorStrength.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskBaseRatePrior",
                "Version history copy of CaseWorkflow.RiskBaseRatePrior.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskDeadlineLaneDays",
                "Version history copy of CaseWorkflow.RiskDeadlineLaneDays.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskKeyHistoryHalfLifeDays",
                "Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeDays.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskImpactWeights",
                "Version history copy of CaseWorkflow.RiskImpactWeights.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskMoneyBands",
                "Version history copy of CaseWorkflow.RiskMoneyBands.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskQaSampleRate",
                "Version history copy of CaseWorkflow.RiskQaSampleRate.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "DailyGoal",
                "Version history copy of CaseWorkflow.DailyGoal.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "EnableNarrative",
                "Version history copy of CaseWorkflow.EnableNarrative.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "GraphRegistryGuid",
                "Version history copy of CaseWorkflow.GraphRegistryGuid.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "EnableGraph",
                "Version history copy of CaseWorkflow.EnableGraph.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "Description",
                "The Description the Case Workflow carried at the moment this superseded version was copied out of the live row in CaseWorkflow.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "FirstViewTargetInterval",
                "Version history copy of CaseWorkflow.FirstViewTargetInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "FirstViewTargetValue",
                "Version history copy of CaseWorkflow.FirstViewTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "OwnershipTargetInterval",
                "Version history copy of CaseWorkflow.OwnershipTargetInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "OwnershipTargetValue",
                "Version history copy of CaseWorkflow.OwnershipTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "ResolutionTargetInterval",
                "Version history copy of CaseWorkflow.ResolutionTargetInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "ResolutionTargetValue",
                "Version history copy of CaseWorkflow.ResolutionTargetValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskDeadlineLaneInterval",
                "Version history copy of CaseWorkflow.RiskDeadlineLaneInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskDeadlineLaneValue",
                "Version history copy of CaseWorkflow.RiskDeadlineLaneValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskKeyHistoryHalfLifeInterval",
                "Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowVersion", "RiskKeyHistoryHalfLifeValue",
                "Version history copy of CaseWorkflow.RiskKeyHistoryHalfLifeValue.");
        }

        private static void AlterCaseWorkflowXPath(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowXPath")
                .AddColumn("RoleId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Segment").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("SourceKindId").AsInt16().Nullable()
                .AddColumn("SourceGuid").AsGuid().Nullable()
                .AddColumn("SourceMemberId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("CompositionKindId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Composition").AsCustom("jsonb").Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "XPath",
                "Deprecated: the free text JSON path the extraction used before SourceKindId and SourceGuid named the field. Migrated by name, never read; rows whose XPath matched no field were deactivated.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "Drill",
                "Deprecated: drill is no longer a flag. An extraction can be drilled exactly when its source field is flagged Archive Key.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "RoleId",
                "What kind of field this is to the Case Key Journal analytics and to network mapping. 0 Inferred from sampled values, 1 Measure (a number that is compared with its own history, such as an amount), 2 Category (a small set of values such as a channel), 3 Counterparty (the other party to a transaction), 4 Identifier (a key that links transactions, such as a device), 5 Time, 6 Geography. Anything other than 0 overrides the inference.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "Segment",
                "When 1 the field splits the tenant peer distributions of the Case Key Journal, so that a value is compared with peers in the same segment, such as the customer tier. Null or 0 compares with all peers of the workflow.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "SourceKindId",
                "The kind of model entity the extraction reads, by the EntityApprovalKind numbering: 1 the model (entry key or a model fact), 4 dictionary, 6 request XPath, 7 inline script property, 8 inline function, 10 sanction, 11 abstraction rule, 12 abstraction calculation, 13 TTL counter, 14 HTTP adaptation, 15 exhaustive adaptation, 16 activation rule, 17 tag, 20 graph member, 21 IP intelligence member, 100 threshold breach. With SourceGuid it replaces the free text XPath: the JSON path, the archive key and the data type all derive from the entity.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "SourceGuid",
                "The Guid of the model entity the extraction reads (the model Guid for the entry key). The extraction is drillable exactly when that entity is flagged Archive Key.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "SourceMemberId",
                "Which value of the source is read. 0 the value itself; for an activation rule 1 visible, 2 forced, 3 shadow; for an HTTP adaptation 4 error, 5 label; for the model itself 10 model name, 11 response elevation value, 12 response elevation name, 13 response elevation outcome, 14 prevailing activation rule, 15 activation rule count, 18 reference date, 19 created date.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "CompositionKindId",
                "How the extraction composes its value. 0 a single source field named by SourceGuid and SourceMemberId, 1 the first of the inputs that is present, 2 the present inputs joined as text, 3 a calculation of one input through steps, 4 the label of the first case whose condition holds, 5 the number of inputs present, 6 a list of the inputs present. A composed extraction is never drillable.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "Composition",
                "The composition of a composed extraction as JSON with the keys inputs, steps, cases, otherwise and separator, naming fields by their catalogue id such as Payload.AccountId. NULL for a single source field.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPath", "Description",
                "Optional free text the user enters to describe what this Case Workflow X Path is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterCaseWorkflowXPathVersion(Migration migration)
        {
            migration.Alter.Table("CaseWorkflowXPathVersion")
                .AddColumn("RoleId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Segment").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("SourceKindId").AsInt16().Nullable()
                .AddColumn("SourceGuid").AsGuid().Nullable()
                .AddColumn("SourceMemberId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("CompositionKindId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("Composition").AsCustom("jsonb").Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "RoleId",
                "Version history copy of CaseWorkflowXPath.RoleId.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "Segment",
                "Version history copy of CaseWorkflowXPath.Segment.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "SourceKindId",
                "The SourceKindId of the earlier version.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "SourceGuid",
                "The SourceGuid of the earlier version.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "SourceMemberId",
                "The SourceMemberId of the earlier version.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "CompositionKindId",
                "The CompositionKindId of the earlier version.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "Composition",
                "The Composition of the earlier version.");
            SchemaComment.OnColumn(migration, "CaseWorkflowXPathVersion", "Description",
                "The Description the Case Workflow X Path carried at the moment this superseded version was copied out of the live row in CaseWorkflowXPath.");
        }
    }
}