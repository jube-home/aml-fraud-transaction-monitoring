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
        "The second person's decision on a report version: approved, or rejected with a note. Never the author.")]
    [PrimaryKeyConstraint("PK_CaseReportApproval")]
    [ForeignKeyConstraint("FK_CaseReportApproval_CaseReportId_CaseReport_Id", ["CaseReportId"], "CaseReport", ["Id"])]
    [TableIndex("IX_CaseReportApproval_CaseReportId", ["CaseReportId"])]
    public class CaseReportApproval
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
        [ColumnComment("The report the decision is about, matching CaseReport.Id.")]
        [Key(1)]
        public long CaseReportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version of the report that was decided.")]
        [Key(2)]
        public int ReportVersion { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (CaseReportDecision): 1 Approved, 2 Rejected.")]
        [Key(3)]
        public short DecisionId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("The reason given with the decision.")]
        [Key(4)]
        public string Note { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(6)]
        public DateTime CreatedDate { get; set; }
    }
}