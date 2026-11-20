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

using System.Collections.Generic;
using System.Linq;
using Microsoft.Extensions.AI;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed record ModelCallRecord(int Index, bool HadTools, IReadOnlyList<ChatMessage> Messages,
        IReadOnlyList<string>? ToolNames = null)
    {
        public string AllText => string.Join("\n", Messages.Select(m => m.Text ?? string.Empty));

        public string ToolResultText => string.Join("\n", Messages
            .SelectMany(m => m.Contents.OfType<Microsoft.Extensions.AI.FunctionResultContent>())
            .Select(r => r.Result?.ToString() ?? string.Empty));

        public bool SawResult(string marker)
        {
            return ToolResultText.Contains(marker, System.StringComparison.Ordinal);
        }

        public bool Saw(string marker)
        {
            return AllText.Contains(marker, System.StringComparison.Ordinal);
        }
    }
}
