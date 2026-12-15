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
    [TableComment("One Ask Jooby conversation, owned by a tenant and a user. The messages are in AskJoobyMessage.")]
    [PrimaryKeyConstraint("PK_AskJoobyConversation")]
    [ForeignKeyConstraint("FK_AskJoobyConversation_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"],
        "TenantRegistry", ["Id"])]
    [TableIndex("IX_AskJoobyConversation_Owner_Activity",
    [
        "TenantRegistryId", "(lower(\"CreatedUser\"))",
        "(COALESCE(\"UpdatedDate\", \"CreatedDate\", 'epoch'::timestamp)) DESC", "Id DESC"
    ], Predicate = "(\"Deleted\" = 0 OR \"Deleted\" IS NULL) AND (\"OriginId\" IS NULL OR \"OriginId\" = 1)")]
    [TableIndex("IX_AskJoobyConversation_TenantRegistryId", ["TenantRegistryId"])]
    [TableIndex("IX_AskJoobyConversation_Tenant_Id", ["TenantRegistryId", "Id DESC"])]
    [TableIndex("IX_AskJoobyConversation_Title_Tsv", ["(to_tsvector('english', COALESCE(\"Title\", '')))"],
        Method = "gin")]
    public class AskJoobyConversation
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
        public int? TenantRegistryId { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(2)]
        public Guid? Guid { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(3)]
        public string Title { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(7)]
        public string UpdatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(8)]
        public byte? Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [Key(11)]
        public int? Version { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [ColumnComment(
            "Held by the node that is running a turn on this conversation, and cleared when the turn ends. It is what stops a second message that reaches a different node from starting a competing turn on the same conversation: a node may only start a turn after it has set this column while it was empty or stale, in one conditional update. Null when no turn is running.")]
        [Key(12)]
        public string TurnClaimToken { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When the holder of TurnClaimToken last refreshed its claim, in UTC from the database clock. The holder refreshes it with the turn heartbeat, so a claim more than 30 seconds old belongs to a node that died and may be taken over.")]
        [Key(13)]
        public DateTime? TurnClaimDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "What started the conversation: 1 a person in the Ask Jooby window, 2 the case narrative job, 3 the case triage job, 4 an agent step of a process, 5 a model benchmark run. Null on rows from before it was recorded and treated as 1. Only conversations a person started are listed in that person's Ask Jooby history; the others are found through the conversation search in Administration.")]
        [Key(14)]
        public byte? OriginId { get; set; }
    }
}