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
        "An in-app notification for one user. Persisted by the platform (for example when a case breaches a service level) and read by the notification bell. A user only ever reads their own rows.")]
    [PrimaryKeyConstraint("PK_UserNotification")]
    [TableIndex("IX_UserNotification_CreatedDate", ["CreatedDate"],
        Predicate = "\"ResolvedDate\" IS NOT NULL OR \"DismissedDate\" IS NOT NULL")]
    [TableIndex("IX_UserNotification_Dedupe", ["TenantRegistryId", "RecipientUser", "DedupeKey"], Unique = true,
        Predicate = "\"ResolvedDate\" IS NULL AND \"DismissedDate\" IS NULL")]
    [TableIndex("IX_UserNotification_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_UserNotification_Recipient",
        ["TenantRegistryId", "RecipientUser", "ResolvedDate", "DismissedDate"])]
    public class UserNotification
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
        [ColumnComment("The identifier the client uses; the database id never leaves the server.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user name the notification is for, matching UserRegistry.Name and Case.LockedUser.")]
        [Key(3)]
        public string RecipientUser { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (NotificationKind) of what happened: 1 Case service level breached, 2 Sanction rescreen hits, 3 Case digest, 4 Model drift, 5 Entity risk review due, 6 Case report awaiting approval, 7 Case report decided, 8 Case report feedback, 9 Process task waiting, 10 Decision settled, 11 Process task overdue, 12 Case taken over, 13 Sanction exemption awaiting approval, 14 Model governance reviews overdue.")]
        [Key(4)]
        public short KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (NotificationPriority): 1 Low, 2 Normal, 3 High.")]
        [Key(5)]
        public short PriorityId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The case the notification is about, when it is about one. Rows for a case the recipient can no longer see are not returned.")]
        [Key(6)]
        public int? CaseId { get; set; }

        [Column(DataType = DataType.BinaryJson, Order = 8)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment(
            "Structured facts the client renders into text, for example the service level dimension. The server stores no prose.")]
        [Key(7)]
        public string ArgumentsJson { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user who caused the notification, null when the platform did.")]
        [Key(8)]
        public string ActorUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment(
            "Makes publishing idempotent: only one unresolved, undismissed row per recipient and key exists.")]
        [Key(9)]
        public string DedupeKey { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(10)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the recipient opened the notification. Null while unread.")]
        [Key(11)]
        public DateTime? ReadDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the notification stopped being relevant. Resolved rows drop out of the active list.")]
        [Key(12)]
        public DateTime? ResolvedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the recipient cleared the notification.")]
        [Key(13)]
        public DateTime? DismissedDate { get; set; }
    }
}