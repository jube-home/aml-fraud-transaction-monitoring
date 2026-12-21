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
        "One version of a report, append only. Holds the exact data given to the report engine, the hash of the XML it produced and the result of its last validation.")]
    [PrimaryKeyConstraint("PK_CaseReportVersion")]
    [ForeignKeyConstraint("FK_CaseReportVersion_CaseReportId_CaseReport_Id", ["CaseReportId"], "CaseReport", ["Id"])]
    [TableIndex("IX_CaseReportVersion_Version", ["CaseReportId", "Version"], Unique = true)]
    public class CaseReportVersion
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
        [ColumnComment("The row this earlier state belongs to, matching CaseReport.Id.")]
        [Key(1)]
        public long CaseReportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version number, from 1.")]
        [Key(2)]
        public int Version { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The earlier version this one corrects, when it follows an FIU rejection.")]
        [Key(3)]
        public int? SupersedesVersion { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "JSON: the case facts, the narrative and the fields the analyst entered, as given to the engine.")]
        [Key(4)]
        public string DataJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The generated report XML, once validated. Kept here and not as a case file, because a case file hangs off a case note or research and so would reveal the report to everyone who can read the case.")]
        [Key(5)]
        public string Xml { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("SHA-256 of the generated XML, as stored and as downloaded.")]
        [Key(6)]
        public string PayloadSha256 { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("JSON list of the issues the last validation found, with data and element paths.")]
        [Key(7)]
        public string IssuesJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [NotNull]
        [Key(8)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(9)]
        public DateTime CreatedDate { get; set; }
    }
}