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

    public enum ProcessMapKind
    {
        [Description("Model")] Model = 1,
        [Description("Workflow")] Workflow = 2,
        [Description("Status")] Status = 3,
        [Description("Form")] Form = 4,
        [Description("Macro")] Macro = 5,
        [Description("Action")] Action = 6,
        [Description("Case event")] Hook = 7,
        [Description("Process")] Process = 8,
        [Description("Release hook")] ReleaseHook = 9
    }
}
