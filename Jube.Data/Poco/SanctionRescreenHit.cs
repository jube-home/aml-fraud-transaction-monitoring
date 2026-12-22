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
        "A name that was screened earlier and matches a sanction entry that arrived with a later list update, found by the rescreen. One row per tenant, name and entry.")]
    [PrimaryKeyConstraint("PK_SanctionRescreenHit")]
    [TableIndex("IX_SanctionRescreenHit_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_SanctionRescreenHit_Once", ["TenantRegistryId", "NameKey", "SanctionEntryId"], Unique = true)]
    public class SanctionRescreenHit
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The rescreen run that found the hit, matching SanctionRescreenRun.Id.")]
        [Key(1)]
        public int RunId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The model whose transaction screened the name, matching EntityAnalysisModel.Id.")]
        [Key(3)]
        public int EntityAnalysisModelId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The name as it was screened in the transaction.")]
        [Key(4)]
        public string ScreenedName { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The screened name folded and tokenised the way the matcher does, tokens sorted.")]
        [Key(5)]
        public string NameKey { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The sanction entry the name matches, matching SanctionEntry.Id.")]
        [Key(6)]
        public int SanctionEntryId { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The list the entry belongs to, matching SanctionEntrySource.Id.")]
        [Key(7)]
        public int SanctionEntrySourceId { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The reference of the entry on its list.")]
        [Key(8)]
        public string SanctionEntryReference { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The listed name of the new entry as held by the matcher, folded and lower case.")]
        [Key(9)]
        public string ListedName { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The edit distance of the match, the worst distance across its tokens.")]
        [Key(10)]
        public int Distance { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(11)]
        public DateTime CreatedDate { get; set; }
    }
}