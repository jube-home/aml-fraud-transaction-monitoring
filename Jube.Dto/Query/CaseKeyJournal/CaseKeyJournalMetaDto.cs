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
    [Description("What was asked and what was found.")]
    [MessagePackObject]
    public class CaseKeyJournalMetaDto
    {
        [Description("The payload fields the caller's roles can see that are set as drill fields, so a key can be " +
                     "chosen to pivot or merge by.")]
        [Key(0)]
        public List<CaseKeyJournalDrillKeyDto> DrillKeys { get; set; } = [];

        [Description("The payload field the journal was drawn for, such as AccountId.")]
        [Key(1)]
        public string Key { get; set; } = string.Empty;

        [Description("The value of that field.")]
        [Key(2)]
        public string Value { get; set; } = string.Empty;

        [Description("Guid of the Case Workflow whose model and field visibility the journal follows.")]
        [Key(3)]
        public Guid CaseWorkflowGuid { get; set; }

        [Description("The column set returned: payload, rules, features, models or sanctions.")]
        [Key(4)]
        public string Lens { get; set; } = "payload";

        [Description("How many transactions were returned.")]
        [Key(5)]
        public int RowCount { get; set; }

        [Description("The most transactions that could be returned.")]
        [Key(6)]
        public int Limit { get; set; }

        [Description("True when more transactions matched than the limit allowed.")]
        [Key(7)]
        public bool Truncated { get; set; }

        [Description("How many transactions the key has in the window before the filter, up to 100,000. Equals " +
                     "RowCount when no filter was given.")]
        [Key(8)]
        public int Total { get; set; }

        [Description("The names of the payload columns holding the latitude and the longitude of a transaction, as " +
                     "the model resolves its location, when the caller's roles can see both. Null otherwise, in " +
                     "which case the journal cannot be drawn on a map.")]
        [Key(9)]
        public CaseKeyJournalLocationDto? Location { get; set; }

        [Description("Start of the window read (UTC).")]
        [Key(10)]
        public DateTimeOffset From { get; set; }

        [Description("End of the window read (UTC).")]
        [Key(11)]
        public DateTimeOffset To { get; set; }

        [Description("True when the key is not an archive key, so the journal was read by scanning the stored " +
                     "transaction JSON as version 1 did: slower, newest first, at most 1,000 transactions and 100 " +
                     "unless a limit is given. Marking the field Report Table (archive key) on the model indexes it.")]
        [Key(12)]
        public bool KeyNotIndexed { get; set; }
    }
}