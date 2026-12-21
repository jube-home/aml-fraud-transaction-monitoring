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

using Jube.Data.Repository.Models;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "Points of an evaluation curve produced by a training run, such as a receiver operating characteristic, identified by Curve and Split and ordered by PointIndex. One row per plotted point.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsTrainingRunCurvePoint")]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunCurvePoint_Instance", ["AskJoobyAnalyticsInstanceId"],
        "AskJoobyAnalyticsInstance", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunCurvePoint_Run", ["AdvancedAnalyticsTrainingRunId"],
        "AdvancedAnalyticsTrainingRun", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunCurvePoint_TenantRegistry", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsRunCurvePoint_Instance", ["AskJoobyAnalyticsInstanceId"])]
    [TableIndex("IX_AdvancedAnalyticsRunCurvePoint_Tenant_Run", ["TenantRegistryId", "AdvancedAnalyticsTrainingRunId"])]
    public class AdvancedAnalyticsTrainingRunCurvePoint
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int AskJoobyAnalyticsInstanceId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [Key(3)]
        public int AdvancedAnalyticsTrainingRunId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [Key(4)]
        public AdvancedAnalyticsCurve Curve { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [Key(5)]
        public AdvancedAnalyticsSplit Split { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [Key(6)]
        public int PointIndex { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? X { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Y { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? Threshold { get; set; }
    }
}