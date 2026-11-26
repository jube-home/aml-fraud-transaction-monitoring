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

using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Test.Process
{
    internal sealed class ProcessToolGuardFakeCatalogue : IProcessToolCatalogue
    {
        public ProcessToolSpec? Find(string toolName)
        {
            return toolName switch
            {
                "CaseNoteInsert" => new ProcessToolSpec(toolName, true,
                [
                    new ProcessToolParameterSpec("caseId", true), new ProcessToolParameterSpec("text", false)
                ]),
                _ => null
            };
        }
    }
}
