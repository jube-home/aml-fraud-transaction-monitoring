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

using Jube.Data.Repository.Models;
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
        "One execution of Advanced Analytics training, claimed by a server and heartbeating while it works. Arguments and InputPointer say what it was asked to do and where its data came from, Status and Progress say how far it got, and Error says why it stopped if it did.")]
    [PrimaryKeyConstraint("PK_AdvancedAnalyticsTrainingRun")]
    [UniqueConstraint("UQ_AdvancedAnalyticsTrainingRun_Guid", ["Guid"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsTrainingRun_Instance", ["AskJoobyAnalyticsInstanceId"],
        "AskJoobyAnalyticsInstance", ["Id"])]
    [ForeignKeyConstraint("FK_AdvancedAnalyticsTrainingRun_TenantRegistry", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_AdvancedAnalyticsTrainingRun_Active", ["TenantRegistryId", "HeartbeatDate"],
        Predicate = "\"StatusId\" IN (2, 5) AND \"Deleted\" = 0")]
    [TableIndex("IX_AdvancedAnalyticsTrainingRun_Pending", ["CreatedDate", "Id"],
        Predicate = "\"StatusId\" = 1 AND \"Deleted\" = 0")]
    [TableIndex("IX_AdvancedAnalyticsTrainingRun_Tenant_Instance", ["TenantRegistryId", "AskJoobyAnalyticsInstanceId"])]
    [TableIndex("IX_AdvancedAnalyticsTrainingRun_Tenant_Started", ["TenantRegistryId", "StartedDate DESC"])]
    [TableIndex("IX_AdvancedAnalyticsTrainingRun_Tenant_Status", ["TenantRegistryId", "StatusId"])]
    public class AdvancedAnalyticsTrainingRun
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
        [Key(3)]
        public int AskJoobyAnalyticsInstanceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string UserName { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [Key(5)]
        public AdvancedAnalyticsKind KindId { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [Key(6)]
        public AdvancedAnalyticsJobMode JobMode { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [Key(7)]
        public AdvancedAnalyticsStatus StatusId { get; set; }

        [Column(Order = 9)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(8)]
        public string Arguments { get; set; }

        [Column(Order = 10)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(9)]
        public Guid? InputPointer { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(10)]
        public long? Seed { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(11)]
        public double Progress { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(12)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [Key(16)]
        public string Error { get; set; }

        [Column(Order = 18)]
        [ColumnType("text")]
        [Nullable]
        [Key(17)]
        public string CreatedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(18)]
        public byte Deleted { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(19)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("text")]
        [Nullable]
        [Key(20)]
        public string DeletedUser { get; set; }

        [Column(Order = 23)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(21)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 24)]
        [ColumnType("text")]
        [Nullable]
        [Key(22)]
        public string ClaimedBy { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(23)]
        public DateTime? ClaimedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(24)]
        public AdvancedAnalyticsModelKind? ModelKindId { get; set; }
    }
}