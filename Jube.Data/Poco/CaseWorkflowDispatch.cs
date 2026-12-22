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
        "The audit of every email, SMS and HTTP call a case workflow Form, Macro, Action or Status fired for a case: what was rendered and sent, to whom, what came back, and the SQL rows it was drawn from. Written whether the call was sent, failed or was refused before it left. Joins Case by CaseId and by CaseKey and CaseKeyValue.")]
    [PrimaryKeyConstraint("PK_CaseWorkflowDispatch")]
    [TableIndex("IX_CaseWorkflowDispatch_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseWorkflowDispatch_CaseKey_CaseKeyValue_CreatedDate",
        ["CaseKey", "CaseKeyValue", "CreatedDate DESC"])]
    [TableIndex("IX_CaseWorkflowDispatch_Key_Value_Id", ["CaseKey", "CaseKeyValue", "Id DESC"])]
    public class CaseWorkflowDispatch
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The case the call was fired for, matching Case.Id.")]
        [Key(2)]
        public int? CaseId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The key name of the case the call was fired for, as on Case.")]
        [Key(3)]
        public string CaseKey { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The key value of the case the call was fired for, as on Case.")]
        [Key(4)]
        public string CaseKeyValue { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What fired the call: 1 Form, a form entry was completed; 2 Macro, a macro was run; 3 Action, a note was added with the action; 4 Status, the case moved to the status; 5 Release hook, a held payment was released or refused.")]
        [Key(5)]
        public byte? SourceKindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The id of the Form, Macro, Action or Status named by SourceKindId.")]
        [Key(6)]
        public int? SourceId { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Name of the Form, Macro, Action or Status that fired the call, as it was at the time.")]
        [Key(7)]
        public string SourceName { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("How it was sent: 1 Email, 2 SMS, 3 HTTP POST, 4 HTTP GET.")]
        [Key(8)]
        public byte? ChannelId { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "How it was drawn: 1 Payload, the earlier substitution from the case's stored payload; 2 SQL, rendered from the rows of the record's SQL.")]
        [Key(9)]
        public byte? ModeId { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The rendered recipients or, for HTTP, the rendered URL.")]
        [Key(10)]
        public string Destination { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The rendered subject, for an email.")]
        [Key(11)]
        public string Subject { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The rendered message, or for an HTTP POST the JSON body sent.")]
        [Key(12)]
        public string Body { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What happened: 1 Sent, the provider accepted it; 2 Failed, it was sent but failed, see Detail; 3 Refused, it was not sent because the rendered destination or endpoint was not allowed or the SQL failed, see Detail.")]
        [Key(13)]
        public byte? OutcomeId { get; set; }

        [Column(Order = 15)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("Why the call failed or was refused. Null when it was sent.")]
        [Key(14)]
        public string Detail { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The HTTP status the provider or endpoint answered with. Null when it did not answer.")]
        [Key(15)]
        public int? ResponseStatus { get; set; }

        [Column(Order = 17)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("The correlation id sent with an HTTP call, so the call can be found at the other end.")]
        [Key(16)]
        public Guid CorrelationId { get; set; }

        [Column(Order = 18)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The rows the SQL returned at the moment of the call, as a JSON array of objects keyed by column name; null when it was drawn from the stored payload.")]
        [DataType(DataType.BinaryJson)]
        [Key(17)]
        public string Rows { get; set; }

        [Column(Order = 19)]
        [ColumnType("text")]
        [Nullable]
        [Key(18)]
        public string CreatedUser { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? CreatedDate { get; set; }
    }
}