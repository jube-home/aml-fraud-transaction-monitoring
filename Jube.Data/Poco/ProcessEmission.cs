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
        "A record of every attempt to hand a platform event to the process machinery, kept so that nothing that was meant to start or advance a process can go missing without a trace. One row is written for each event that reaches the outbox, and one for each event that could not be recorded or that was dropped before reaching it, with a reason code. The full event is kept as jsonb so it can be searched by any field.")]
    [PrimaryKeyConstraint("PK_ProcessEmission")]
    [TableIndex("IX_ProcessEmission_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_ProcessEmission_EventJson", ["EventJson jsonb_path_ops"], Method = "gin")]
    [TableIndex("IX_ProcessEmission_TenantRegistryId_BusinessKey", ["TenantRegistryId", "BusinessKey"])]
    [TableIndex("IX_ProcessEmission_TenantRegistryId_StatusId_Id", ["TenantRegistryId", "StatusId", "Id DESC"])]
    public class ProcessEmission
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
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "The platform event: 1 case created, 2 case status changed, 3 case closed, 4 case note added, 5 case form submitted, 6 case assigned, 7 case escalated, 8 case checklist SLA breached, 9 case research recorded, 10 case diary changed, 11 case payment hold decided, 12 case macro run, 13 case override requested, 14 case reopened, 15 case override decided, 16 process task overdue, 17 activation rule matched.")]
        [Key(2)]
        public short EventKindId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The business key of the event, such as the case id.")]
        [Key(3)]
        public string BusinessKey { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 recorded in the process outbox, 2 failed to be recorded, 3 skipped because the case could not be tied to a tenant or was not found.")]
        [Key(4)]
        public short StatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("The process outbox row the event became, when it was recorded.")]
        [Key(5)]
        public long? OutboxId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "Why an emission failed or was skipped, as a short code such as the failure's type name; never error text.")]
        [Key(6)]
        public string ReasonCode { get; set; }

        [Column(Order = 8)]
        [ColumnType("jsonb")]
        [NotNull]
        [ColumnComment(
            "The event: kind, case id, business key, actor, originating process instance and the declared variables, or what was known when it could not be completed.")]
        [DataType(DataType.BinaryJson)]
        [Key(7)]
        public string EventJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(8)]
        public DateTime CreatedDate { get; set; }
    }
}