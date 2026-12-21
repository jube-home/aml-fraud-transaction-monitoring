/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
        "A decision on a case that an analyst asked for and that a process is driving to a final state, instead of taking effect at once: closing, moving status, reopening, releasing or refusing a held payment, submitting a form or running a macro. The row holds exactly what the action would have applied, who asked, and what became of it. At most one request of each kind is pending on a case.")]
    [PrimaryKeyConstraint("PK_CaseDecisionRequest")]
    [TableIndex("IX_CaseDecisionRequest_Case", ["CaseId", "Id DESC"])]
    [TableIndex("IX_CaseDecisionRequest_Expiry", ["ExpiresDate"],
        Predicate = "\"StateId\" = 1 AND \"ExpiresDate\" IS NOT NULL")]
    [TableIndex("IX_CaseDecisionRequest_PayloadJson", ["PayloadJson jsonb_path_ops"], Method = "gin")]
    [TableIndex("IX_CaseDecisionRequest_Tenant_State", ["TenantRegistryId", "StateId", "Id DESC"])]
    [TableIndex("UX_CaseDecisionRequest_PendingKind", ["CaseId", "KindId"], Unique = true,
        Predicate = "\"StateId\" = 1")]
    public class CaseDecisionRequest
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
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case the decision is about, matching Case.Id.")]
        [Key(3)]
        public int CaseId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "What was asked for: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note.")]
        [Key(4)]
        public short KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 pending, 2 applied, 3 rejected, 4 expired, 5 failed, 6 withdrawn. Only a pending request can move, and once it has moved it never changes again.")]
        [Key(5)]
        public short StateId { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment(
            "What the action would have applied, as the action's own arguments, kept as jsonb so it can be searched.")]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string PayloadJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "The case's state when the request was made (status, lock holder and the like). Applying the request compares it with the case now, so a request is never applied over a case that moved on.")]
        [DataType(DataType.BinaryJson)]
        [Key(7)]
        public string FingerprintJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The user who asked for the decision.")]
        [Key(8)]
        public string Requester { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The ProcessInstance.Id of the process driving the decision. Null when no process is.")]
        [Key(9)]
        public long? ProcessInstanceId { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("Who or what decided the request, once it is no longer pending.")]
        [Key(10)]
        public string DecidedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the request stopped being pending (UTC). Null while it is pending.")]
        [Key(11)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("The reason given when the request was rejected, withdrawn or expired.")]
        [Key(12)]
        public string DecisionReason { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("Why a failed request failed, as a short code, never error text.")]
        [Key(13)]
        public string ErrorCode { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(14)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When a request still pending is expired by the sweeper. Null means it does not expire by itself.")]
        [Key(17)]
        public DateTime? ExpiresDate { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(16)]
        public Case Case { get; set; }
    }
}