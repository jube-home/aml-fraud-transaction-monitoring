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
        "An analyst's own view of how likely a case is to be confirmed, kept beside the computed likelihood. It never replaces the computed value and never feeds the ranking. Append only; the latest row of a case that is not withdrawn is current.")]
    [PrimaryKeyConstraint("PK_CaseAnalystAssessment")]
    [TableIndex("IX_CaseAnalystAssessment_Case", ["CaseId", "Id DESC"])]
    [TableIndex("IX_CaseAnalystAssessment_Guid", ["Guid"], Unique = true)]
    public class CaseAnalystAssessment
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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the case belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case assessed.")]
        [Key(3)]
        public int CaseId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (CaseAnalystLikelihood): the analyst's view. 1 Low, 2 Medium, 3 High.")]
        [Key(4)]
        public short LikelihoodId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(1000)")]
        [NotNull]
        [ColumnComment("Why the analyst holds this view.")]
        [Key(5)]
        public string Reason { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The Sequence of the CaseRiskAssessment in force when the view was recorded. Empty when the case had not been assessed.")]
        [Key(6)]
        public int? ComputedSequence { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The computed likelihood in force when the view was recorded, 0 to 1, so the two can be compared later.")]
        [Key(7)]
        public double? ComputedLikelihoodProbability { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The analyst who recorded the view.")]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(9)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The analyst who withdrew the view; always its author.")]
        [Key(10)]
        public string WithdrawnUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the view was withdrawn. Empty while it stands.")]
        [Key(11)]
        public DateTime? WithdrawnDate { get; set; }
    }
}