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

namespace Jube.Dto.Query.CaseKeyJournal
{
    [Description("A replay saved on a case: the settings to draw the movement of the case key on a map again.")]
    [MessagePackObject]
    public class CaseKeyJournalReplayDto
    {
        [Description("Guid of the saved replay. Server-assigned.")]
        [Key(0)]
        public Guid Guid { get; set; }

        [Description("Identifier of the case the replay is saved on.")]
        [Key(1)]
        public int CaseId { get; set; }

        [Description("The name the user gave the replay.")]
        [Key(2)]
        public string Name { get; set; } = string.Empty;

        [Description("How many days back from now the replay looks: 7, 30, 90 or 365.")]
        [Key(3)]
        public int Days { get; set; }

        [Description("The other keys drawn as trails of their own, a JSON array of objects with a key and a value, " +
                     "or empty.")]
        [Key(4)]
        public string? Merge { get; set; }

        [Description(
            "The filter on the Archive, a JSON object of a condition (AND or OR) and rules, each a field of the model, an operator and a value, or empty.")]
        [Key(5)]
        public string? Filter { get; set; }

        [Description("The speed in kilometres an hour above which a leg is impossible, or empty for the default of " +
                     "900.")]
        [Key(6)]
        public double? LimitKmh { get; set; }

        [Description("The shortest leg in kilometres that can be impossible, or empty for the default of 50.")]
        [Key(7)]
        public double? MinimumKilometres { get; set; }

        [Description("True when the replay shows only the legs that could not have been travelled, with the " +
                     "transactions at either end.")]
        [Key(8)]
        public bool ImpossibleOnly { get; set; }

        [Description("True when every transaction of the view is drawn with the filtered ones picked out.")]
        [Key(9)]
        public bool ShowAll { get; set; }

        [Description("The journal lens the view was on: payload, rules, features, models or sanctions. Empty means " +
                     "payload.")]
        [Key(10)]
        public string? Lens { get; set; }

        [Description("The user who saved the replay. Server-assigned.")]
        [Key(11)]
        public string CreatedUser { get; set; } = string.Empty;

        [Description("When the replay was saved (UTC). Server-assigned.")]
        [Key(12)]
        public DateTimeOffset CreatedDate { get; set; }
    }
}
