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
        "An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it. A stop or a steer typed in the chat, or issued from the Ask Jooby conversations page, is written here; the node running the turn polls for its conversation every couple of seconds (and is woken at once over the service change bus where that is available), consumes each row exactly once and acts on it. Chat is not routed with affinity, so this table, not process memory, is the source of truth.")]
    [PrimaryKeyConstraint("PK_AskJoobyTurnCommand")]
    [ForeignKeyConstraint("FK_AskJoobyTurnCommand_AskJoobyConversationId_AskJoobyConversat", ["AskJoobyConversationId"],
        "AskJoobyConversation", ["Id"])]
    [ForeignKeyConstraint("FK_AskJoobyTurnCommand_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"], "AskJoobyRun",
        ["Id"])]
    [TableIndex("IX_AskJoobyTurnCommand_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyTurnCommand_AskJoobyRunId", ["AskJoobyRunId"])]
    [TableIndex("IX_AskJoobyTurnCommand_Pending", ["AskJoobyConversationId", "Id"],
        Predicate = "\"ConsumedDate\" IS NULL")]
    public class AskJoobyTurnCommand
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The conversation whose running turn the command is for. Always known, even before the turn's first run row exists.")]
        [Key(2)]
        public int AskJoobyConversationId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The top level run the command was aimed at, where the issuer knew it. A command aimed at a run that is no longer the running turn is consumed and ignored.")]
        [Key(3)]
        public int? AskJoobyRunId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "1 Stop: finish the turn now from the evidence so far, and a second Stop forces it. 2 Steer: pass Text to the turn's next model call as guidance from the caller.")]
        [Key(4)]
        public short KindId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment(
            "For a steer, the guidance wording that is injected, which for an administrator steering someone else's turn starts by saying it is guidance from an administrator. Null for a stop.")]
        [Key(5)]
        public string Text { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who issued the command.")]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "When a node took the command and acted on it, in UTC. Null until then. The update that sets it is conditional on it still being null, which is what makes a command act exactly once even when two nodes are looking at it.")]
        [Key(8)]
        public DateTime? ConsumedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 always. The column exists for conformity with the rest of the schema; commands are never deleted.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(10)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(11)]
        public string DeletedUser { get; set; }
    }
}