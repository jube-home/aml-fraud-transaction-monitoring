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
        "How many cases of a case workflow carry each similarity component, kept in step with CaseSimilarityComponent by the similarity sweep. A fact many cases share weighs little when cases are compared; a rare one weighs a lot.")]
    [PrimaryKeyConstraint("PK_CaseSimilarityComponentFrequency")]
    [TableIndex("IX_CaseSimilarityComponentFrequency_Component", ["CaseWorkflowGuid", "KindId", "Component"],
        Unique = true)]
    public class CaseSimilarityComponentFrequency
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
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The case workflow the count belongs to.")]
        [Key(1)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The kind of fact, as on CaseSimilarityComponent. Kind 0 with an empty component is the number of cases of the workflow that have a similarity vector.")]
        [Key(2)]
        public short KindId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(300)")]
        [NotNull]
        [ColumnComment("The fact, as on CaseSimilarityComponent.")]
        [Key(3)]
        public string Component { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of cases of the workflow carrying the fact.")]
        [Key(4)]
        public int CaseCount { get; set; }
    }
}