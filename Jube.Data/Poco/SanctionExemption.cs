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
        "A good-guy entry: a screened name that an analyst has judged is not the sanctioned entity it matched. Needs a second person to approve before it takes effect. While approved and unexpired, that entry is left out of the matches for that name in that tenant.")]
    [PrimaryKeyConstraint("PK_SanctionExemption")]
    [TableIndex("IX_SanctionExemption_Live",
        ["TenantRegistryId", "NameKey", "SanctionEntrySourceId", "SanctionEntryReference"], Unique = true,
        Predicate = "\"StateId\" IN (1, 2)")]
    [TableIndex("IX_SanctionExemption_Tenant", ["TenantRegistryId", "StateId"])]
    public class SanctionExemption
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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The name as it was screened, kept for display.")]
        [Key(3)]
        public string ScreenedName { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment(
            "The screened name folded and tokenised the way the matcher does, tokens sorted, so spelling variants in case, punctuation and word order are the same key.")]
        [Key(4)]
        public string NameKey { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The sanction list (SanctionEntrySource.Id) the exempted entry belongs to.")]
        [Key(5)]
        public int SanctionEntrySourceId { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(500)")]
        [NotNull]
        [ColumnComment("The reference of the exempted entry within its list, for example the SDN number.")]
        [Key(6)]
        public string SanctionEntryReference { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(1000)")]
        [NotNull]
        [ColumnComment("Why the match is judged not to be the sanctioned entity. Required.")]
        [Key(7)]
        public string Reason { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the exemption lapses (UTC). Null means it does not lapse.")]
        [Key(8)]
        public DateTime? ExpiryDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (SanctionExemptionState): 1 Pending approval, 2 Approved, 3 Rejected, 4 Retracted.")]
        [Key(9)]
        public short StateId { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("Who asked for the exemption. The same person can never approve it.")]
        [Key(10)]
        public string RequestedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the exemption was asked for (UTC).")]
        [Key(11)]
        public DateTime RequestedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Who approved or rejected it. Never overwritten by a retraction, so an approved exemption that is later retracted still says who approved it. Null while it is undecided.")]
        [Key(12)]
        public string DecidedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the exemption was approved or rejected (UTC). Null while it is undecided.")]
        [Key(13)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(1000)")]
        [Nullable]
        [ColumnComment("The note recorded with the decision.")]
        [Key(14)]
        public string DecisionNote { get; set; }

        [Column(Order = 16)]
        [ColumnType("character varying")]
        [Nullable]
        [ColumnComment(
            "Who retracted it, whether it was still pending or already approved. Null while it has not been retracted.")]
        [Key(15)]
        public string RetractedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When it was retracted (UTC). Null while it has not been retracted.")]
        [Key(16)]
        public DateTime? RetractedDate { get; set; }
    }
}