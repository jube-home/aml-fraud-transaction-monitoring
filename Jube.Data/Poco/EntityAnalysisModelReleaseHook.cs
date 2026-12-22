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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The web hook called to release, or refuse, a payment held on a transaction of the model, whether the decision is made on a case or on the held payments of the model. Which hook handles a held transaction is chosen by the SourceField and SourceValue of the hook against the payload of the transaction. A change takes effect only once approved. The credential is never stored: CredentialVariable names an environment variable.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelReleaseHook")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelReleaseHook_EntityAnalysisModelId", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelReleaseHook_ImportId", ["ImportId"], "Import", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelReleaseHook_EntityAnalysisModelId_Deleted",
        ["EntityAnalysisModelId", "Deleted"])]
    [TableIndex("IX_EntityAnalysisModelReleaseHook_Guid", ["Guid"])]
    [TableIndex("IX_EntityAnalysisModelReleaseHook_ImportId", ["ImportId"])]
    public class EntityAnalysisModelReleaseHook
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model the release hook belongs to, matching EntityAnalysisModel.Id.")]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(4)]
        public byte? Active { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(5)]
        public byte? Locked { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of a payload field of the held transaction. The hook handles a transaction when the field equals SourceValue, ignoring case; when blank the hook handles every transaction no more specific hook handles.")]
        [Key(6)]
        public string SourceField { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The value the payload field named by SourceField must equal for the hook to handle the transaction.")]
        [Key(7)]
        public string SourceValue { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The URL called to release the payment. The scheme, host and port are written out literally; tokens such as [@Payload.PaymentId@], [@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and query. A response of exactly 200 means released.")]
        [Key(8)]
        public string ReleaseUrl { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional URL called to refuse the payment, with the same rules as ReleaseUrl. When blank a refusal is recorded without calling anything.")]
        [Key(9)]
        public string RefuseUrl { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The HTTP method used for the call: 1 POST, 2 GET.")]
        [Key(10)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the request header that carries the credential. Set together with CredentialVariable.")]
        [Key(11)]
        public string HeaderName { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HeaderName. The credential itself is never stored in the database.")]
        [Key(12)]
        public string CredentialVariable { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional body template for a POST, in which the tokens of the URL and [@Decision.Action@], [@Decision.Reason@] and [@Decision.User@] may be used; each value is escaped for JSON. When blank a fixed JSON body is sent.")]
        [Key(13)]
        public string Body { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [Key(15)]
        public string CreatedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(16)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string UpdatedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(18)]
        public byte? Deleted { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string DeletedUser { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? Version { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? InheritedId { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(23)]
        public int? ImportId { get; set; }

        [Column(Order = 25)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(24)]
        public string Description { get; set; }

        [Column(Order = 26)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when a message is sent after a payment this hook handles is released or refused.")]
        [Key(26)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The channel of that message: 1 Email, 2 SMS.")]
        [Key(27)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 28)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.")]
        [Key(28)]
        public string NotificationDestination { get; set; }

        [Column(Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Subject of the email sent after a release.")]
        [Key(29)]
        public string ReleaseNotificationSubject { get; set; }

        [Column(Order = 30)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.")]
        [Key(30)]
        public string ReleaseNotificationBody { get; set; }

        [Column(Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Subject of the email sent after a refusal.")]
        [Key(31)]
        public string RefuseNotificationSubject { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.")]
        [Key(32)]
        public string RefuseNotificationBody { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(25)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}