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
    [TableComment("The members of a GraphPattern with their role (source, intermediary, sink, member).")]
    [PrimaryKeyConstraint("GraphPatternNode_pkey")]
    [ForeignKeyConstraint("GraphPatternNode_GraphPatternId_fkey", ["GraphPatternId"], "GraphPattern", ["Id"])]
    [TableIndex("IX_GraphPatternNode_Node", ["GraphNodeId"])]
    [TableIndex("IX_GraphPatternNode_Pattern", ["GraphPatternId"])]
    public class GraphPatternNode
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
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The pattern instance the member belongs to, matching GraphPattern.Id.")]
        [Key(1)]
        public long GraphPatternId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The node that is the member, matching GraphNode.Id.")]
        [Key(2)]
        public long GraphNodeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The part the node plays in the instance: source, intermediary, sink or member.")]
        [Key(3)]
        public string Role { get; set; }
    }
}
