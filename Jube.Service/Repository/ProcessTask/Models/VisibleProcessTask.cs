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

using Jube.Dto.Repository.ProcessTask;
using Jube.Service.Process.Models;

namespace Jube.Service.Repository.ProcessTask.Models
{
    internal sealed class VisibleProcessTask(
        Jube.Process.Abstractions.Models.ProcessTask task,
        ProcessTaskDto dto,
        IReadOnlyList<FormVariableMapping> formVariables)
    {
        public IReadOnlyList<FormVariableMapping> FormVariables { get; } = formVariables;
        public Jube.Process.Abstractions.Models.ProcessTask Task { get; set; } = task;
        public ProcessTaskDto Dto { get; } = dto;
    }
}