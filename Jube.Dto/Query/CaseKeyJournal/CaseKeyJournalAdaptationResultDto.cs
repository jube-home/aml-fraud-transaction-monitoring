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
    [Description("Whether the score crossed the model's threshold.")]
    [MessagePackObject]
    public class CaseKeyJournalAdaptationResultDto
    {
        [Description("The threshold the score is compared with.")]
        [Key(0)]
        public double? Threshold { get; set; }

        [Description("True when the score reached the threshold.")]
        [Key(1)]
        public bool? Activated { get; set; }

        [Description("The share of transactions expected to reach the threshold, from 0 to 1.")]
        [Key(2)]
        public double? ExpectedPositiveRate { get; set; }
    }
}