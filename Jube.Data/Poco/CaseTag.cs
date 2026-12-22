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
        "A tag applied to a case from the case manager, the case-level twin of ArchiveTag; the graph distance cycle seeds proximity-to-tag from both. Soft deleted, never removed.")]
    [PrimaryKeyConstraint("CaseTag_pkey")]
    [TableIndex("IX_CaseTag_Case", ["CaseId", "Deleted"])]
    public class CaseTag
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
        [ColumnComment("The case the tag is applied to, matching Case.Id.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The tag name, from the model's EntityAnalysisModelTag vocabulary.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? Version { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(6)]
        public byte? Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string DeletedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }
    }
}