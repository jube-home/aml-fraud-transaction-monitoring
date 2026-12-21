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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One row for each email the process task notifier has sent, or tried to send, to one person about one process user task. A row is written before the email is sent, so a restart can never send the same email twice: a task is told about at most once per person per kind. Used only when the ProcessTaskEmail setting is True. Holds no email text and no address.")]
    [PrimaryKeyConstraint("PK_ProcessTaskEmail")]
    [TableIndex("IX_ProcessTaskEmail_CreatedDate", ["CreatedDate"])]
    [TableIndex("UX_ProcessTaskEmail_Tenant_Task_Recipient_Kind",
        ["TenantRegistryId", "EngineTaskId", "RecipientUser", "KindId"], Unique = true)]
    public class ProcessTaskEmail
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
        [NotNull]
        [ColumnComment("The tenant of the task.")]
        [Key(1)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The process engine's identifier of the user task the email was about.")]
        [Key(2)]
        public string EngineTaskId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The Jube user name the email was sent to.")]
        [Key(3)]
        public string RecipientUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Why the email was sent: 1 the task was created for the person or their role, 2 the task became overdue.")]
        [Key(4)]
        public short KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("What happened: 1 sent, 2 the mail server refused or failed and the email is not retried.")]
        [Key(5)]
        public short StatusId { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the notifier claimed the email, in UTC.")]
        [Key(6)]
        public DateTime CreatedDate { get; set; }
    }
}