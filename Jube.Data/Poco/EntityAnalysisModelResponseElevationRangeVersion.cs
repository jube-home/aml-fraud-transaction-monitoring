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
        "The earlier state of an EntityAnalysisModelResponseElevationRange recorded each time it is updated or deleted; the live row is in EntityAnalysisModelResponseElevationRange.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelResponseElevationRangeVersion")]
    [TableIndex("IX_EntityAnalysisModelResponseElevationRangeVersion_EntityAnaly",
        ["EntityAnalysisModelResponseElevationRangeId"])]
    public class EntityAnalysisModelResponseElevationRangeVersion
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
        [ColumnComment("The row this earlier state belongs to, matching EntityAnalysisModelResponseElevationRange.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelResponseElevationRangeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model the range is registered against, matching EntityAnalysisModel.Id.")]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The lowest response elevation level, inclusive, that falls in this range. The receiving system expects an integer.")]
        [Key(4)]
        public int? Minimum { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The highest response elevation level, inclusive, that falls in this range; equal to Minimum for a single level.")]
        [Key(5)]
        public int? Maximum { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1 the outcome of reaching this range is a decline. A decline never holds, so Decline and Hold are never both 1.")]
        [Key(6)]
        public byte? Decline { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1 the outcome of reaching this range is that the payment is held for review. Never 1 together with Decline.")]
        [Key(7)]
        public byte? Hold { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public byte? Locked { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(9)]
        public byte? Active { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Free text served in the response when this range is reached, for example the message to show the customer.")]
        [Key(10)]
        public string Content { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("A URL to redirect the user or advertising exchange to when this range is reached.")]
        [Key(11)]
        public string Redirect { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The fore colour, as hex, sent to the Activation Watcher and in the response when this range is reached.")]
        [Key(12)]
        public string ForeColor { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The back colour, as hex, sent to the Activation Watcher and in the response when this range is reached.")]
        [Key(13)]
        public string BackColor { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("When 1 a web hook is called asynchronously when this range is reached.")]
        [Key(14)]
        public byte? EnableHttpEndpoint { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The web hook address called when the response elevation falls in the range.")]
        [Key(15)]
        public string HttpEndpoint { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The HTTP method of the web hook: 1 POST, 2 GET.")]
        [Key(16)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("When 1 a notification is sent asynchronously when this range is reached.")]
        [Key(17)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The notification channel: 1 Email, 2 SMS.")]
        [Key(18)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The email address or phone number the notification is sent to.")]
        [Key(19)]
        public string NotificationDestination { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The subject of the notification, which may carry tokens replaced from the transaction.")]
        [Key(20)]
        public string NotificationSubject { get; set; }

        [Column(Order = 23)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The body of the notification, which may carry tokens replaced from the transaction.")]
        [Key(21)]
        public string NotificationBody { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(22)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("text")]
        [Nullable]
        [Key(23)]
        public string CreatedUser { get; set; }

        [Column(Order = 28)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(24)]
        public byte? Deleted { get; set; }

        [Column(Order = 29)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(25)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 30)]
        [ColumnType("text")]
        [Nullable]
        [Key(26)]
        public string DeletedUser { get; set; }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [Nullable]
        [Key(27)]
        public int? Version { get; set; }

        [Column(Order = 32)]
        [ColumnType("integer")]
        [Nullable]
        [Key(28)]
        public int? InheritedId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(29)]
        public Guid Guid { get; set; }

        [Column(Order = 26)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(30)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 27)]
        [ColumnType("text")]
        [Nullable]
        [Key(31)]
        public string UpdatedUser { get; set; }

        [Column(Order = 33)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(32)]
        public int? ImportId { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.")]
        [Key(33)]
        public string HttpEndpointHeaderName { get; set; }

        [Column(Order = 35)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.")]
        [Key(34)]
        public string HttpEndpointCredentialVariable { get; set; }

        [Column(Order = 36)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "The Description the Response Elevation Range carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelResponseElevationRange.")]
        [Key(35)]
        public string Description { get; set; }

        [Column(Order = 37)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.")]
        [Key(36)]
        public int? HoldPeriodHours { get; set; }

        [Column(Order = 38)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the hold period: h hours, d days. Read with HoldPeriodValue.")]
        [Key(37)]
        public string HoldPeriodInterval { get; set; }

        [Column(Order = 39)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.")]
        [Key(38)]
        public int? HoldPeriodValue { get; set; }
    }
}