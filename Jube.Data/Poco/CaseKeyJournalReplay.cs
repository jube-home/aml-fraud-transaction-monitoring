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
        "A saved view of the case journal on a case: the window, the extra keys, the filter on the Archive, the lens and the map options. Only these settings are stored, never the transactions, and the view is read from the Archive again whenever it is opened. Named replay because the map was the first view that was saved.")]
    [PrimaryKeyConstraint("PK_CaseKeyJournalReplay")]
    [ForeignKeyConstraint("FK_CaseKeyJournalReplay_CaseId_Case_Id", ["CaseId"], "Case", ["Id"],
        OnDelete = ReferentialAction.Cascade)]
    [TableIndex("IX_CaseKeyJournalReplay_CaseId", ["CaseId"])]
    [TableIndex("IX_CaseKeyJournalReplay_Guid", ["Guid"], Unique = true)]
    public class CaseKeyJournalReplay
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [ColumnComment("Server-assigned identity of the saved replay.")]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("Stable identifier of the saved replay used by the API and agents.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The Case the replay was saved on; replays are removed with the case.")]
        [Key(2)]
        public int CaseId { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The name the analyst gave the replay, such as \"Card used in two countries\".")]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("How many days back from now the replay looks: 7, 30, 90 or 365.")]
        [Key(4)]
        public int Days { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The other keys drawn as trails of their own, as a JSON array of objects with a key and a value. Null when there are none.")]
        [Key(5)]
        public string MergeJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The filter on the Archive saved with the replay, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. Null when the replay has no filter.")]
        [Key(6)]
        public string FilterJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [NotNull]
        [ColumnComment("The user who saved the replay.")]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("When the replay was saved (UTC).")]
        [Key(8)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 once the replay has been deleted and is no longer offered.")]
        [Key(9)]
        public byte Deleted { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user who deleted the replay.")]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the replay was deleted (UTC).")]
        [Key(11)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The speed in kilometres an hour above which a leg between two consecutive transactions is counted as impossible. Null means the default of 900.")]
        [Key(12)]
        public double? LimitKmh { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The shortest leg in kilometres that can be counted as impossible, so that a short hop is never flagged however fast. Null means the default of 50.")]
        [Key(13)]
        public double? MinimumKilometres { get; set; }

        [Column(Order = 15)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the replay shows only the legs that could not have been travelled, with the transactions at either end of them, so that the movement worth a look is not lost among ordinary journeys. 0 shows every transaction.")]
        [Key(14)]
        public byte ImpossibleOnly { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "1 when the map draws every transaction of the view with the ones the filter matches picked out, 0 when it draws only the matching ones.")]
        [Key(15)]
        public byte ShowAll { get; set; }

        [Column(Order = 17)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The journal lens the view was on, payload, rules, features, models or sanctions. Null means payload.")]
        [Key(16)]
        public string Lens { get; set; }
    }
}