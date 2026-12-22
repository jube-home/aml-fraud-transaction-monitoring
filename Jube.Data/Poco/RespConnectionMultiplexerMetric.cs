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
        "A detailed sample of one StackExchange.Redis multiplexer: outstanding work, completion counts and socket state on both the interactive and subscription connections. This is where a Redis timeout is diagnosed rather than merely observed.")]
    [PrimaryKeyConstraint("PK_RespConnectionMultiplexerMetric")]
    [TableIndex("IX_RespConnectionMultiplexerMetric_ClientName_Trgm", ["(lower(\"ClientName\")) gin_trgm_ops"],
        Method = "gin")]
    [TableIndex("IX_RespConnectionMultiplexerMetric_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_RespConnectionMultiplexerMetric_Instance_Trgm", ["(lower(\"Instance\")) gin_trgm_ops"],
        Method = "gin")]
    public class RespConnectionMultiplexerMetric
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(2)]
        public string Instance { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string ClientName { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? TimeoutMilliseconds { get; set; }

        [Column(Order = 6)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(5)]
        public bool? IsConnected { get; set; }

        [Column(Order = 7)]
        [ColumnType("boolean")]
        [Nullable]
        [Key(6)]
        public bool? IsConnecting { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? EndPointCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? ConnectedEndPointCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? TotalOperationCount { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [Key(10)]
        public int? TotalOutstanding { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? InteractivePendingUnsentItems { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [Key(12)]
        public int? InteractiveSentItemsAwaitingResponse { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [Nullable]
        [Key(13)]
        public int? InteractiveResponsesAwaitingAsyncCompletion { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(14)]
        public int? InteractiveTotalOutstanding { get; set; }

        [Column(Order = 16)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(15)]
        public long? InteractiveCompletedAsynchronously { get; set; }

        [Column(Order = 17)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(16)]
        public long? InteractiveCompletedSynchronously { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(17)]
        public long? InteractiveFailedAsynchronously { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(18)]
        public long? InteractiveNonPreferredEndpointCount { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(19)]
        public long? InteractiveSocketCount { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [Nullable]
        [Key(20)]
        public int? InteractiveWriterCount { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [Nullable]
        [Key(21)]
        public int? SubscriptionPendingUnsentItems { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [Nullable]
        [Key(22)]
        public int? SubscriptionSentItemsAwaitingResponse { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [Nullable]
        [Key(23)]
        public int? SubscriptionResponsesAwaitingAsyncCompletion { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [Nullable]
        [Key(24)]
        public int? SubscriptionTotalOutstanding { get; set; }

        [Column(Order = 26)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(25)]
        public long? SubscriptionCompletedAsynchronously { get; set; }

        [Column(Order = 27)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(26)]
        public long? SubscriptionCompletedSynchronously { get; set; }

        [Column(Order = 28)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(27)]
        public long? SubscriptionFailedAsynchronously { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(28)]
        public long? SubscriptionSocketCount { get; set; }

        [Column(Order = 30)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(29)]
        public long? SubscriptionCount { get; set; }

        [Column(Order = 31)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(30)]
        public long? ConnectionFailedCount { get; set; }

        [Column(Order = 32)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(31)]
        public long? ConnectionRestoredCount { get; set; }

        [Column(Order = 33)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(32)]
        public long? ErrorMessageCount { get; set; }

        [Column(Order = 34)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(33)]
        public long? InternalErrorCount { get; set; }

        [Column(Order = 35)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(34)]
        public long? ConfigurationChangedCount { get; set; }

        [Column(Order = 36)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(35)]
        public long? ConfigurationChangedBroadcastCount { get; set; }
    }
}