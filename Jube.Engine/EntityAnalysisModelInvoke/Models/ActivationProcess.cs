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
    using MessagePack;
    using System;

    [MessagePackObject]
    public class ActivationProcess
    {
        [Key(0)]
        public int TenantRegistryId { get; init; }
        [Key(1)]
        public int EntityAnalysisModelId { get; init; }
        [Key(2)]
        public Guid EntityAnalysisModelGuid { get; init; }
        [Key(3)]
        public string EntityAnalysisModelName { get; init; }
        [Key(4)]
        public int ActivationRuleId { get; init; }
        [Key(5)]
        public Guid ActivationRuleGuid { get; init; }
        [Key(6)]
        public string ActivationRuleName { get; init; }
        [Key(7)]
        public string ProcessDefinitionKey { get; init; }
        [Key(8)]
        public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        [Key(9)]
        public double ResponseElevation { get; init; }
        [Key(10)]
        public bool Forced { get; init; }
        [Key(11)]
        public DateTime? ReferenceDate { get; init; }
    }
}
