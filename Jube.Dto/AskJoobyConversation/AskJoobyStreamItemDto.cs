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

namespace Jube.Dto.AskJoobyConversation
{
    [Description("One item of a streamed AskJooby reply -- \"Text\" (a reply token), \"Step\" (narrated tool " +
                 "activity), \"Thought\" (narrated reasoning), \"Title\" (the conversation's auto-generated " +
                 "title, sent once, after the first reply completes), \"Stats\" (token/timing totals for the " +
                 "reply that just finished, sent once, last), \"Suggestions\" (2-3 short follow-up prompts " +
                 "for the reply that just finished, sent once, live only -- never reconstructed when replaying " +
                 "a conversation's history, since a suggestion is tied to a specific moment in the " +
                 "conversation, not something worth persisting) or \"Health\" (how well the run is going, see Health, sent live only) or \"Resume\" (the reply that just finished ended early and can be continued -- see ResumeFromRunId -- sent once, live only) or \"Clarification\" (the reply that just " +
                 "finished was Jooby asking a multiple-choice clarifying question -- see Options/" +
                 "AllowFreeText -- sent once, live only, for the same reason as Suggestions; the question " +
                 "text itself is the ordinary \"Text\" reply and is persisted/replayed normally).")]
    [MessagePackObject]
    public class AskJoobyStreamItemDto
    {
        [Description("Which kind of item this is, as listed on the type. Defaults to \"Text\".")]
        [Key(0)]
        public string Kind { get; set; } = "Text";

        [Description("The content of the item: the reply token for Kind \"Text\", or the narration, title or " +
                     "localised summary the Kind carries.")]
        [Key(1)]
        public string Text { get; set; } = string.Empty;

        [Description("Kinds \"Thinking\", \"Step\", \"Thought\" and \"Delegation\" only: which Joobrik " +
                     "produced it, e.g. \"Model Risk (Zigneff)\", or null for the top-level Worker. Several " +
                     "Joobriks reason at once during a fan out, so a reasoning pass has to be attributable " +
                     "to one of them or their chunks interleave into a single unreadable block.")]
        [Key(2)]
        public string? AgentLabel { get; set; }

        [Description("Kinds \"Step\", \"Delegation\", \"Handoff\", \"Guard\", \"Validation\" and " +
                     "\"Revision\" only: what was passed and what came back, already truncated, for the " +
                     "caller who wants to see behind the pill. Persisted on the underlying AskJoobyMessage " +
                     "and replayed unchanged from history; the complete, untruncated exchange is kept " +
                     "separately on AskJoobyToolCall and rendered in the chat audit, which is the real record.")]
        [Key(3)]
        public string? Detail { get; set; }

        [Description("Kind \"Step\" only: the AgentToolIcon id of the icon drawn beside the pill for the tool " +
                     "it narrates, e.g. the id of Database for RunSqlQuery. Null when the step is not a tool call.")]
        [Key(4)]
        public int? IconId { get; set; }

        [Description("Kind \"Suggestions\" only: the short follow-up prompts themselves.")]
        [Key(5)]
        public List<string> Suggestions { get; set; } = [];

        [Description("Kind \"Clarification\" only: the selectable option labels.")]
        [Key(6)]
        public List<string> Options { get; set; } = [];

        [Description("Kind \"Clarification\" only: whether the caller may also answer with free text " +
                     "instead of picking an option.")]
        [Key(7)]
        public bool AllowFreeText { get; set; } = true;

        [Description("Kind \"Text\" for a completed Assistant reply only: the AskJoobyMessage Id this reply " +
                     "was saved as, for submitting thumbs-up/down feedback against it.")]
        [Key(8)]
        public int? MessageId { get; set; }

        [Description("Kind \"Text\" for a completed Assistant reply only: files a tool created and attached " +
                     "to this reply (e.g. ExportCachedTableToCsv), if any -- shown as a download link, same " +
                     "as a message's Attachments in AskJoobyConversationEntryDto.")]
        [Key(9)]
        public List<AskJoobyMessageAttachmentDto> Attachments { get; set; } = [];

        [Description("Kind \"Stats\" only: tokens sent to the model, summed across every model call the reply " +
                     "made (including Joobrik delegations).")]
        [Key(10)]
        public int? InputTokens { get; set; }

        [Description("Kind \"Stats\" only: tokens the model generated, summed the same way as InputTokens.")]
        [Key(11)]
        public int? OutputTokens { get; set; }

        [Description("Kind \"Stats\" only: how many of InputTokens the provider served from its prompt " +
                     "cache, summed the same way. Zero means every call reported a miss.")]
        [Key(12)]
        public int? CachedInputTokens { get; set; }

        [Description("Kind \"Stats\" only: wall-clock milliseconds the reply took to produce, start to finish.")]
        [Key(13)]
        public long? DurationMs { get; set; }

        [Description("Kind \"Stats\" only, and only when EnableAskJoobyCostBanner is on: how many Joobriks " +
                     "this reply spawned, including the top-level Worker run itself.")]
        [Key(14)]
        public int? JoobrikCount { get; set; }

        [Description("Kind \"Stats\" only, same gating as JoobrikCount: how many distinct Joobrik types are " +
                     "among those runs.")]
        [Key(15)]
        public int? DistinctJoobrikCount { get; set; }

        [Description("Kind \"Stats\" only, same gating as JoobrikCount: the reply's reconstituted all-up " +
                     "cost (model tokens, embedding tokens and reranker documents, each priced off " +
                     "AskJoobyEndpointFee/AskJoobyRerankFee and summed). Null when a rate is missing for " +
                     "something this reply used, not zero.")]
        [Key(16)]
        public double? TotalCost { get; set; }

        [Description("Kind \"Approval\" only: the id to send back to the Approvals endpoint to approve or decline " +
                     "the change Jooby was held back from making. Text is the localised summary, AgentLabel the " +
                     "tool name and Detail the exact arguments, so the caller sees precisely what would change.")]
        [Key(17)]
        public string? ApprovalId { get; set; }

        [Description("Kind \"Text\" for a completed Assistant reply only: true when the Text is the complete " +
                     "final reply and replaces the text already streamed for it, because checking the reply " +
                     "against the documentation changed it. False or absent means Text, if any, is only " +
                     "appended to what has already been streamed.")]
        [Key(18)]
        public bool Replace { get; set; }

        [Description("Kind \"Resume\" only: the Id of the top level run that stopped before it finished and can " +
                     "be continued. Send it back as ResumeFromRunId on the next SendMessage request, which is what " +
                     "the Continue action does. Sent once, live only, after the reply that ended early.")]
        [Key(19)]
        public int? ResumeFromRunId { get; set; }

        [Description(
            "Kind \"Health\" only: how well the run is going, with the reasons and how much of each limit it has used. " +
            "Sent whenever the grade, the effort or a meter changes, and once more when the run ends, live only. " +
            "It only informs and never stops or steers a run.")]
        [Key(20)]
        public AskJoobyTurnHealthDto? Health { get; set; }

        [Description("Kind \"Clarification\" only: whether picking one option rules out the others.")]
        [Key(21)]
        public bool Exclusive { get; set; }
    }
}