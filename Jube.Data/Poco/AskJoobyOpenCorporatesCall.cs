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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One OpenCorporatesTool call made against the configured KYB/UBO provider (see IOpenCorporatesClient, EnableOpenCorporates) -- Query is exactly what was sent (a name, a jurisdiction/company number pair, or a UBO search term), ResponseJson is the provider's own response verbatim. Distinct from AskJoobyToolCall, which already logs every tool call's formatted text result generically: this table exists specifically so the raw provider payload survives AgentGuard screening and the tool's own prose summary, neither of which is the verbatim response.")]
    [PrimaryKeyConstraint("PK_AskJoobyOpenCorporatesCall")]
    [ForeignKeyConstraint("FK_AskJoobyOpenCorporatesCall_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"],
        "AskJoobyRun", ["Id"])]
    [TableIndex("IX_AskJoobyOpenCorporatesCall_AskJoobyRunId", ["AskJoobyRunId"])]
    public class AskJoobyOpenCorporatesCall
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
        [Nullable]
        [Key(1)]
        public int? AskJoobyRunId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "Which of OpenCorporatesTool's three methods made this call: SearchCompany, GetCompanyDetails, or SearchBeneficialOwners.")]
        [Key(2)]
        public string Operation { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The identifying input exactly as sent to the provider, after AgentGuard's own tool-call and input-injection screening has already run against it -- see OpenCorporatesTool and ToolCallAndResultGuardChatClient.")]
        [Key(3)]
        public string Query { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string ResponseJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? DurationMs { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }
    }
}