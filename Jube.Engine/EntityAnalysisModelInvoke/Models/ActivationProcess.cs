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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Engine.EntityAnalysisModelInvoke.Models
{
    using System;

    public class ActivationProcess
    {
        public int TenantRegistryId { get; init; }
        public int EntityAnalysisModelId { get; init; }
        public Guid EntityAnalysisModelGuid { get; init; }
        public string EntityAnalysisModelName { get; init; }
        public int ActivationRuleId { get; init; }
        public Guid ActivationRuleGuid { get; init; }
        public string ActivationRuleName { get; init; }
        public string ProcessDefinitionKey { get; init; }
        public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        public double ResponseElevation { get; init; }
        public bool Forced { get; init; }
        public DateTime? ReferenceDate { get; init; }
    }
}
