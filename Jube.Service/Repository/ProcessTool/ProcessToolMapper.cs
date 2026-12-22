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

using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessTool;
using Jube.Service.Process.Tools.Models;

namespace Jube.Service.Repository.ProcessTool
{
    internal static class ProcessToolMapper
    {
        public static List<ProcessToolDto> ToDto(IEnumerable<ProcessToolEntry> entries)
        {
            return [.. entries.Select(ToDto)];
        }

        public static ProcessToolDto ToDto(ProcessToolEntry entry)
        {
            return new ProcessToolDto(entry.Name, entry.Group, entry.Title, entry.Description,
                (int)(entry.IsWrite ? ProcessToolAccess.Write : ProcessToolAccess.Read), entry.RequiredPermissions,
                [
                    .. entry.Parameters.Select(p => new ProcessToolParameterDto(p.Name, p.Description, p.JsonType,
                        p.Required, p.Values, p.Multiline, p.Placeholder))
                ],
                entry.Output);
        }
    }
}