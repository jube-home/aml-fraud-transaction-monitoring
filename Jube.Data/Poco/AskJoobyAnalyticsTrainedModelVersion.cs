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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One fitted version of an Advanced Analytics model, carrying the serialised model, its variables, its metrics and its calibrator as JSON, and naming the training run that produced it. Unlike the other tables whose names end in Version, this is not an audit copy: these are the real artefacts, and AskJoobyAnalyticsTrainedModel.ActiveVersionId points at the one in use.")]
    [PrimaryKeyConstraint("PK_AskJoobyAnalyticsTrainedModelVersion")]
    [UniqueConstraint("UQ_AskJoobyAnalyticsTrainedModelVersion_Guid", ["Guid"])]
    [UniqueConstraint("UQ_AskJoobyAnalyticsTrainedModelVersion_Number",
        ["AskJoobyAnalyticsTrainedModelId", "VersionNumber"])]
    [ForeignKeyConstraint("FK_AskJoobyAnalyticsTrainedModelVersion_Model", ["AskJoobyAnalyticsTrainedModelId"],
        "AskJoobyAnalyticsTrainedModel", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyAnalyticsTrainedModelVersion_Run", ["AdvancedAnalyticsTrainingRunId"],
        "AdvancedAnalyticsTrainingRun", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyAnalyticsTrainedModelVersion_TenantRegistry", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    public class AskJoobyAnalyticsTrainedModelVersion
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
        [NotNull]
        [Key(3)]
        public int AskJoobyAnalyticsTrainedModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [Key(4)]
        public int VersionNumber { get; set; }

        [Column(Order = 6)]
        [ColumnType("json")]
        [NotNull]
        [DataType(DataType.Json)]
        [Key(5)]
        public string ModelJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string VariablesJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(7)]
        public string MetricsJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("json")]
        [Nullable]
        [DataType(DataType.Json)]
        [Key(8)]
        public string CalibratorJson { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? AdvancedAnalyticsTrainingRunId { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(10)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string CreatedUser { get; set; }
    }
}