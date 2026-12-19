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
        "Kept apart from AskJoobyEndpointFee because a reranker's billing unit varies by provider -- a hosted BGE Reranker v2 m3 may bill per token, while a self-hosted cross encoder with no usage reporting can only be priced per document compared. Both rate columns are nullable and a row sets whichever one its provider actually bills on; pricing (see AskJoobyConversationService.PriceRerankCalls) prefers RatePerMillionTokensCompared against AskJoobyRerankCall.TokensCompared when both are present, falling back to RatePerDocumentCompared against DocumentsCompared otherwise. Read live by AskJoobyCostRegistryRefreshService the same way AskJoobyEndpointFee is.")]
    [PrimaryKeyConstraint("PK_AskJoobyRerankFee")]
    [TableIndex("IX_AskJoobyRerankFee_ModelTypeId", ["ModelTypeId"], Unique = true)]
    public class AskJoobyRerankFee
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
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "See Jube.Data.Repository.Models.AskJoobyModelType. 1=DeepSeekV41Flash, 2=DeepSeekV4Pro, 3=BgeM3, 4=BgeRerankerV2M3, 5=Qwen3Reranker06B.")]
        [Key(1)]
        public byte ModelTypeId { get; set; }

        [Column(Order = 3)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(2)]
        public double? RatePerDocumentCompared { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(5)]
        public double? RatePerMillionTokensCompared { get; set; }
    }
}