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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class CaseNote
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column] [Nullable] [Key(1)] public string Note { get; set; }
        [Column] [Nullable] [Key(2)] public int? ActionId { get; set; }
        [Column] [Nullable] [Key(3)] public int? PriorityId { get; set; }
        [Column] [Nullable] [Key(4)] public DateTime? CreatedDate { get; set; }
        [Column] [Nullable] [Key(5)] public string CaseKey { get; set; }
        [Column] [Nullable] [Key(6)] public string CreatedUser { get; set; }
        [Column] [Nullable] [Key(7)] public string CaseKeyValue { get; set; }
        [Column] [Nullable] [Key(8)] public int? CaseId { get; set; }
        [Column] [Key(10)] public int SourceId { get; set; } = 1;
        [Column] [Key(11)] public int KindId { get; set; } = 1;
        [Column] [Key(13)] public bool IsFinding { get; set; }
        [Column] [Key(14)] public int Version { get; set; } = 1;
        [Column] [Nullable] [Key(15)] public int? SupersedesNoteId { get; set; }
        [Column] [Nullable] [Key(16)] public string FactsHash { get; set; }
        [Column] [Nullable] [Key(19)] public int? AskJoobyConversationId { get; set; }
        [Column] [Nullable] [Key(20)] public string FixedUser { get; set; }
        [Column] [Nullable] [Key(21)] public DateTime? FixedDate { get; set; }
        [Column] [Nullable] [Key(22)] public string PromptAdditionsHash { get; set; }

        [Association(ThisKey = "CaseId", OtherKey = "Id", CanBeNull = true)]
        [Key(9)]
        public Case Case { get; set; }
    }
}