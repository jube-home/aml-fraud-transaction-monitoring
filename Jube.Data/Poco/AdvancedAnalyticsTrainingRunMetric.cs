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
        "Named evaluation metrics for one trial of a training run, each tied to the split it was measured on, so the same metric name appears once per split.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsTrainingRunMetric")]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunMetric_Instance", ["AskJoobyAnalyticsInstanceId"],
        "AskJoobyAnalyticsInstance", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunMetric_Run", ["AdvancedAnalyticsTrainingRunId"],
        "AdvancedAnalyticsTrainingRun", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunMetric_TenantRegistry", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsTrainingRunMetric_Trial", ["AdvancedAnalyticsTrainingRunTrialId"],
        "AdvancedAnalyticsTrainingRunTrial", ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsRunMetric_Instance", ["AskJoobyAnalyticsInstanceId"])]
    [TableIndex("IX_AdvancedAnalyticsRunMetric_Tenant_Run", ["TenantRegistryId", "AdvancedAnalyticsTrainingRunId"])]
    public class AdvancedAnalyticsTrainingRunMetric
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
        [Nullable]
        [Key(4)]
        public int? AdvancedAnalyticsTrainingRunTrialId { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? Value { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [Key(7)]
        public AdvancedAnalyticsSplit Split { get; set; }
    }
}