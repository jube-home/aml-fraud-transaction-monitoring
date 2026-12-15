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
        "Per-kind token pricing for everything that bills per token -- chat completions and embeddings alike. EndpointKind is the real key, one to many: AskJooby deliberately runs one opinionated model per kind rather than letting a user or the model itself choose one, so pricing never needed to match the provider's literal model-name string -- it only ever needed to know which kind of call this was and when it happened. Several rows may share an EndpointKind, each a day/time band (Monday..Sunday plus StartTimeOfDay/EndTimeOfDay, both inclusive, a band wrapping past midnight when StartTimeOfDay > EndTimeOfDay), which is how an off-peak pricing matrix is expressed -- a single row covering the whole day uses StartTimeOfDay=00:00:00, EndTimeOfDay=23:59:59, the latest instant a Postgres time column can hold. Read live by AskJoobyCostRegistryRefreshService on an interval rather than cached for the life of the process, so a rate change here takes effect without a restart. RateCachedInputPerMillionTokens prices the subset of a call's InputTokens the provider served from its prompt cache (see AskJoobyModelCall.CachedInputTokens); the remainder of InputTokens, never the whole figure, is priced at RateInputPerMillionTokens. RateOutputPerMillionTokens is null for an embedding row, which has no output side.")]
    [PrimaryKeyConstraint("PK_AskJoobyEndpointFee")]
    [TableIndex("IX_AskJoobyEndpointFee_EndpointKindId", ["EndpointKindId"])]
    public class AskJoobyEndpointFee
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
        [ColumnComment("See Jube.Data.Repository.Models.AskJoobyEndpointKind. 1=Chat, 2=Embedding.")]
        [Key(1)]
        public byte EndpointKindId { get; set; }

        [Column(Order = 3)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(2)]
        public bool Monday { get; set; }

        [Column(Order = 4)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(3)]
        public bool Tuesday { get; set; }

        [Column(Order = 5)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(4)]
        public bool Wednesday { get; set; }

        [Column(Order = 6)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(5)]
        public bool Thursday { get; set; }

        [Column(Order = 7)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(6)]
        public bool Friday { get; set; }

        [Column(Order = 8)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(7)]
        public bool Saturday { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(8)]
        public bool Sunday { get; set; }

        [Column(Order = 10)]
        [ColumnType("time without time zone")]
        [NotNull]
        [Key(9)]
        public TimeSpan StartTimeOfDay { get; set; }

        [Column(Order = 11)]
        [ColumnType("time without time zone")]
        [NotNull]
        [Key(10)]
        public TimeSpan EndTimeOfDay { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [NotNull]
        [Key(11)]
        public double RateInputPerMillionTokens { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(12)]
        public double? RateCachedInputPerMillionTokens { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(13)]
        public double? RateOutputPerMillionTokens { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(15)]
        public string CreatedUser { get; set; }
    }
}