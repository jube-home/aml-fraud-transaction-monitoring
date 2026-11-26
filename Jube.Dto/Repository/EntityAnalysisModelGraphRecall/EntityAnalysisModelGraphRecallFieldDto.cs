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

namespace Jube.Dto.Repository.EntityAnalysisModelGraphRecall
{
    [MessagePackObject]
    public class EntityAnalysisModelGraphRecallFieldDto
    {
        [Description("The request field name, such as AccountId.")]
        [Key(0)]
        public string? Key { get; set; }

        [Description("The field name followed by whether it is flagged Archive Key, for the lookup list.")]
        [Key(1)]
        public string? Label { get; set; }

        [Description("True when the field is flagged Archive Key on the model, which the graph build requires.")]
        [Key(2)]
        public bool ReportTable { get; set; }
    }
}
