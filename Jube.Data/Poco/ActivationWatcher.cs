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
        "Live feed of activations a model chose to publish for human watching. One row per activation on a rule with SendToActivationWatcher set, holding the entry key and its value, the rule summary, the elevation and the colours the user interface paints it with, plus the coordinates where the payload carried them. Written at invocation and sampled by EntityAnalysisModel.ActivationWatcherSample, so it is a visible sample of activity rather than a complete record; the complete record is Archive.")]
    [PrimaryKeyConstraint("PK_ActivationWatcher")]
    [ForeignKeyConstraint("FK_ActivationWatcher_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_ActivationWatcher_CreatedDate_Key_KeyValue", ["CreatedDate DESC", "Key", "KeyValue"])]
    [TableIndex("IX_ActivationWatcher_CreatedDate_ResponseElevation", ["CreatedDate DESC", "ResponseElevation DESC"])]
    [TableIndex("IX_ActivationWatcher_TenantRegistryId", ["TenantRegistryId"])]
    public class ActivationWatcher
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
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [Key(2)]
        public string Key { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [Key(3)]
        public string KeyValue { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? Longitude { get; set; }

        [Column(Order = 6)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? Latitude { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [Key(6)]
        public string ActivationRuleSummary { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [Key(7)]
        public string ResponseElevationContent { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? ResponseElevation { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [NotNull]
        [Key(9)]
        public string BackColor { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [NotNull]
        [Key(10)]
        public string ForeColor { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Latitude of the previous location the engine saw for the same Key and KeyValue, taken from an in-memory record of every qualifying activation and not only those sampled into this table, so a journey can be drawn even when the earlier activation was not itself recorded. Null when the entity had no known previous location.")]
        [Key(12)]
        public double? PreviousLatitude { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "Longitude of the previous location the engine saw for the same Key and KeyValue. Null when the entity had no known previous location.")]
        [Key(13)]
        public double? PreviousLongitude { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC time the engine saw the entity at the previous location. With the previous and current coordinates and CreatedDate it gives the implied travel speed between the two. Null when the entity had no known previous location.")]
        [Key(14)]
        public DateTime? PreviousCreatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The name of the response elevation range, from EntityAnalysisModelResponseElevationRange, that the ResponseElevation of the activation falls inside; null when it falls inside none.")]
        [Key(15)]
        public string ResponseElevationName { get; set; }
    }
}