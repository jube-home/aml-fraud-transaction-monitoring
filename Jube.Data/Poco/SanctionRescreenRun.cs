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
        "One pass of the rescreen that checks names already screened in recent transactions against the sanction entries added or revived by a list import. UpToImportId is the watermark: entries from imports up to it have been rescreened.")]
    [PrimaryKeyConstraint("PK_SanctionRescreenRun")]
    [TableIndex("IX_SanctionRescreenRun_StartDate", ["StartDate"])]
    public class SanctionRescreenRun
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
        [ColumnComment(
            "The watermark of the run: sanction entries from list imports up to this one have been rescreened.")]
        [Key(1)]
        public int UpToImportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the run began (UTC).")]
        [Key(2)]
        public DateTime StartDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the run finished (UTC). Null while it is running or when it did not finish.")]
        [Key(3)]
        public DateTime? EndDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of name against entry comparisons the run made.")]
        [Key(4)]
        public int ChecksScreened { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of distinct earlier screened names the run checked.")]
        [Key(5)]
        public int NamesScreened { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of new or revived sanction entries the run screened against.")]
        [Key(6)]
        public int EntriesConsidered { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("Number of hits the run recorded.")]
        [Key(7)]
        public int Hits { get; set; }
    }
}