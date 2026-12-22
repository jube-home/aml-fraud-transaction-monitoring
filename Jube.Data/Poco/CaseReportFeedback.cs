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
        "What the FIU said about a submitted report, recorded by hand: acknowledgement, rejection or a request for information.")]
    [PrimaryKeyConstraint("PK_CaseReportFeedback")]
    [ForeignKeyConstraint("FK_CaseReportFeedback_CaseReportId_CaseReport_Id", ["CaseReportId"], "CaseReport", ["Id"])]
    [TableIndex("IX_CaseReportFeedback_CaseReportId", ["CaseReportId"])]
    public class CaseReportFeedback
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
        [ColumnComment("The report the feedback is about, matching CaseReport.Id.")]
        [Key(1)]
        public long CaseReportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version of the report the feedback is about.")]
        [Key(2)]
        public int ReportVersion { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (CaseReportFeedbackKind): 1 Acknowledged, 2 Rejected, 3 Information requested.")]
        [Key(3)]
        public short KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("The FIU's message.")]
        [Key(4)]
        public string Message { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The field the FIU said was wrong, when it said.")]
        [Key(5)]
        public string FieldPath { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the FIU responded.")]
        [Key(6)]
        public DateTime ReceivedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who recorded the feedback.")]
        [Key(7)]
        public string RecordedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(8)]
        public DateTime CreatedDate { get; set; }
    }
}