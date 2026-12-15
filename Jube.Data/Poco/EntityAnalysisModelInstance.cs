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
        "The pairing of one model with one running engine instance, which is what lets per model, per instance counters be attributed.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelInstance")]
    [ForeignKeyConstraint("FK_EntityAnalysisModelInstance_EntityAnalysisInstanceGuid_Entit",
        ["EntityAnalysisInstanceGuid"], "EntityAnalysisInstance", ["Guid"])]
    [ForeignKeyConstraint("FK_EntityAnalysisModelInstance_EntityAnalysisModelId_EntityAnal", ["EntityAnalysisModelId"],
        "EntityAnalysisModel", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelInstance_EntityAnalysisInstanceGuid", ["EntityAnalysisInstanceGuid"])]
    [TableIndex("IX_EntityAnalysisModelInstance_EntityAnalysisModelId", ["EntityAnalysisModelId"])]
    [TableIndex("IX_EntityAnalysisModelInstance_EntityAnalysisModelInstanceGuid", ["EntityAnalysisModelInstanceGuid"])]
    public class EntityAnalysisModelInstance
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
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? EntityAnalysisModelId { get; set; }

        [Column(Order = 4)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(3)]
        public Guid EntityAnalysisInstanceGuid { get; set; }

        [Column(Order = 5)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(4)]
        public Guid EntityAnalysisModelInstanceGuid { get; set; }
    }
}