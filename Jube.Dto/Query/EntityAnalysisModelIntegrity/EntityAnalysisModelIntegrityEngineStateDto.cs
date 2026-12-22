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

namespace Jube.Dto.Query.EntityAnalysisModelIntegrity
{
    [Description("What the engine is running for a model, from the engine in this process or from what engines " +
                 "recorded at their last synchronisation.")]
    [MessagePackObject]
    public class EntityAnalysisModelIntegrityEngineStateDto
    {
        [Description("InProcess, Snapshot or Unavailable.")]
        [Key(0)]
        public string Source { get; set; } = string.Empty;

        [Description("The engine instances that synchronise the tenant's models.")]
        [Key(1)]
        public List<EntityAnalysisModelIntegrityEngineNodeDto> Nodes { get; set; } = [];

        [Description("What each instance has loaded for the model.")]
        [Key(2)]
        public List<EntityAnalysisModelIntegrityEngineInstanceStateDto> Instances { get; set; } = [];
    }
}