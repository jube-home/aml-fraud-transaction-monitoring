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
        "How a regulatory report is built for one FIU: the template, the schema or schemas the FIU issued, and the code lists. Append only: each import is a new version and the highest version is current. Built and validated by the Jube.RegulatoryReport engine.")]
    [PrimaryKeyConstraint("PK_CaseReportProfile")]
    [TableIndex("IX_CaseReportProfile_Version", ["TenantRegistryId", "Name", "Version"], Unique = true)]
    public class CaseReportProfile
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
        [ColumnComment("The tenant the profile belongs to.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The profile name, for example the FIU and report type.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("Starts at 1 and rises with each import; the highest is current.")]
        [Key(3)]
        public int Version { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [Key(4)]
        public string Description { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The report template with its jr: directives.")]
        [Key(5)]
        public string TemplateXml { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("JSON object of file name to the XSD text the FIU issued.")]
        [Key(6)]
        public string SchemaDocumentsJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("JSON object of code list name to its value mappings.")]
        [Key(7)]
        public string CodeListsJson { get; set; }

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