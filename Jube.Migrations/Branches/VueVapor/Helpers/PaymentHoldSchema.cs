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

    public static class PaymentHoldSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateEntityAnalysisModelHoldDecision(migration);
            CreateEntityAnalysisModelHoldDecisionVersion(migration);
            CreateEntityAnalysisModelReleaseHook(migration);
            CreateEntityAnalysisModelReleaseHookVersion(migration);
            CreateEntityAnalysisModelResponseElevationRange(migration);
            CreateEntityAnalysisModelResponseElevationRangeVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_EntityAnalysisModelHoldDecision_EntityAnalysisModelId")
                .FromTable("EntityAnalysisModelHoldDecision").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_EntityAnalysisModelReleaseHook_EntityAnalysisModelId")
                .FromTable("EntityAnalysisModelReleaseHook").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_EntityAnalysisModelReleaseHook_ImportId")
                .FromTable("EntityAnalysisModelReleaseHook").ForeignColumn("ImportId")
                .ToTable("Import").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode")
                .FromTable("EntityAnalysisModelResponseElevationRange").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");
        }

        private static void CreateEntityAnalysisModelHoldDecision(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelHoldDecision")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("EntityAnalysisModelInstanceEntryGuid").AsGuid().Nullable()
                .WithColumn("EntryKeyValue").AsString().Nullable()
                .WithColumn("ActionId").AsInt16().Nullable()
                .WithColumn("Reason").AsString(1000).Nullable()
                .WithColumn("RangeName").AsString().Nullable()
                .WithColumn("Elevation").AsInt32().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelHoldDecision_ModelId_Deleted")
                .OnTable("EntityAnalysisModelHoldDecision")
                .OnColumn("EntityAnalysisModelId").Ascending().OnColumn("Deleted").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_EntityAnalysisModelHoldDecision_Open" ON "EntityAnalysisModelHoldDecision" ("EntityAnalysisModelInstanceEntryGuid") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "EntityAnalysisModelHoldDecision",
                "A request to release or refuse a held payment outside a case. It moves nothing on its own: it is approved in EntityApproval and the approval calls the release hook of the model. Whether it was applied is read from the Hold block of the archived transaction, whose decision carries the id of the request.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "EntityAnalysisModelId",
                "The model of the held transaction, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "EntityAnalysisModelInstanceEntryGuid",
                "The held transaction the request is about, matching Archive.EntityAnalysisModelInstanceEntryGuid.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "EntryKeyValue",
                "The entry key value of the held transaction when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "ActionId",
                "What is asked for: 1 Release, 2 Refuse.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "Reason",
                "Why the maker asks for the payment to be released or refused; recorded with the decision when it is applied.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "RangeName",
                "Name of the response elevation range that held the transaction, as it stood when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "Elevation",
                "The response elevation of the transaction when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "CreatedUser",
                "The maker of the request.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "Deleted",
                "1 once the request is retracted.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecision", "Version",
                "The version approvals are recorded against; a resubmission raises it.");
        }

        private static void CreateEntityAnalysisModelHoldDecisionVersion(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelHoldDecisionVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("EntityAnalysisModelHoldDecisionId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("EntityAnalysisModelInstanceEntryGuid").AsGuid().Nullable()
                .WithColumn("EntryKeyValue").AsString().Nullable()
                .WithColumn("ActionId").AsInt16().Nullable()
                .WithColumn("Reason").AsString(1000).Nullable()
                .WithColumn("RangeName").AsString().Nullable()
                .WithColumn("Elevation").AsInt32().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelHoldDecisionVersion_ParentId")
                .OnTable("EntityAnalysisModelHoldDecisionVersion")
                .OnColumn("EntityAnalysisModelHoldDecisionId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelHoldDecisionVersion",
                "The earlier state of an EntityAnalysisModelHoldDecision recorded each time it is resubmitted or retracted; the live row is in EntityAnalysisModelHoldDecision.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion",
                "EntityAnalysisModelHoldDecisionId",
                "The row this earlier state belongs to, matching EntityAnalysisModelHoldDecision.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "EntityAnalysisModelId",
                "The model of the held transaction, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion",
                "EntityAnalysisModelInstanceEntryGuid",
                "The held transaction the request is about, matching Archive.EntityAnalysisModelInstanceEntryGuid.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "EntryKeyValue",
                "The entry key value of the held transaction when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "ActionId",
                "What is asked for: 1 Release, 2 Refuse.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "Reason",
                "Why the maker asks for the payment to be released or refused; recorded with the decision when it is applied.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "RangeName",
                "Name of the response elevation range that held the transaction, as it stood when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "Elevation",
                "The response elevation of the transaction when the request was made.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "CreatedUser",
                "The maker of the request.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "Deleted",
                "1 once the request is retracted.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHoldDecisionVersion", "Version",
                "The version approvals are recorded against; a resubmission raises it.");
        }

        private static void CreateEntityAnalysisModelReleaseHook(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelReleaseHook")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("SourceField").AsString().Nullable()
                .WithColumn("SourceValue").AsString().Nullable()
                .WithColumn("ReleaseUrl").AsString().Nullable()
                .WithColumn("RefuseUrl").AsString().Nullable()
                .WithColumn("HttpEndpointTypeId").AsInt16().Nullable()
                .WithColumn("HeaderName").AsString().Nullable()
                .WithColumn("CredentialVariable").AsString().Nullable()
                .WithColumn("Body").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("EnableNotification").AsInt16().Nullable()
                .WithColumn("NotificationTypeId").AsInt16().Nullable()
                .WithColumn("NotificationDestination").AsString().Nullable()
                .WithColumn("ReleaseNotificationSubject").AsString().Nullable()
                .WithColumn("ReleaseNotificationBody").AsString().Nullable()
                .WithColumn("RefuseNotificationSubject").AsString().Nullable()
                .WithColumn("RefuseNotificationBody").AsString().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelReleaseHook_EntityAnalysisModelId_Deleted")
                .OnTable("EntityAnalysisModelReleaseHook")
                .OnColumn("EntityAnalysisModelId").Ascending().OnColumn("Deleted").Ascending();

            migration.Create.Index("IX_EntityAnalysisModelReleaseHook_Guid").OnTable("EntityAnalysisModelReleaseHook")
                .OnColumn("Guid").Ascending();

            migration.Create.Index("IX_EntityAnalysisModelReleaseHook_ImportId")
                .OnTable("EntityAnalysisModelReleaseHook").OnColumn("ImportId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelReleaseHook",
                "The web hook called to release, or refuse, a payment held on a transaction of the model, whether the decision is made on a case or on the held payments of the model. Which hook handles a held transaction is chosen by the SourceField and SourceValue of the hook against the payload of the transaction. A change takes effect only once approved. The credential is never stored: CredentialVariable names an environment variable.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "EntityAnalysisModelId",
                "The model the release hook belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "SourceField",
                "Optional name of a payload field of the held transaction. The hook handles a transaction when the field equals SourceValue, ignoring case; when blank the hook handles every transaction no more specific hook handles.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "SourceValue",
                "The value the payload field named by SourceField must equal for the hook to handle the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "ReleaseUrl",
                "The URL called to release the payment. The scheme, host and port are written out literally; tokens such as [@Payload.PaymentId@], [@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and query. A response of exactly 200 means released.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "RefuseUrl",
                "Optional URL called to refuse the payment, with the same rules as ReleaseUrl. When blank a refusal is recorded without calling anything.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "HttpEndpointTypeId",
                "The HTTP method used for the call: 1 POST, 2 GET.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "HeaderName",
                "Optional name of the request header that carries the credential. Set together with CredentialVariable.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "CredentialVariable",
                "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HeaderName. The credential itself is never stored in the database.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "Body",
                "Optional body template for a POST, in which the tokens of the URL and [@Decision.Action@], [@Decision.Reason@] and [@Decision.User@] may be used; each value is escaped for JSON. When blank a fixed JSON body is sent.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "Description",
                "Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "EnableNotification",
                "1 when a message is sent after a payment this hook handles is released or refused.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "NotificationTypeId",
                "The channel of that message: 1 Email, 2 SMS.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "NotificationDestination",
                "Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "ReleaseNotificationSubject",
                "Subject of the email sent after a release.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "ReleaseNotificationBody",
                "Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "RefuseNotificationSubject",
                "Subject of the email sent after a refusal.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHook", "RefuseNotificationBody",
                "Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.");
        }

        private static void CreateEntityAnalysisModelReleaseHookVersion(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelReleaseHookVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("EntityAnalysisModelReleaseHookId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("SourceField").AsString().Nullable()
                .WithColumn("SourceValue").AsString().Nullable()
                .WithColumn("ReleaseUrl").AsString().Nullable()
                .WithColumn("RefuseUrl").AsString().Nullable()
                .WithColumn("HttpEndpointTypeId").AsInt16().Nullable()
                .WithColumn("HeaderName").AsString().Nullable()
                .WithColumn("CredentialVariable").AsString().Nullable()
                .WithColumn("Body").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("EnableNotification").AsInt16().Nullable()
                .WithColumn("NotificationTypeId").AsInt16().Nullable()
                .WithColumn("NotificationDestination").AsString().Nullable()
                .WithColumn("ReleaseNotificationSubject").AsString().Nullable()
                .WithColumn("ReleaseNotificationBody").AsString().Nullable()
                .WithColumn("RefuseNotificationSubject").AsString().Nullable()
                .WithColumn("RefuseNotificationBody").AsString().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelReleaseHookVersion_ParentId")
                .OnTable("EntityAnalysisModelReleaseHookVersion")
                .OnColumn("EntityAnalysisModelReleaseHookId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelReleaseHookVersion",
                "The earlier state of an EntityAnalysisModelReleaseHook recorded each time it is changed; the live row is in EntityAnalysisModelReleaseHook.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion",
                "EntityAnalysisModelReleaseHookId",
                "The row this earlier state belongs to, matching EntityAnalysisModelReleaseHook.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "EntityAnalysisModelId",
                "The model the release hook belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "SourceField",
                "Optional name of a payload field of the held transaction. The hook handles a transaction when the field equals SourceValue, ignoring case; when blank the hook handles every transaction no more specific hook handles.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "SourceValue",
                "The value the payload field named by SourceField must equal for the hook to handle the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "ReleaseUrl",
                "The URL called to release the payment. The scheme, host and port are written out literally; tokens such as [@Payload.PaymentId@], [@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and query. A response of exactly 200 means released.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "RefuseUrl",
                "Optional URL called to refuse the payment, with the same rules as ReleaseUrl. When blank a refusal is recorded without calling anything.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "HttpEndpointTypeId",
                "The HTTP method used for the call: 1 POST, 2 GET.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "HeaderName",
                "Optional name of the request header that carries the credential. Set together with CredentialVariable.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "CredentialVariable",
                "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HeaderName. The credential itself is never stored in the database.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "Body",
                "Optional body template for a POST, in which the tokens of the URL and [@Decision.Action@], [@Decision.Reason@] and [@Decision.User@] may be used; each value is escaped for JSON. When blank a fixed JSON body is sent.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "Description",
                "Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "EnableNotification",
                "1 when a message is sent after a payment this hook handles is released or refused.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "NotificationTypeId",
                "The channel of that message: 1 Email, 2 SMS.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "NotificationDestination",
                "Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "ReleaseNotificationSubject",
                "Subject of the email sent after a release.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "ReleaseNotificationBody",
                "Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "RefuseNotificationSubject",
                "Subject of the email sent after a refusal.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReleaseHookVersion", "RefuseNotificationBody",
                "Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.");
        }

        private static void CreateEntityAnalysisModelResponseElevationRange(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelResponseElevationRange")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Minimum").AsInt32().Nullable()
                .WithColumn("Maximum").AsInt32().Nullable()
                .WithColumn("Decline").AsInt16().Nullable()
                .WithColumn("Hold").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Content").AsString().Nullable()
                .WithColumn("Redirect").AsString().Nullable()
                .WithColumn("ForeColor").AsString().Nullable()
                .WithColumn("BackColor").AsString().Nullable()
                .WithColumn("EnableHttpEndpoint").AsInt16().Nullable()
                .WithColumn("HttpEndpoint").AsString().Nullable()
                .WithColumn("HttpEndpointTypeId").AsInt16().Nullable()
                .WithColumn("EnableNotification").AsInt16().Nullable()
                .WithColumn("NotificationTypeId").AsInt16().Nullable()
                .WithColumn("NotificationDestination").AsString().Nullable()
                .WithColumn("NotificationSubject").AsString().Nullable()
                .WithColumn("NotificationBody").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("HttpEndpointHeaderName").AsString().Nullable()
                .WithColumn("HttpEndpointCredentialVariable").AsString().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("HoldPeriodHours").AsInt32().Nullable()
                .WithColumn("HoldPeriodInterval").AsString().Nullable()
                .WithColumn("HoldPeriodValue").AsInt32().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode")
                .OnTable("EntityAnalysisModelResponseElevationRange")
                .OnColumn("EntityAnalysisModelId").Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelResponseElevationRange",
                "A band of response elevation levels defined under a model. An activation rule may only elevate the response to a level that falls inside an active range of its model, and the highest level reached by a transaction resolves to exactly one range, which says whether the outcome is a decline or a hold and carries the asynchronous web hook and notification fired for it. Ranges of one model must not overlap. A single level is a range whose Minimum and Maximum are equal.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "EntityAnalysisModelId",
                "The model the range is registered against, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Minimum",
                "The lowest response elevation level, inclusive, that falls in this range. The receiving system expects an integer.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Maximum",
                "The highest response elevation level, inclusive, that falls in this range; equal to Minimum for a single level.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Decline",
                "When 1 the outcome of reaching this range is a decline. A decline never holds, so Decline and Hold are never both 1.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Hold",
                "When 1 the outcome of reaching this range is that the payment is held for review. Never 1 together with Decline.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Content",
                "Free text served in the response when this range is reached, for example the message to show the customer.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Redirect",
                "A URL to redirect the user or advertising exchange to when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "ForeColor",
                "The fore colour, as hex, sent to the Activation Watcher and in the response when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "BackColor",
                "The back colour, as hex, sent to the Activation Watcher and in the response when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "EnableHttpEndpoint",
                "When 1 a web hook is called asynchronously when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HttpEndpoint",
                "The web hook address called when the response elevation falls in the range.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HttpEndpointTypeId",
                "The HTTP method of the web hook: 1 POST, 2 GET.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "EnableNotification",
                "When 1 a notification is sent asynchronously when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "NotificationTypeId",
                "The notification channel: 1 Email, 2 SMS.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "NotificationDestination",
                "The email address or phone number the notification is sent to.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "NotificationSubject",
                "The subject of the notification, which may carry tokens replaced from the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "NotificationBody",
                "The body of the notification, which may carry tokens replaced from the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HttpEndpointHeaderName",
                "Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange",
                "HttpEndpointCredentialVariable",
                "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "Description",
                "Optional free text the user enters to describe what this Response Elevation Range is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HoldPeriodHours",
                "Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HoldPeriodInterval",
                "Unit of the hold period: h hours, d days. Read with HoldPeriodValue.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRange", "HoldPeriodValue",
                "How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.");
        }

        private static void CreateEntityAnalysisModelResponseElevationRangeVersion(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelResponseElevationRangeVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("EntityAnalysisModelResponseElevationRangeId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Minimum").AsInt32().Nullable()
                .WithColumn("Maximum").AsInt32().Nullable()
                .WithColumn("Decline").AsInt16().Nullable()
                .WithColumn("Hold").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Content").AsString().Nullable()
                .WithColumn("Redirect").AsString().Nullable()
                .WithColumn("ForeColor").AsString().Nullable()
                .WithColumn("BackColor").AsString().Nullable()
                .WithColumn("EnableHttpEndpoint").AsInt16().Nullable()
                .WithColumn("HttpEndpoint").AsString().Nullable()
                .WithColumn("HttpEndpointTypeId").AsInt16().Nullable()
                .WithColumn("EnableNotification").AsInt16().Nullable()
                .WithColumn("NotificationTypeId").AsInt16().Nullable()
                .WithColumn("NotificationDestination").AsString().Nullable()
                .WithColumn("NotificationSubject").AsString().Nullable()
                .WithColumn("NotificationBody").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("HttpEndpointHeaderName").AsString().Nullable()
                .WithColumn("HttpEndpointCredentialVariable").AsString().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("HoldPeriodHours").AsInt32().Nullable()
                .WithColumn("HoldPeriodInterval").AsString().Nullable()
                .WithColumn("HoldPeriodValue").AsInt32().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelResponseElevationRangeVersion_EntityAnaly")
                .OnTable("EntityAnalysisModelResponseElevationRangeVersion")
                .OnColumn("EntityAnalysisModelResponseElevationRangeId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "The earlier state of an EntityAnalysisModelResponseElevationRange recorded each time it is updated or deleted; the live row is in EntityAnalysisModelResponseElevationRange.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "EntityAnalysisModelResponseElevationRangeId",
                "The row this earlier state belongs to, matching EntityAnalysisModelResponseElevationRange.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "EntityAnalysisModelId", "The model the range is registered against, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Minimum",
                "The lowest response elevation level, inclusive, that falls in this range. The receiving system expects an integer.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Maximum",
                "The highest response elevation level, inclusive, that falls in this range; equal to Minimum for a single level.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Decline",
                "When 1 the outcome of reaching this range is a decline. A decline never holds, so Decline and Hold are never both 1.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Hold",
                "When 1 the outcome of reaching this range is that the payment is held for review. Never 1 together with Decline.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Content",
                "Free text served in the response when this range is reached, for example the message to show the customer.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Redirect",
                "A URL to redirect the user or advertising exchange to when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "ForeColor",
                "The fore colour, as hex, sent to the Activation Watcher and in the response when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "BackColor",
                "The back colour, as hex, sent to the Activation Watcher and in the response when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "EnableHttpEndpoint",
                "When 1 a web hook is called asynchronously when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "HttpEndpoint",
                "The web hook address called when the response elevation falls in the range.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "HttpEndpointTypeId",
                "The HTTP method of the web hook: 1 POST, 2 GET.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "EnableNotification",
                "When 1 a notification is sent asynchronously when this range is reached.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "NotificationTypeId",
                "The notification channel: 1 Email, 2 SMS.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "NotificationDestination", "The email address or phone number the notification is sent to.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "NotificationSubject",
                "The subject of the notification, which may carry tokens replaced from the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "NotificationBody",
                "The body of the notification, which may carry tokens replaced from the transaction.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "HttpEndpointHeaderName",
                "Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion",
                "HttpEndpointCredentialVariable",
                "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "Description",
                "The Description the Response Elevation Range carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelResponseElevationRange.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "HoldPeriodHours",
                "Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "HoldPeriodInterval",
                "Unit of the hold period: h hours, d days. Read with HoldPeriodValue.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelResponseElevationRangeVersion", "HoldPeriodValue",
                "How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.");
        }
    }
}