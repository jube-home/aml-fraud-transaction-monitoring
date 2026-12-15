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
        "Tabular tool results held out of the model's context and addressed by PointerKey. A tool that would otherwise return thousands of rows stores them here and hands the model the pointer instead, which is then read back through the cached data tools. Expires at ExpiresAt.")]
    [PrimaryKeyConstraint("PK_AskJoobyDataCache")]
    [ForeignKeyConstraint("FK_AskJoobyDataCache_AskJoobyConversationId_AskJoobyConversatio", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyDataCache_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyDataCache_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyDataCache_ExpiresAt", ["ExpiresAt"])]
    [TableIndex("IX_AskJoobyDataCache_PointerKey", ["PointerKey"], Unique = true)]
    [TableIndex("IX_AskJoobyDataCache_TenantRegistryId", ["TenantRegistryId"])]
    public class AskJoobyDataCache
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
        [ColumnType("character varying(64)")]
        [NotNull]
        [Key(1)]
        public string PointerKey { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string Label { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [NotNull]
        [Key(6)]
        public string ColumnsJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [Key(7)]
        public int RowCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("jsonb")]
        [NotNull]
        [Key(8)]
        public string DataJson { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? ExpiresAt { get; set; }
    }
}