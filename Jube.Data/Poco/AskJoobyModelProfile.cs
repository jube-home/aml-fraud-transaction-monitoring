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
        "One candidate model on one endpoint that the Model Benchmark page can check for compatibility and benchmark against the Ask Jooby golden asks. Platform wide, for the landlord; it holds no tenant data and nothing in it changes how the live platform calls its own models. The api key is held protected in ProtectedApiKey and is never returned.")]
    [PrimaryKeyConstraint("PK_AskJoobyModelProfile")]
    [TableIndex("UX_AskJoobyModelProfile_Guid", ["Guid"], Unique = true)]
    [TableIndex("UX_AskJoobyModelProfile_Name", ["(lower(\"Name\"))"], Unique = true, Predicate = "\"Deleted\" = 0")]
    [TableIndex("UX_AskJoobyModelProfile_Baseline", ["Baseline"], Unique = true,
        Predicate = "\"Baseline\" = 1 AND \"Deleted\" = 0")]
    public class AskJoobyModelProfile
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
        [ColumnComment("The public identity of the profile.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The name the landlord gave the profile, unique among live profiles regardless of case.")]
        [Key(2)]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(2000)")]
        [Nullable]
        [ColumnComment(
            "Optional free text describing what the profile is for, up to 2000 characters. NULL when none was entered.")]
        [Key(3)]
        public string Description { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment(
            "The base address of the OpenAI compatible endpoint, ending at the version segment, for example https://host/v1. It carries no credentials, query or route.")]
        [Key(4)]
        public string Endpoint { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The model name sent to the endpoint.")]
        [Key(5)]
        public string Model { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The api key of the endpoint, encrypted with a key derived from the server secret and bound to this row. Never returned by any operation; NULL when no key has been set.")]
        [Key(6)]
        public string ProtectedApiKey { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Enumeration (ThinkingDialect): 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs. How the request asks the model to think or not.")]
        [Key(7)]
        public short ThinkingDialectId { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when runs of this profile ask the model to reason, otherwise 0.")]
        [Key(8)]
        public short EnableThinking { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("The reasoning effort from 0 to 3 sent when thinking is on and the dialect has an effort.")]
        [Key(9)]
        public short ThinkingEffort { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The sampling temperature from 0 to 2. NULL leaves the choice to the provider.")]
        [Key(10)]
        public double? Temperature { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The most tokens one model reply may hold. NULL uses the platform setting.")]
        [Key(11)]
        public int? MaxOutputTokens { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The context window the operator has configured the server for, in tokens. NULL when not stated.")]
        [Key(12)]
        public int? ContextWindowTokens { get; set; }

        [Column(Order = 14)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (AskJoobyModelMemoryTier): 1 CpuOnly, 2 Gpu8, 3 Gpu16, 4 Gpu24, 5 Larger, 6 Hosted. The graphics memory the model needs when run locally.")]
        [Key(13)]
        public short MemoryTierId { get; set; }

        [Column(Order = 15)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The size of the model in billions of parameters, used to order models within a tier. NULL when unknown.")]
        [Key(14)]
        public double? ParameterBillions { get; set; }

        [Column(Order = 16)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The price of a million input tokens, used to cost a run. NULL when unknown.")]
        [Key(15)]
        public double? InputPricePerMillion { get; set; }

        [Column(Order = 17)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("The price of a million output tokens, used to cost a run. NULL when unknown.")]
        [Key(16)]
        public double? OutputPricePerMillion { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "1 when prompts sent to this endpoint leave the organisation, which drives the wording of the confirmation before a run.")]
        [Key(17)]
        public short ThirdParty { get; set; }

        [Column(Order = 19)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 for the profile every comparison is measured against. At most one live profile has 1.")]
        [Key(18)]
        public short Baseline { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("1 when the profile can be run, 0 when it has been switched off.")]
        [Key(19)]
        public short Active { get; set; }

        [Column(Order = 21)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The number of the latest change made to the profile.")]
        [Key(20)]
        public int Version { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the profile was created.")]
        [Key(21)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who created the profile.")]
        [Key(22)]
        public string CreatedUser { get; set; }

        [Column(Order = 24)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the profile was last changed.")]
        [Key(23)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 25)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The landlord user who last changed the profile.")]
        [Key(24)]
        public string UpdatedUser { get; set; }

        [Column(Order = 26)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the profile has been logically deleted, otherwise 0.")]
        [Key(25)]
        public short Deleted { get; set; }

        [Column(Order = 27)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the profile was logically deleted.")]
        [Key(26)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 28)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the profile.")]
        [Key(27)]
        public string DeletedUser { get; set; }

        [Column(Order = 29)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when runs of this profile ask the model to reason on the first call only, the one that writes the plan, at the effort set for the profile, otherwise 0. Has no effect when reasoning is on for every call.")]
        [Key(28)]
        public short PlanningCallThinking { get; set; }
    }
}