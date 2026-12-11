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

namespace Jube.Dto.Options
{
    using System.ComponentModel;

    public enum AskJoobyCapabilityArea
    {
        [Description("Cases")] Cases = 1,
        [Description("Case Workflows")] CaseWorkflows = 2,
        [Description("Models")] Models = 3,
        [Description("Rules")] Rules = 4,
        [Description("Processes")] Processes = 5,
        [Description("Sanctions")] Sanctions = 6,
        [Description("Visualisation")] Visualisation = 7,
        [Description("Graph")] Graph = 8,
        [Description("Watcher")] Watcher = 9,
        [Description("Administration")] Administration = 10,
        [Description("Settings")] Settings = 11,
        [Description("Preservation")] Preservation = 12,
        [Description("Observability")] Observability = 13,
        [Description("Ask Jooby")] AskJooby = 14,
        [Description("Calculation")] Calculation = 15
    }
}
