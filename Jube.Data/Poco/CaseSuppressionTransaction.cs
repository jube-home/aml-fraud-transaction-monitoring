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
        "The evidence for a request: the archive transactions the analyst ticked as the reason for suppressing. Kept so the case and the approver see the same context.")]
    [PrimaryKeyConstraint("PK_CaseSuppressionTransaction")]
    [ForeignKeyConstraint("FK_CaseSuppressionTransaction_CaseSuppressionId_CaseSuppression", ["CaseSuppressionId"],
        "CaseSuppression", ["Id"])]
    [TableIndex("IX_CaseSuppressionTransaction_CaseSuppressionId", ["CaseSuppressionId"])]
    public class CaseSuppressionTransaction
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
        [ColumnComment("The request the transaction is evidence for, matching CaseSuppression.Id.")]
        [Key(1)]
        public int CaseSuppressionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The Archive row. Verified on request to be in the case journal scope and to carry the value.")]
        [Key(2)]
        public long ArchiveId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("The reference date of the transaction when the request was made.")]
        [Key(3)]
        public DateTime? ReferenceDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The merged journal key the transaction came from, or null for the case key itself.")]
        [Key(4)]
        public string LaneKey { get; set; }
    }
}