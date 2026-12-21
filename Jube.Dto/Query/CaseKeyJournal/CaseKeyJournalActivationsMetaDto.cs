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
    [Description("The scope an activations list was drawn from.")]
    [MessagePackObject]
    public class CaseKeyJournalActivationsMetaDto
    {
        [Description("The payload field the activations were drawn for, such as AccountId.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The value of that field.")]
        [Key(1)]
        public string Value { get; set; } = string.Empty;

        [Description("Guid of the Case Workflow whose model and field visibility were followed.")]
        [Key(2)]
        public Guid CaseWorkflowGuid { get; set; }

        [Description("How many transactions were read.")]
        [Key(3)]
        public int RowCount { get; set; }

        [Description("The most transactions that could be read.")]
        [Key(4)]
        public int Limit { get; set; }

        [Description("True when more transactions matched than the limit allowed.")]
        [Key(5)]
        public bool Truncated { get; set; }

        [Description("Start of the window read (UTC).")]
        [Key(6)]
        public DateTimeOffset From { get; set; }

        [Description("End of the window read (UTC).")]
        [Key(7)]
        public DateTimeOffset To { get; set; }
    }
}