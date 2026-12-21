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
    [TableComment("The parameter values one dashboard tile execution was given.")]
    [PrimaryKeyConstraint("PK_VisualisationRegistryDatasourceExecutionLogParameter")]
    [ForeignKeyConstraint("FK_VisualisationRegistryDatasourceExecutionLogParameter_Visuali",
        ["VisualisationRegistryParameterId"], "VisualisationRegistryParameter", ["Id"])]
    [TableIndex("IX_Truncated_VRDELP_VRDELI", ["VisualisationRegistryDatasourceExecutionLogId"])]
    [TableIndex("IX_VisualisationRegistryDatasourceExecutionLogParameter_Visuali",
        ["VisualisationRegistryParameterId"])]
    public class VisualisationRegistryDatasourceExecutionLogParameter
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? VisualisationRegistryParameterId { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Value { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? VisualisationRegistryDatasourceExecutionLogId { get; set; }
    }
}