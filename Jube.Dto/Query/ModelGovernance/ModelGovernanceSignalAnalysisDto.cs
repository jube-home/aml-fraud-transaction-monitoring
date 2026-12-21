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

namespace Jube.Dto.Query.ModelGovernance
{
    [Description(
        "What an entity analysis model's activation rules and scores fired on over a period, set against the tags people put on its archived transactions.")]
    [MessagePackObject]
    public class ModelGovernanceSignalAnalysisDto
    {
        [Description("The number of days the period covers, ending now.")]
        [Key(0)]
        public int Days { get; set; }

        [Description("UTC. Start of the period, by transaction reference date.")]
        [Key(1)]
        public DateTime From { get; set; }

        [Description(
            "The transaction tags, one per column: the model's tags by name, then any other tag found on a transaction of the period.")]
        [Key(2)]
        public List<string> Tags { get; set; } = [];

        [Description(
            "All transactions first, then each active activation rule, then each score; each for the whole period and then for each month of it, newest first.")]
        [Key(3)]
        public List<ModelGovernanceSignalRowDto> Rows { get; set; } = [];
    }
}