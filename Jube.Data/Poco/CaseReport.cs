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
        "A regulatory report filed about a case. It exists only as part of a case. Visible only to holders of the File, Approve or View Case Reports permissions, so that the existence of a report is not disclosed to anyone who does not need to know.")]
    [PrimaryKeyConstraint("PK_CaseReport")]
    [ForeignKeyConstraint("FK_CaseReport_CaseId_Case_Id", ["CaseId"], "Case", ["Id"])]
    [TableIndex("IX_CaseReport_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseReport_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_CaseReport_State", ["TenantRegistryId", "StateId"])]
    public class CaseReport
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
        [ColumnComment("The case the report is about. Joins Case on Id.")]
        [Key(3)]
        public int CaseId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The case key name, copied from the case.")]
        [Key(4)]
        public string CaseKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The case key value, copied from the case.")]
        [Key(5)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The profile used. Joins CaseReportProfile on Name.")]
        [Key(6)]
        public string ProfileName { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The profile version the report was started with.")]
        [Key(7)]
        public int ProfileVersion { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(50)")]
        [NotNull]
        [ColumnComment("The FIU report type, for example a suspicious activity or suspicious transaction report code.")]
        [Key(8)]
        public string ReportCode { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (CaseReportState): 1 Draft, 2 Validated, 3 Pending approval, 4 Approved, 5 Submitted, 6 Acknowledged, 7 Rejected by the FIU, 8 Withdrawn.")]
        [Key(9)]
        public short StateId { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version of the report now in force. Versions are never edited once validated.")]
        [Key(10)]
        public int CurrentVersion { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The reference the FIU gave on receipt, recorded by hand.")]
        [Key(11)]
        public string FiuReference { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [NotNull]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(13)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string UpdatedUser { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Who recorded the report as submitted.")]
        [Key(16)]
        public string SubmittedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When it was recorded as submitted.")]
        [Key(17)]
        public DateTime? SubmittedDate { get; set; }
    }
}