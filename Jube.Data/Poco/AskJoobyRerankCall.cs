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
    [PrimaryKeyConstraint("PK_AskJoobyRerankCall")]
    [ForeignKeyConstraint("FK_AskJoobyRerankCall_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"], "AskJoobyRun",
        ["Id"])]
    [TableIndex("IX_AskJoobyRerankCall_AskJoobyRunId", ["AskJoobyRunId"])]
    public class AskJoobyRerankCall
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
            "See Jube.Data.Repository.Models.AskJoobyModelType. 0=Unknown, 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B. NULL behaves as 0.")]
        [Key(2)]
        public byte? ModelTypeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? DocumentsCompared { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Set only when the reranker's own response reports a token usage figure (see BgeReranker's usage parsing) -- a provider billed per document, such as a self-hosted cross encoder with no usage field, leaves this NULL and DocumentsCompared is the figure to price against instead. See AskJoobyRerankFee.")]
        [Key(4)]
        public int? TokensCompared { get; set; }

        [Column(Order = 6)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(5)]
        public long? DurationMs { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }
    }
}