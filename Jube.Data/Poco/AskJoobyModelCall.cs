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
        "One call to a language model within a run, with the model used, the tokens in and out, why it stopped, and how long it took to first chunk and in total. This is where the token cost of a turn is measured.")]
    [PrimaryKeyConstraint("PK_AskJoobyModelCall")]
    [ForeignKeyConstraint("FK_AskJoobyModelCall_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"], "AskJoobyRun",
        ["Id"])]
    [TableIndex("IX_AskJoobyModelCall_AskJoobyRunId", ["AskJoobyRunId"])]
    public class AskJoobyModelCall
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
        public int? AskJoobyRunId { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown (the provider reported a model string this deployment does not recognise), 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.")]
        [Key(2)]
        public byte? ModelTypeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? InputTokens { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? OutputTokens { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(5)]
        public byte? FinishReasonId { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(6)]
        public long? DurationMs { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(7)]
        public long? FirstChunkMs { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many of InputTokens the provider served from its prompt cache on this call, read from whichever cache count the provider reports. Null means the provider reported no cache figure at all on this call, which is not the same as zero: zero means it reported a miss. Prompt caching is best effort, so zero on a repeated identical prefix is expected from time to time and only a sustained run of zeroes indicates caching is not working.")]
        [Key(9)]
        public int? CachedInputTokens { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(32)")]
        [Nullable]
        [ColumnComment(
            "A hash of the very start of what was sent to the provider on this call -- the system message, which is what a prompt cache matches from token zero. It exists to answer one question that cannot be answered from the outside: when a call reports no cached tokens, was the prefix the provider saw actually identical to the last one. Two calls sharing this hash and still reporting zero in CachedInputTokens point at the provider routing them to different workers; two calls differing in it point at something rewriting the prompt on our side.")]
        [Key(10)]
        public string PromptPrefixHash { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Every additional usage figure the provider reported on this call, as the JSON object it arrived as, rather than only the handful of fields mapped to columns. It exists because a figure that is absent and a figure that is present under an unexpected name look identical once the mapping has run: CachedInputTokens being null says the reader found no cache key, not that the provider sent none. Reading this column shows exactly what did arrive, which is what a provider asks for when a reported figure is disputed. Null means the provider reported no additional counts at all.")]
        [Key(11)]
        public string UsageCountsJson { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The provider's own cached-token figure as reported in the nested OpenAI-compatible field prompt_tokens_details.cached_tokens, kept apart from CachedInputTokens deliberately: that column is filled from cache_read_input_tokens or any other cache-and-token key the reader can find, and the two are different fields that a provider may populate independently. Holding both means a disagreement between them is visible rather than resolved silently by whichever the reader happened to check first.")]
        [Key(12)]
        public int? PromptDetailCachedTokens { get; set; }
    }
}