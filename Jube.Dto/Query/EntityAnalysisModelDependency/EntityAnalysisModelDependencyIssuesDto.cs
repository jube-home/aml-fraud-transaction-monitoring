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

namespace Jube.Dto.Query.EntityAnalysisModelDependency
{
    [Description("Dependency problems in a model.")]
    [MessagePackObject]
    public class EntityAnalysisModelDependencyIssuesDto
    {
        [Description("Uses of a name that resolves to no entity.")]
        [Key(0)]
        public List<EntityAnalysisModelDependencyDto> Dangling { get; set; } = [];

        [Description("Active entities that use an inactive one.")]
        [Key(1)]
        public List<EntityAnalysisModelDependencyDto> OnInactiveTargets { get; set; } = [];

        [Description("Lists, dictionaries, TTL counters, abstraction rules, abstraction calculations, inline " +
                     "functions and adaptations nothing uses.")]
        [Key(2)]
        public List<EntityAnalysisModelDependencyEntityDto> Unreferenced { get; set; } = [];
    }
}