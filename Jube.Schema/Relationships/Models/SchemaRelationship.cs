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

using System.Collections.Immutable;
using Jube.Schema.Rendering;

namespace Jube.Schema.Relationships.Models
{
    public sealed record SchemaRelationship(
        string ChildTable,
        ImmutableArray<string> ChildColumns,
        string ParentTable,
        ImmutableArray<string> ParentColumns,
        RelationshipOrigin Origin,
        RelationshipCardinality Cardinality = RelationshipCardinality.ManyToOne,
        bool ParentOptional = false,
        bool DirectionKnown = true)
    {
        public string JoinLine =>
            string.Join(" AND ", ChildColumns.Select((column, position) =>
                $"{SqlSyntax.Identifier(ChildTable)}.{SqlSyntax.Identifier(column)} = " +
                $"{SqlSyntax.Identifier(ParentTable)}.{SqlSyntax.Identifier(ParentColumns[position])}"));

        public string Label => Origin switch
        {
            RelationshipOrigin.Declared => "declared",
            RelationshipOrigin.MappedInCode => "mapped in code",
            _ => "by name"
        };

        public string CardinalityText => Cardinality switch
        {
            RelationshipCardinality.ManyToOne => ParentOptional ? "many to zero or one" : "many to one",
            RelationshipCardinality.OneToOne => ParentOptional ? "one to zero or one" : "one to one",
            _ => "no cardinality stated"
        };

        public string Key =>
            $"{ChildTable}|{string.Join(",", ChildColumns)}|{ParentTable}|{string.Join(",", ParentColumns)}";
    }
}
