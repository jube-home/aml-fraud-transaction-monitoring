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
using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The pipeline steps of a training run in order, each with its own status, timing and error, which is what the progress display reads to say what the run is doing now.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsTrainingRunStep")]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunStep_Instance", ["AskJoobyAnalyticsInstanceId"],
        "AskJoobyAnalyticsInstance", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunStep_Run", ["AdvancedAnalyticsTrainingRunId"],
        "AdvancedAnalyticsTrainingRun", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsRunStep_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsRunStep_Instance", ["AskJoobyAnalyticsInstanceId"])]
    [TableIndex("IX_AdvancedAnalyticsRunStep_Tenant_Run", ["TenantRegistryId", "AdvancedAnalyticsTrainingRunId"])]
    public class AdvancedAnalyticsTrainingRunStep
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
        public int StepOrder { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [Key(5)]
        public AdvancedAnalyticsStep Step { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [Key(6)]
        public AdvancedAnalyticsStatus StatusId { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? DurationMilliseconds { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string Error { get; set; }
    }
}