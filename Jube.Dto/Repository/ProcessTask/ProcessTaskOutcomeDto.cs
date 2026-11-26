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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ProcessTask
{
    [MessagePackObject]
    public class ProcessTaskOutcomeDto
    {
        [Description("The key to send as the outcome when completing the task. Read-only.")]
        [Key(0)]
        public string Key { get; set; } = string.Empty;

        [Description("The words shown to the person for this outcome. Read-only.")]
        [Key(1)]
        public string Label { get; set; } = string.Empty;

        [Description("True when the person must give a reason to choose this outcome. Read-only.")]
        [Key(2)]
        public bool NeedsReason { get; set; }
    }
}
