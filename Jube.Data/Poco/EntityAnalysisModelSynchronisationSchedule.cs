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
    [TableComment("A request for the engines of a tenant to resynchronise their configuration at a given time.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelSynchronisationSchedule")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelSynchronisationSchedule_EntityAnalysisMod", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"], OnDelete = ReferentialAction.Cascade)]
    [ForeignKeyConstraint("FK_EntityAnalysisModelSynchronisationSchedule_TenantRegistryId_", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelSynchronisationSchedule_ModelId", ["EntityAnalysisModelId"])]
    public class EntityAnalysisModelSynchronisationSchedule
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? ScheduleDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The single model this schedule row asks the engine to synchronise. Null means every model in the tenant, which is what every row meant before this column existed. A row for one model leaves the other models of the tenant loaded as they are; the row is removed with the model.")]
        [Key(6)]
        public int? EntityAnalysisModelId { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(5)]
        public TenantRegistry TenantRegistry { get; set; }
    }
}