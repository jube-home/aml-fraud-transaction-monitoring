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
        "One queued, running or finished compatibility check or benchmark run of a model profile. Platform wide, for the landlord; the run uses the demonstration tenant and changes nothing in the live platform. The profile values are copied onto the row so a later edit of the profile does not rewrite history.")]
    [PrimaryKeyConstraint("PK_AskJoobyBenchmarkInstance")]
    [ForeignKeyConstraint("FK_AskJoobyBenchmarkInstance_AskJoobyModelProfile", ["AskJoobyModelProfileId"],
        "AskJoobyModelProfile", ["Id"])]
    [TableIndex("IX_AskJoobyBenchmarkInstance_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_AskJoobyBenchmarkInstance_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_AskJoobyBenchmarkInstance_StatusId_CreatedDate", ["StatusId", "CreatedDate"])]
    [TableIndex("IX_AskJoobyBenchmarkInstance_AskJoobyModelProfileId", ["AskJoobyModelProfileId"])]
    public class AskJoobyBenchmarkInstance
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
        [ColumnComment("The public identity of the run.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The profile run, matching AskJoobyModelProfile.Id.")]
        [Key(2)]
        public int AskJoobyModelProfileId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (AskJoobyBenchmarkKind): 1 Compatibility, 2 Benchmark, 3 Load sweep.")]
        [Key(3)]
        public short KindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (AskJoobyBenchmarkStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.")]
        [Key(4)]
        public short StatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the user has asked the run to stop.")]
        [Key(5)]
        public short? CancelRequested { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (AskJoobyBenchmarkStopCause): 1 Completed, 2 BudgetExhausted, 3 Cancelled, 4 EndpointUnavailable, 5 Stale, 6 Shutdown, 7 Failed. Null until the run ends.")]
        [Key(6)]
        public short? StopCauseId { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (AskJoobyBenchmarkError): 1 EndpointUnavailable, 2 Unauthorised, 3 HostBlocked, 4 ResolvesToBlockedAddress, 5 HostNotResolved, 6 RedirectRefused, 7 KeyUnreadable, 8 DemonstrationDataMissing, 9 StarterNotInDemonstrationTenant, 10 ProfileDeleted, 11 Stale, 12 Unexpected, 13 BuildChanged. Never text from a provider or the database.")]
        [Key(7)]
        public short? ErrorCodeId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The model name, copied from the profile when the run was asked for.")]
        [Key(8)]
        public string Model { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The host of the endpoint, copied from the profile; no path and no query.")]
        [Key(9)]
        public string EndpointHost { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Enumeration (ThinkingDialect), copied from the profile: 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs.")]
        [Key(10)]
        public short ThinkingDialectId { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the run asked the model to reason, copied from the profile.")]
        [Key(11)]
        public short EnableThinking { get; set; }

        [Column(Order = 13)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("The reasoning effort, copied from the profile.")]
        [Key(12)]
        public short ThinkingEffort { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The sampling temperature, copied from the profile.")]
        [Key(13)]
        public double? Temperature { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The most tokens one reply may hold, copied from the profile.")]
        [Key(14)]
        public int? MaxOutputTokens { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("How many times each ask is run, from 1 up to the platform limit.")]
        [Key(15)]
        public short Repeats { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment(
            "Comma separated capability area ids (AskJoobyCapabilityArea) the run is limited to. NULL runs every area.")]
        [Key(16)]
        public string AreaIds { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment("Comma separated ask ids the run is limited to. NULL runs every ask.")]
        [Key(17)]
        public string AskIds { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The most asks, counting repeats, the run was allowed to execute.")]
        [Key(18)]
        public int MaxAsks { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The most tokens the run was allowed to spend.")]
        [Key(19)]
        public long MaxTokens { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many asks the run set out to execute.")]
        [Key(20)]
        public int AsksTotal { get; set; }

        [Column(Order = 22)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many asks have been executed.")]
        [Key(21)]
        public int AsksDone { get; set; }

        [Column(Order = 23)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many executed asks passed.")]
        [Key(22)]
        public int AsksPassed { get; set; }

        [Column(Order = 24)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many asks ended in a provider error and so are not data.")]
        [Key(23)]
        public int AsksErrored { get; set; }

        [Column(Order = 25)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many compatibility probes the run set out to execute.")]
        [Key(24)]
        public int ProbesTotal { get; set; }

        [Column(Order = 26)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many probes passed.")]
        [Key(25)]
        public int ProbesPassed { get; set; }

        [Column(Order = 27)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many probes ended with a warning.")]
        [Key(26)]
        public int ProbesWarned { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many probes failed.")]
        [Key(27)]
        public int ProbesFailed { get; set; }

        [Column(Order = 29)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The input tokens the run has spent.")]
        [Key(28)]
        public long InputTokens { get; set; }

        [Column(Order = 30)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The output tokens the run has spent.")]
        [Key(29)]
        public long OutputTokens { get; set; }

        [Column(Order = 31)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment("SHA-256 of the golden ask corpus the run used, so runs on the same corpus can be compared.")]
        [Key(30)]
        public string CorpusHash { get; set; }

        [Column(Order = 32)]
        [ColumnType("character varying(40)")]
        [Nullable]
        [ColumnComment("The documentation corpus build the run was measured against.")]
        [Key(31)]
        public string RagBuild { get; set; }

        [Column(Order = 33)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The stamp of the Ask Jooby settings snapshot the run used.")]
        [Key(32)]
        public string SettingsStamp { get; set; }

        [Column(Order = 34)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The share of the run completed, from 0 to 1.")]
        [Key(33)]
        public double Progress { get; set; }

        [Column(Order = 35)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment(
            "The landlord user who confirmed that prompts and demonstration data may be sent to the endpoint.")]
        [Key(34)]
        public string EgressConfirmedUser { get; set; }

        [Column(Order = 36)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When that confirmation was made.")]
        [Key(35)]
        public DateTime EgressConfirmedDate { get; set; }

        [Column(Order = 37)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who asked for the run.")]
        [Key(36)]
        public string CreatedUser { get; set; }

        [Column(Order = 38)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the run was asked for.")]
        [Key(37)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 39)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When a node began the run. Null while it is pending.")]
        [Key(38)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 40)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the run ended. Null until then.")]
        [Key(39)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 41)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.")]
        [Key(40)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 42)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The node that claimed the run.")]
        [Key(41)]
        public string ClaimedBy { get; set; }

        [Column(Order = 43)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the run has been logically deleted, otherwise 0.")]
        [Key(42)]
        public short Deleted { get; set; }

        [Column(Order = 44)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the run was logically deleted.")]
        [Key(43)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 45)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the run.")]
        [Key(44)]
        public string DeletedUser { get; set; }

        [Column(Order = 46)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when only the first model call of the run, the one that writes the plan, was asked to reason, copied from the profile.")]
        [Key(45)]
        public short PlanningCallThinking { get; set; }

        [Column(Order = 47)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The most requests a load sweep holds in flight at once. 0 for every other kind of run.")]
        [Key(46)]
        public short LoadMaxConcurrency { get; set; }

        [Column(Order = 48)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The approximate prompt size, in tokens, of each request of a load sweep. 0 for every other kind of run.")]
        [Key(47)]
        public int LoadPromptTokens { get; set; }
    }
}