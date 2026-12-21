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

namespace Jube.Test.AskJooby.Scenario
{
    public abstract record ScriptStep
    {
        public sealed record ToolCall(string Tool, IReadOnlyDictionary<string, object?> Arguments) : ScriptStep;

        public sealed record Text(string Content) : ScriptStep;

        public sealed record Hang : ScriptStep;

        public sealed record Stall : ScriptStep;

        public sealed record Throw(string Message) : ScriptStep;

        public sealed record Gate(System.Threading.Tasks.Task Release, ScriptStep Then) : ScriptStep;
    }
}