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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Query.AskJoobyConversationSearch
{
    [MessagePackObject]
    public class AskJoobyConversationSearchRowDto
    {
        [Description("The conversation.")]
        [Key(0)]
        public int Id { get; set; }

        [Description("Globally addressable identifier of the conversation.")]
        [Key(1)]
        public Guid? Guid { get; set; }

        [Description(
            "The title of the conversation, or null when it never got one or the caller may not read conversations.")]
        [Key(2)]
        public string? Title { get; set; }

        [Description(
            "The identity the conversation belongs to: the user who started it, or AskJooby for a conversation started by a job.")]
        [Key(3)]
        public string? CreatedUser { get; set; }

        [Description("What started the conversation: User, CaseNarrative, CaseTriage or ProcessStep.")]
        [Key(4)]
        public string Origin { get; set; } = string.Empty;

        [Description("When the conversation started, in UTC.")]
        [Key(5)]
        public DateTime? CreatedDate { get; set; }

        [Description("When the conversation last had a message, in UTC.")]
        [Key(6)]
        public DateTime? LastActivityDate { get; set; }

        [Description("True when the owner deleted the conversation. It stays searchable here.")]
        [Key(7)]
        public bool Deleted { get; set; }

        [Description("When it was deleted, in UTC.")]
        [Key(8)]
        public DateTime? DeletedDate { get; set; }

        [Description("Who deleted it.")]
        [Key(9)]
        public string? DeletedUser { get; set; }

        [Description("How many messages were exchanged, questions and answers together.")]
        [Key(10)]
        public int Messages { get; set; }

        [Description("How many runs were run.")]
        [Key(11)]
        public int Turns { get; set; }

        [Description("True when the owner marked an answer as not what was asked.")]
        [Key(12)]
        public bool Flagged { get; set; }

        [Description("True when a guard refused something in the conversation.")]
        [Key(13)]
        public bool GuardRejected { get; set; }

        [Description(
            "A short piece of the conversation: the words around the first match when text was searched for, with each match between [[ and ]], otherwise the start of the first question.")]
        [Key(14)]
        public string? Excerpt { get; set; }

        [Description("The case the conversation was about, for a case narrative or case triage conversation.")]
        [Key(15)]
        public int? CaseId { get; set; }

        [Description("The process instance whose agent step started the conversation.")]
        [Key(16)]
        public long? ProcessInstanceId { get; set; }

        [Description(
            "For a conversation started by a job, the user the job ran as. Null for a conversation a person started.")]
        [Key(17)]
        public string? RunAsUser { get; set; }

        [Description("How many turns of the conversation are running now. Zero for a caller who may not read runs.")]
        [Key(18)]
        public int LiveTurns { get; set; }

        [Description(
            "The worst run health level any turn reached: OnTrack, Watching or OffTrack. Null when no turn has a stored grade or the caller may not read runs.")]
        [Key(19)]
        public string? HealthLevel { get; set; }

        [Description(
            "The worst effort grade any turn reached: Proportionate, Heavy or Extreme. Null when no turn has a stored grade or the caller may not read runs.")]
        [Key(20)]
        public string? HealthEffort { get; set; }

        [Description(
            "The names of the health badges the turns earned between them, from the badges stored when each turn ended.")]
        [Key(21)]
        public List<string> Health { get; set; } = [];

        [Description("Input tokens across every model call of the conversation.")]
        [Key(22)]
        public long InputTokens { get; set; }

        [Description("Output tokens across every model call of the conversation.")]
        [Key(23)]
        public long OutputTokens { get; set; }

        [Description("Cached input tokens across every model call of the conversation.")]
        [Key(24)]
        public long CachedInputTokens { get; set; }
    }
}