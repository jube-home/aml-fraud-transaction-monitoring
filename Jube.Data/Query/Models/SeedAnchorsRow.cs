/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;

namespace Jube.Data.Query.Models
{
    public class SeedAnchorsRow
    {
        public int? TenantRegistryId { get; set; }
        public int? TargetId { get; set; }
        public int? EntityAnalysisModelId { get; set; }
        public Guid? EntityAnalysisModelGuid { get; set; }
        public int? CaseWorkflowId { get; set; }
        public Guid? CaseWorkflowGuid { get; set; }
        public string CaseWorkflowName { get; set; }
        public Guid? AdministratorRoleGuid { get; set; }
    }
}
