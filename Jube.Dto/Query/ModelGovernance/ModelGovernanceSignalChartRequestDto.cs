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
    [Description("Which signal of an entity analysis model to chart by month.")]
    [MessagePackObject]
    public class ModelGovernanceSignalChartRequestDto
    {
        [Description("Guid of the entity analysis model. Required.")]
        [Key(0)]
        public Guid ModelGuid { get; set; }

        [Description("Days the period covers, ending now, from 1 to 366.")]
        [Key(1)]
        public int Days { get; set; }

        [Description(
            "0 All transactions of the model, 1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 5 Activation rule.")]
        [Key(2)]
        public int SourceId { get; set; }

        [Description("The name of the activation rule or score; empty for all transactions.")]
        [Key(3)]
        public string Name { get; set; } = string.Empty;

        [Description("True for the dark theme.")]
        [Key(4)]
        public bool Dark { get; set; }
    }
}