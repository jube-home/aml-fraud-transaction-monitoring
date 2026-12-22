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

using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The input variables of a training run as the run itself saw them: the statistics used to normalise each one, what it imputed for a missing value, how often a value was missing, and how important the fitted model found it.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsTrainingRunVariable")]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunVariable_Instance", ["AskJoobyAnalyticsInstanceId"],
        "AskJoobyAnalyticsInstance", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunVariable_Run", ["AdvancedAnalyticsTrainingRunId"],
        "AdvancedAnalyticsTrainingRun", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunVariable_TenantRegistry", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsRunVariable_Instance", ["AskJoobyAnalyticsInstanceId"])]
    [TableIndex("IX_AdvancedAnalyticsRunVariable_Tenant_Run", ["TenantRegistryId", "AdvancedAnalyticsTrainingRunId"])]
    public class AdvancedAnalyticsTrainingRunVariable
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
        public int VariableSequence { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [Key(5)]
        public string Name { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(6)]
        public double? Mean { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(7)]
        public double? StandardDeviation { get; set; }

        [Column(Order = 9)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(8)]
        public double? Minimum { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? Maximum { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(10)]
        public double? ImputationValue { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(11)]
        public long? MissingCount { get; set; }

        [Column(Order = 13)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(12)]
        public long? RowCount { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public double? Importance { get; set; }
    }
}