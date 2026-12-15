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
        "The earlier state of an EntityAnalysisModelReleaseHook recorded each time it is changed; the live row is in EntityAnalysisModelReleaseHook.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelReleaseHookVersion")]
    [TableIndex("IX_EntityAnalysisModelReleaseHookVersion_ParentId", ["EntityAnalysisModelReleaseHookId"])]
    public class EntityAnalysisModelReleaseHookVersion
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
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The row this earlier state belongs to, matching EntityAnalysisModelReleaseHook.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelReleaseHookId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model the release hook belongs to, matching EntityAnalysisModel.Id.")]
        [Key(3)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(5)]
        public byte? Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? Locked { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of a payload field of the held transaction. The hook handles a transaction when the field equals SourceValue, ignoring case; when blank the hook handles every transaction no more specific hook handles.")]
        [Key(7)]
        public string SourceField { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The value the payload field named by SourceField must equal for the hook to handle the transaction.")]
        [Key(8)]
        public string SourceValue { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The URL called to release the payment. The scheme, host and port are written out literally; tokens such as [@Payload.PaymentId@], [@Hold.Name@], [@Hold.Elevation@] and [@Hold.EntryGuid@] are allowed only in the path and query. A response of exactly 200 means released.")]
        [Key(9)]
        public string ReleaseUrl { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional URL called to refuse the payment, with the same rules as ReleaseUrl. When blank a refusal is recorded without calling anything.")]
        [Key(10)]
        public string RefuseUrl { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The HTTP method used for the call: 1 POST, 2 GET.")]
        [Key(11)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the request header that carries the credential. Set together with CredentialVariable.")]
        [Key(12)]
        public string HeaderName { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HeaderName. The credential itself is never stored in the database.")]
        [Key(13)]
        public string CredentialVariable { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional body template for a POST, in which the tokens of the URL and [@Decision.Action@], [@Decision.Reason@] and [@Decision.User@] may be used; each value is escaped for JSON. When blank a fixed JSON body is sent.")]
        [Key(14)]
        public string Body { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string CreatedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string UpdatedUser { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(19)]
        public byte? Deleted { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(20)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [Key(21)]
        public string DeletedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? Version { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? InheritedId { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(24)]
        public int? ImportId { get; set; }

        [Column(Order = 26)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this release hook is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(25)]
        public string Description { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when a message is sent after a payment this hook handles is released or refused.")]
        [Key(26)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The channel of that message: 1 Email, 2 SMS.")]
        [Key(27)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Where the message is sent: addresses or a telephone number, each of which may be a token such as [@Payload.Email@] that resolves to exactly one.")]
        [Key(28)]
        public string NotificationDestination { get; set; }

        [Column(Order = 30)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Subject of the email sent after a release.")]
        [Key(29)]
        public string ReleaseNotificationSubject { get; set; }

        [Column(Order = 31)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Body of the message sent after a release; blank to send nothing on release. The tokens [@Payload.FieldName@], [@Hold.Name@], [@Hold.Elevation@], [@Hold.EntryGuid@] and [@Decision.Action@] may be used.")]
        [Key(30)]
        public string ReleaseNotificationBody { get; set; }

        [Column(Order = 32)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Subject of the email sent after a refusal.")]
        [Key(31)]
        public string RefuseNotificationSubject { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Body of the message sent after a refusal; blank to send nothing on refusal. The same tokens as the release body may be used.")]
        [Key(32)]
        public string RefuseNotificationBody { get; set; }
    }
}