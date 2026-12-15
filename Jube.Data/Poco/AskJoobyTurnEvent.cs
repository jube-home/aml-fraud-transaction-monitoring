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
        "The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence. One row per event, on the top level run of the turn, in the order they happened. The path view and the health badges of the Ask Jooby conversations page read it, so a stop or a steer can be seen in the order it landed among the tool calls. Nothing is ever deleted.")]
    [PrimaryKeyConstraint("PK_AskJoobyTurnEvent")]
    [ForeignKeyConstraint("FK_AskJoobyTurnEvent_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"], "AskJoobyRun",
        ["Id"])]
    [TableIndex("IX_AskJoobyTurnEvent_AskJoobyRunId", ["AskJoobyRunId", "Id"])]
    public class AskJoobyTurnEvent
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
        [ColumnComment("The top level run of the turn the event belongs to.")]
        [Key(2)]
        public int AskJoobyRunId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer (the turn was told once it was close to a limit), 5 DriftDetected (the drift detector saw a signal that the turn had moved away from the request), 6 DriftSteer (the turn was reminded of the request and the step it was on), 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume (this turn was started by the Continue action and picked up the plan and evidence digest of an earlier turn that ended early), 13 UserFlag (the person who asked flagged the answer as not what they asked), 14 CompactionFailed, 15 Compacted, 16 OnTaskVerdict (the validation pass judged whether the answer addressed the request: yes, partial or no, with the plan steps it found unaddressed when a plan existed). Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear. 14 and 15 are raised after the turn has ended, when the conversation grew long enough to be summarised: 15 says it was summarised and how many messages were kept word for word, 14 says the attempt failed or timed out and the conversation was left as it was. 5 and 6 carry the signals that fired: OffPlanSpawns, PlanStalled, NoNewEvidence and NoPlan. 13 is raised after the turn has ended, when the person flags the answer.")]
        [Key(3)]
        public short KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "A small JSON object describing the event, such as who asked for a stop and whether it was graceful or forced, or which limit a wrap up answered. It never holds customer data or the text of a steer, which is in the conversation transcript.")]
        [Key(4)]
        public string DetailJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The user the event is attributed to: the person who stopped or steered, or the user the turn ran for when the system raised it.")]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 always. The column exists for conformity with the rest of the schema; events are never deleted.")]
        [Key(7)]
        public byte Deleted { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(9)]
        public string DeletedUser { get; set; }
    }
}