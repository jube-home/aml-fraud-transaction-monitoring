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
        "One decision on one version of a request. It is recorded only for a request that awaits a decision of its own, which one approval decides; the maker cannot approve, and nobody approves a version twice. A request made now is applied at once and its override is approved on the model, so it records nothing here.")]
    [PrimaryKeyConstraint("PK_CaseSuppressionApproval")]
    [ForeignKeyConstraint("FK_CaseSuppressionApproval_CaseSuppressionId_CaseSuppression_Id", ["CaseSuppressionId"],
        "CaseSuppression", ["Id"])]
    [TableIndex("IX_CaseSuppressionApproval_CaseSuppressionId_SuppressionVersion",
        ["CaseSuppressionId", "SuppressionVersion"])]
    [TableIndex("UX_CaseSuppressionApproval_OneApprovalPerUser",
        ["CaseSuppressionId", "SuppressionVersion", "CreatedUser"], Unique = true, Predicate = "\"DecisionId\" = 1")]
    public class CaseSuppressionApproval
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
        [ColumnComment("The request the decision is about, matching CaseSuppression.Id.")]
        [Key(1)]
        public int CaseSuppressionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The CaseSuppression version the decision applies to.")]
        [Key(2)]
        public int SuppressionVersion { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("1 Approved, 2 Rejected, 3 Retracted, 4 Resubmitted.")]
        [Key(3)]
        public int DecisionId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("Optional note, up to 1000 characters.")]
        [Key(4)]
        public string Note { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }
    }
}