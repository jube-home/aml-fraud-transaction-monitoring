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
        "An Advanced Analytics configuration attached to one entity analysis model: the unit a trained model and its training runs hang from, named and switched on or off independently of the model itself.")]
    [PrimaryKeyConstraint("PK_AskJoobyAnalyticsInstance")]
    [UniqueConstraint("UQ_AskJoobyAnalyticsInstance_Guid", ["Guid"])]
    [ForeignKeyConstraint("FK_AskJoobyAnalyticsInstance_EntityAnalysisModel", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyAnalyticsInstance_TenantRegistry", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_AskJoobyAnalyticsInstance_Tenant_Model", ["TenantRegistryId", "EntityAnalysisModelId"])]
    [TableIndex("UX_AskJoobyAnalyticsInstance_Tenant_Name", ["TenantRegistryId", "(lower(\"Name\"))"], Unique = true,
        Predicate = "\"Deleted\" = 0")]
    public class AskJoobyAnalyticsInstance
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
        [NotNull]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(5)]
        public byte Active { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Whether this entry's value is returned in the real-time response payload of an invocation. Nullable smallint, not a boolean: 1 returns it, 0 or NULL withholds it.")]
        [Key(6)]
        public byte ResponsePayload { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Whether this entry's value is written to the reporting/archive table for later analysis. Nullable smallint, not a boolean: 1 writes it, 0 or NULL does not.")]
        [Key(7)]
        public byte ReportTable { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(8)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string CreatedUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("1")]
        [Key(11)]
        public int Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(12)]
        public byte Deleted { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string DeletedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "Optional free text the user enters to describe what this Ask Jooby Analytics Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.")]
        [Key(15)]
        public string Description { get; set; }

        [Column(Order = 17)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The score at or above which this instance's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved. Applies to every trained model of the instance.")]
        [Key(16)]
        public double? MonitoringThreshold { get; set; }
    }
}