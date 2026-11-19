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

using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026111909000000)]
    public class AddAskJoobyTurnControl : Migration
    {
        public override void Up()
        {
            AddRunColumns();
            AddConversationClaim();
            CreateTurnEventTable();
            CreateTurnCommandTable();
            DescribeStopReasons();
        }

        public override void Down()
        {
        }

        private void AddRunColumns()
        {
            Alter.Table("AskJoobyRun")
                .AddColumn("LastActivityDate").AsDateTime().Nullable()
                .AddColumn("StopRequestedDate").AsDateTime().Nullable()
                .AddColumn("StopRequestedUser").AsString(255).Nullable()
                .AddColumn("HealthFlags").AsInt32().Nullable();

            Execute.Sql("CREATE INDEX \"IX_AskJoobyRun_Root_LastActivityDate\" ON public.\"AskJoobyRun\" "
                        + "(\"LastActivityDate\") WHERE \"ParentAskJoobyRunId\" IS NULL AND \"StatusId\" = 1");

            Comment("AskJoobyRun", "LastActivityDate",
                "The heartbeat of a live turn, in UTC from the database clock. The node running the turn writes it about every 10 seconds on the top level run for as long as the turn is alive, so a turn whose heartbeat is more than 30 seconds old belongs to a node that has died and is shown as abandoned. Null on a delegated child run and on turns from before the heartbeat existed, where the creation date stands in for it.");

            Comment("AskJoobyRun", "StopRequestedDate",
                "When someone asked for this turn to be stopped, in UTC. Set once, by the first request, on the top level run. The stop itself is carried by a row in AskJoobyTurnCommand that the node running the turn consumes, so this column records that a stop was requested, not that it has taken effect; StopReasonId records how the turn actually ended.");

            Comment("AskJoobyRun", "StopRequestedUser",
                "The user who first asked for this turn to be stopped: the person who started it, or an administrator holding the control permission.");

            Comment("AskJoobyRun", "HealthFlags",
                "A bitmask of the health badges the turn earned, written once when the turn ends: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback. Only the top level run carries it. Null while the turn is live and for turns from before it was recorded, where the monitor works the badges out from the turn's rows instead.");
        }

        private void AddConversationClaim()
        {
            Alter.Table("AskJoobyConversation")
                .AddColumn("TurnClaimToken").AsString(32).Nullable()
                .AddColumn("TurnClaimDate").AsDateTime().Nullable();

            Comment("AskJoobyConversation", "TurnClaimToken",
                "Held by the node that is running a turn on this conversation, and cleared when the turn ends. It is what stops a second message that reaches a different node from starting a competing turn on the same conversation: a node may only start a turn after it has set this column while it was empty or stale, in one conditional update. Null when no turn is running.");

            Comment("AskJoobyConversation", "TurnClaimDate",
                "When the holder of TurnClaimToken last refreshed its claim, in UTC from the database clock. The holder refreshes it with the turn heartbeat, so a claim more than 30 seconds old belongs to a node that died and may be taken over.");
        }

        private void CreateTurnEventTable()
        {
            Create.Table("AskJoobyTurnEvent")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("AskJoobyRunId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("DetailJson").AsString(int.MaxValue).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobyTurnEvent_AskJoobyRunId_AskJoobyRun_Id")
                .FromTable("AskJoobyTurnEvent").ForeignColumn("AskJoobyRunId")
                .ToTable("AskJoobyRun").PrimaryColumn("Id");

            Create.Index("IX_AskJoobyTurnEvent_AskJoobyRunId").OnTable("AskJoobyTurnEvent")
                .OnColumn("AskJoobyRunId").Ascending()
                .OnColumn("Id").Ascending();

            Comment("AskJoobyTurnEvent",
                "The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence. One row per event, on the top level run of the turn, in the order they happened. The path view and the health badges of the runs monitor read it, so a stop or a steer can be seen in the order it landed among the tool calls. Nothing is ever deleted.");

            Comment("AskJoobyTurnEvent", "AskJoobyRunId",
                "The top level run of the turn the event belongs to.");

            Comment("AskJoobyTurnEvent", "KindId",
                "What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer, 5 DriftDetected, 6 DriftSteer, 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume, 13 UserFlag. Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear.");

            Comment("AskJoobyTurnEvent", "DetailJson",
                "A small JSON object describing the event, such as who asked for a stop and whether it was graceful or forced, or which limit a wrap up answered. It never holds customer data or the text of a steer, which is in the conversation transcript.");

            Comment("AskJoobyTurnEvent", "CreatedUser",
                "The user the event is attributed to: the person who stopped or steered, or the user the turn ran for when the system raised it.");

            Comment("AskJoobyTurnEvent", "Deleted",
                "0 always. The column exists for conformity with the rest of the schema; events are never deleted.");
        }

        private void CreateTurnCommandTable()
        {
            Create.Table("AskJoobyTurnCommand")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("AskJoobyConversationId").AsInt32().NotNullable()
                .WithColumn("AskJoobyRunId").AsInt32().Nullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Text").AsString(4000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("ConsumedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobyTurnCommand_AskJoobyConversationId_AskJoobyConversation_Id")
                .FromTable("AskJoobyTurnCommand").ForeignColumn("AskJoobyConversationId")
                .ToTable("AskJoobyConversation").PrimaryColumn("Id");

            Create.ForeignKey("FK_AskJoobyTurnCommand_AskJoobyRunId_AskJoobyRun_Id")
                .FromTable("AskJoobyTurnCommand").ForeignColumn("AskJoobyRunId")
                .ToTable("AskJoobyRun").PrimaryColumn("Id");

            Execute.Sql("CREATE INDEX \"IX_AskJoobyTurnCommand_Pending\" ON public.\"AskJoobyTurnCommand\" "
                        + "(\"AskJoobyConversationId\", \"Id\") WHERE \"ConsumedDate\" IS NULL");

            Comment("AskJoobyTurnCommand",
                "An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it. A stop or a steer typed in the chat, or issued from the runs monitor, is written here; the node running the turn polls for its conversation every couple of seconds (and is woken at once over the service change bus where that is available), consumes each row exactly once and acts on it. Chat is not routed with affinity, so this table, not process memory, is the source of truth.");

            Comment("AskJoobyTurnCommand", "AskJoobyConversationId",
                "The conversation whose running turn the command is for. Always known, even before the turn's first run row exists.");

            Comment("AskJoobyTurnCommand", "AskJoobyRunId",
                "The top level run the command was aimed at, where the issuer knew it. A command aimed at a run that is no longer the running turn is consumed and ignored.");

            Comment("AskJoobyTurnCommand", "KindId",
                "1 Stop: finish the turn now from the evidence so far, and a second Stop forces it. 2 Steer: pass Text to the turn's next model call as guidance from the caller.");

            Comment("AskJoobyTurnCommand", "Text",
                "For a steer, the guidance wording that is injected, which for an administrator steering someone else's turn starts by saying it is guidance from an administrator. Null for a stop.");

            Comment("AskJoobyTurnCommand", "CreatedUser",
                "The user who issued the command.");

            Comment("AskJoobyTurnCommand", "ConsumedDate",
                "When a node took the command and acted on it, in UTC. Null until then. The update that sets it is conditional on it still being null, which is what makes a command act exactly once even when two nodes are looking at it.");

            Comment("AskJoobyTurnCommand", "Deleted",
                "0 always. The column exists for conformity with the rest of the schema; commands are never deleted.");
        }

        private void DescribeStopReasons()
        {
            Comment("AskJoobyRun", "StopReasonId",
                "Why the turn ended, on the top level run only. 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped (someone pressed Stop and the turn answered from the evidence it had), 17 Abandoned (the node running the turn stopped heartbeating and the turn was closed by the sweep). Null on delegated runs and on turns recorded before reasons existed.");
        }

        private void Comment(string table, string text)
        {
            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{text.Replace("'", "''")}'");
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
