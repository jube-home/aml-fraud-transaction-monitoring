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
    [Description("One step of the decision path the model took.")]
    [MessagePackObject]
    public class CaseKeyJournalJourneyNodeDto
    {
        [Description("Name of the input the step tested. Null when hidden.")]
        [Key(0)]
        public string? Feature { get; set; }

        [Description("The comparison the step made, as the engine recorded it.")]
        [Key(1)]
        public string? Operator { get; set; }

        [Description("The value the input was compared with, when it is numeric.")]
        [Key(2)]
        public double? Threshold { get; set; }

        [Description("The value the input was compared with, when it is a category.")]
        [Key(3)]
        public string? ThresholdCategory { get; set; }

        [Description("Where the input comes from, as the engine recorded it.")]
        [Key(4)]
        public string? Source { get; set; }

        [Description("A plain-language label for the input, when the engine recorded one.")]
        [Key(5)]
        public string? HumanLabel { get; set; }

        [Description("True when the input was hidden because the caller's roles may not see it.")]
        [Key(6)]
        public bool Hidden { get; set; }
    }
}