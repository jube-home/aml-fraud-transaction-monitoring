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

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement
{
    using MessagePack;
    using System;
    using Newtonsoft.Json;

    [MessagePackObject]
    public class CreateCase
    {
        [Key(0)]
        [JsonIgnore] public int TenantRegistryId { get; init; }
        [Key(1)]
        [JsonIgnore] public Guid EntityAnalysisModelInstanceEntryGuid { get; init; }
        [Key(2)]
        public Guid CaseWorkflowGuid { get; init; }
        [Key(3)]
        public Guid CaseWorkflowStatusGuid { get; init; }
        [Key(4)]
        public Guid? EntityAnalysisModelActivationRuleGuid { get; init; }
        [Key(5)]
        public string CaseKeyValue { get; set; }
        [Key(6)]
        public string CaseKey { get; set; }
        [Key(7)]
        public bool SuspendBypass { get; set; }
        [Key(8)]
        public DateTime SuspendBypassDate { get; set; }
        [Key(9)]
        [JsonIgnore] public string Json { get; set; }
    }
}