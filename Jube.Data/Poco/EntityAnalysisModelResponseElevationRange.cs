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
        "A band of response elevation levels defined under a model. An activation rule may only elevate the response to a level that falls inside an active range of its model, and the highest level reached by a transaction resolves to exactly one range, which says whether the outcome is a decline or a hold and carries the asynchronous web hook and notification fired for it. Ranges of one model must not overlap. A single level is a range whose Minimum and Maximum are equal.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelResponseElevationRange")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelResponseElevationRange_EntityAnalysisMode",
        ["EntityAnalysisModelId", "Deleted"])]
    public class EntityAnalysisModelResponseElevationRange
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The model the range is registered against, matching EntityAnalysisModel.Id.")]
        [Key(1)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The lowest response elevation level, inclusive, that falls in this range. The receiving system expects an integer.")]
        [Key(3)]
        public int? Minimum { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The highest response elevation level, inclusive, that falls in this range; equal to Minimum for a single level.")]
        [Key(4)]
        public int? Maximum { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1 the outcome of reaching this range is a decline. A decline never holds, so Decline and Hold are never both 1.")]
        [Key(5)]
        public byte? Decline { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "When 1 the outcome of reaching this range is that the payment is held for review. Never 1 together with Decline.")]
        [Key(6)]
        public byte? Hold { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public byte? Locked { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(8)]
        public byte? Active { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Free text served in the response when this range is reached, for example the message to show the customer.")]
        [Key(9)]
        public string Content { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("A URL to redirect the user or advertising exchange to when this range is reached.")]
        [Key(10)]
        public string Redirect { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The fore colour, as hex, sent to the Activation Watcher and in the response when this range is reached.")]
        [Key(11)]
        public string ForeColor { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The back colour, as hex, sent to the Activation Watcher and in the response when this range is reached.")]
        [Key(12)]
        public string BackColor { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("When 1 a web hook is called asynchronously when this range is reached.")]
        [Key(13)]
        public byte? EnableHttpEndpoint { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The web hook address called when the response elevation falls in the range.")]
        [Key(14)]
        public string HttpEndpoint { get; set; }

        [Column(Order = 17)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The HTTP method of the web hook: 1 POST, 2 GET.")]
        [Key(15)]
        public byte? HttpEndpointTypeId { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("When 1 a notification is sent asynchronously when this range is reached.")]
        [Key(16)]
        public byte? EnableNotification { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The notification channel: 1 Email, 2 SMS.")]
        [Key(17)]
        public byte? NotificationTypeId { get; set; }

        [Column(Order = 20)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The email address or phone number the notification is sent to.")]
        [Key(18)]
        public string NotificationDestination { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The subject of the notification, which may carry tokens replaced from the transaction.")]
        [Key(19)]
        public string NotificationSubject { get; set; }

        [Column(Order = 22)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The body of the notification, which may carry tokens replaced from the transaction.")]
        [Key(20)]
        public string NotificationBody { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string CreatedUser { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(23)]
        public byte? Deleted { get; set; }

        [Column(Order = 28)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(24)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 29)]
        [ColumnType("text")]
        [Nullable]
        [Key(25)]
        public string DeletedUser { get; set; }

        [Column(Order = 30)]
        [ColumnType("integer")]
        [Nullable]
        [Key(26)]
        public int? Version { get; set; }

        [Column(Order = 31)]
        [ColumnType("integer")]
        [Nullable]
        [Key(27)]
        public int? InheritedId { get; set; }

        [Association(ThisKey = "EntityAnalysisModelId", OtherKey = "Id", CanBeNull = true)]
        [Key(28)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(29)]
        public Guid Guid { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(30)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 26)]
        [ColumnType("text")]
        [Nullable]
        [Key(31)]
        public string UpdatedUser { get; set; }

        [Column(Order = 32)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.")]
        [Key(32)]
        public int? ImportId { get; set; }

        [Column(Order = 33)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the request header that carries a credential on the web hook call, for example Authorization or X-Api-Key. Set together with HttpEndpointCredentialVariable.")]
        [Key(33)]
        public string HttpEndpointHeaderName { get; set; }

        [Column(Order = 34)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Optional name of the environment variable, which must start with JUBE_HOOK_T followed by the number of the tenant and an underscore, whose value is sent in the header named by HttpEndpointHeaderName. The credential itself is never stored in the database.")]
        [Key(34)]
        public string HttpEndpointCredentialVariable { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Response Elevation Range is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(35)]
        public string Description { get; set; }

        [Column(Order = 36)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Calculated by the application from HoldPeriodInterval and HoldPeriodValue on every write. The hours after the hold by which a held transaction should be released or refused, stamped on it as its due time; nothing is released or refused when it passes. NULL for no due time.")]
        [Key(36)]
        public int? HoldPeriodHours { get; set; }

        [Column(Order = 37)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Unit of the hold period: h hours, d days. Read with HoldPeriodValue.")]
        [Key(37)]
        public string HoldPeriodInterval { get; set; }

        [Column(Order = 38)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many HoldPeriodInterval units the hold period lasts. NULL means a held transaction has no due time.")]
        [Key(38)]
        public int? HoldPeriodValue { get; set; }
    }
}