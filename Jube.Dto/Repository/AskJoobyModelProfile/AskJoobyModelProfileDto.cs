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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.AskJoobyModelProfile
{
    [FormEndpoint("AskJoobyModelProfile")]
    [FormKeys(Id = nameof(Id), NaturalKey = nameof(Name))]
    [FormGroup("Identity", Order = 10)]
    [FormGroup("Endpoint", Order = 20)]
    [FormGroup("Reasoning", Order = 30)]
    [FormGroup("Capacity", Order = 40)]
    [FormGroup("Pricing", Order = 50)]
    [FormGroup("Audit", Order = 90)]
    [MessagePackObject]
    public class AskJoobyModelProfileDto
    {
        [Description("Server-assigned row identifier. Read-only.")]
        [FormField(Group = "Audit", Order = 10, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(0)]
        public int Id { get; set; }

        [Description("Public identity of the model profile, stable across environments. Server-assigned. Read-only.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Description(
            "Name of the model profile, unique across the installation without regard to case. Up to 200 characters.")]
        [FormField(Group = "Identity", Order = 10, Placeholder = "e.g. Qwen 14B on a 16 GB card")]
        [ListColumn(Order = 10, Title = "Name")]
        [Key(2)]
        public string? Name { get; set; }

        [Description(
            "Optional free-text description of what this candidate model and endpoint are for. Returned to Ask Jooby tools. Up to 2000 characters.")]
        [FormField(Group = "Identity", Order = 20, Widget = "textarea")]
        [Key(3)]
        public string? Description { get; set; }

        [Description(
            "Base address of the OpenAI compatible endpoint, ending at the version segment, for example https://openrouter.ai/api/v1 or http://127.0.0.1:11434/v1. It must be an absolute http or https address with no embedded credentials and no query, and must not end in a route such as /chat/completions. Up to 500 characters.")]
        [FormField(Group = "Endpoint", Order = 10, Placeholder = "https://host/v1",
            Help = "Ends at the version segment. The route is added by the client.")]
        [Key(4)]
        public string? Endpoint { get; set; }

        [Description("The model name sent to the endpoint, exactly as the endpoint knows it. Up to 200 characters.")]
        [FormField(Group = "Endpoint", Order = 20)]
        [ListColumn(Order = 20, Title = "Model")]
        [Key(5)]
        public string? Model { get; set; }

        [Description(
            "True when a key is stored for this profile. Server-assigned. The key itself is never returned and is set through its own operation.")]
        [FormField(Group = "Endpoint", Order = 30, ReadOnly = true, Widget = "switch")]
        [ListColumn(Order = 60, Title = "Key set")]
        [Key(6)]
        public bool ApiKeySet { get; set; }

        [Description(
            "True when prompts sent to the endpoint leave the organisation. Drives the wording of the confirmation shown before a run.")]
        [FormField(Group = "Endpoint", Order = 40, Widget = "switch",
            Help = "Switch off only for a server inside the organisation.")]
        [NewDefault(true)]
        [Key(7)]
        public bool ThirdParty { get; set; }

        [Description(
            "How reasoning is switched on and off in a request to this endpoint: 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs.")]
        [FormField(Group = "Reasoning", Order = 10, Widget = "select",
            Help = "The compatibility check names the dialect that works when the one chosen is refused.")]
        [Options(typeof(AskJoobyModelThinkingDialect))]
        [NewDefault(1)]
        [ListColumn(Order = 70, Title = "Dialect")]
        [Key(8)]
        public int ThinkingDialectId { get; set; }

        [Description("True when runs of this profile ask the model to reason before it answers.")]
        [FormField(Group = "Reasoning", Order = 20, Widget = "switch")]
        [NewDefault(false)]
        [Key(9)]
        public bool EnableThinking { get; set; }

        [Description(
            "How much reasoning is asked for when thinking is on, from 0 to 3. For most endpoints 0 is low, 1 is medium, 2 is high and 3 is high; for DeepSeek 0 is low, 1 is high, 2 is xhigh and 3 is max.")]
        [FormField(Group = "Reasoning", Order = 30)]
        [NewDefault(1)]
        [Key(10)]
        public int ThinkingEffort { get; set; }

        [Description("Sampling temperature from 0 to 2. Empty leaves the endpoint default.")]
        [FormField(Group = "Reasoning", Order = 40)]
        [Key(11)]
        public double? Temperature { get; set; }

        [Description(
            "The most tokens the model may write in one reply, from 256 to 200000. Empty uses the platform setting.")]
        [FormField(Group = "Capacity", Order = 10)]
        [Key(12)]
        public int? MaxOutputTokens { get; set; }

        [Description(
            "The context window the model server is configured for, in tokens (num_ctx or ctx-size on a local server). The compatibility check measures the platform prompt against it.")]
        [FormField(Group = "Capacity", Order = 20,
            Help = "What the server was started with, not the model card maximum.")]
        [Key(13)]
        public int? ContextWindowTokens { get; set; }

        [Description(
            "The memory the model needs when run locally: 1 CPU only, 2 8 GB, 3 16 GB, 4 24 GB, 5 larger, 6 hosted.")]
        [FormField(Group = "Capacity", Order = 30, Widget = "select")]
        [Options(typeof(AskJoobyModelMemoryTier))]
        [NewDefault(6)]
        [ListColumn(Order = 30, Title = "Memory")]
        [Key(14)]
        public int MemoryTierId { get; set; }

        [Description("Model size in billions of parameters, used to order the smallest model within a tier.")]
        [FormField(Group = "Capacity", Order = 40)]
        [Key(15)]
        public double? ParameterBillions { get; set; }

        [Description(
            "Price of one million input tokens, in the currency of the reader. Empty when the model is not charged for.")]
        [FormField(Group = "Pricing", Order = 10)]
        [Key(16)]
        public double? InputPricePerMillion { get; set; }

        [Description(
            "Price of one million output tokens, in the currency of the reader. Empty when the model is not charged for.")]
        [FormField(Group = "Pricing", Order = 20)]
        [Key(17)]
        public double? OutputPricePerMillion { get; set; }

        [Description("True for the one profile that results are compared with. At most one profile is the baseline.")]
        [FormField(Group = "Identity", Order = 30, Widget = "switch")]
        [NewDefault(false)]
        [ListColumn(Order = 40, Title = "Baseline")]
        [Key(18)]
        public bool Baseline { get; set; }

        [Description("True when the profile can be run.")]
        [FormField(Group = "Identity", Order = 40, Widget = "switch")]
        [NewDefault(true)]
        [ListColumn(Order = 50, Title = "Active")]
        [Key(19)]
        public bool Active { get; set; }

        [Description("Version of this profile, raised on every change. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 15, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(20)]
        public int Version { get; set; }

        [Description("Timestamp (UTC) the profile was created. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 20, ReadOnly = true, Widget = "date")]
        [ListColumn(Hidden = true)]
        [Key(21)]
        public DateTimeOffset? CreatedDate { get; set; }

        [Description("User who created the profile. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 30, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(22)]
        public string? CreatedUser { get; set; }

        [Description("Timestamp (UTC) the profile was last changed. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 40, ReadOnly = true, Widget = "date")]
        [ListColumn(Hidden = true)]
        [Key(23)]
        public DateTimeOffset? UpdatedDate { get; set; }

        [Description("User who last changed the profile. Server-assigned. Read-only.")]
        [FormField(Group = "Audit", Order = 50, ReadOnly = true)]
        [ListColumn(Hidden = true)]
        [Key(24)]
        public string? UpdatedUser { get; set; }

        [Description(
            "True when only the first model call of a run, the one that writes the plan, is asked to reason, at the effort above. It has no effect when reasoning is on for every call.")]
        [FormField(Group = "Reasoning", Order = 25, Widget = "switch")]
        [NewDefault(false)]
        [ListColumn(Hidden = true)]
        [Key(25)]
        public bool PlanningCallThinking { get; set; }
    }
}