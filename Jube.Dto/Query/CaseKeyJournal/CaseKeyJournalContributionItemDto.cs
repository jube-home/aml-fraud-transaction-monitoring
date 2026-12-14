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
    [Description("One input's contribution to the score.")]
    [MessagePackObject]
    public class CaseKeyJournalContributionItemDto
    {
        [Description("Name of the input. Null when hidden.")]
        [Key(0)]
        public string? Name { get; set; }

        [Description("Size of the contribution, without its sign.")]
        [Key(1)]
        public double? Weight { get; set; }

        [Description("Sign of the contribution: positive pushes the score up, negative down.")]
        [Key(2)]
        public double? Direction { get; set; }

        [Description("How much the input matters relative to the others, as the engine recorded it.")]
        [Key(3)]
        public double? Significance { get; set; }

        [Description("Where the input comes from, such as the payload or an abstraction, as the engine recorded it.")]
        [Key(4)]
        public string? Source { get; set; }

        [Description("A plain-language label for the input, when the engine recorded one.")]
        [Key(5)]
        public string? HumanLabel { get; set; }

        [Description("The contribution with its sign applied, which is what the waterfall plots.")]
        [Key(6)]
        public double? Signed { get; set; }

        [Description("True when the input was hidden because the caller's roles may not see it. Hidden inputs are " +
                     "never named and never add up to a figure.")]
        [Key(7)]
        public bool Hidden { get; set; }
    }
}