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

namespace Jube.Dto.Query.CaseSupervision
{
    [Description("A supervisor's request to lock a case to another analyst.")]
    [MessagePackObject]
    public class CaseSupervisionReassignDto
    {
        [Description("Identifier of the case to hand over. Required.")]
        [Key(0)]
        public int CaseId { get; set; }

        [Description("User name of the analyst who takes the case. Required. The analyst must be able to see the " +
                     "case: in the same tenant, with the Read Write Case permission, and a role granted both the " +
                     "workflow and the status the case is in.")]
        [Key(1)]
        public string? ToUser { get; set; }
    }
}