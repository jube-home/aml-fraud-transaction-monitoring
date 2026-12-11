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


namespace Jube.Process.Guard.Models
{
    internal sealed class GuardWalkState
    {
        public bool RootChecked { get; set; }
        public int Elements { get; set; }
        public int Processes { get; set; }
        public int Decisions { get; set; }
        public string? DefinitionKey { get; set; }
        public int? HistoryTimeToLiveDays { get; set; }
        public string? PendingAttachedTo { get; set; }
        public GuardTracked? PendingElement { get; set; }
        public List<GuardTracked> Tracked { get; } = [];
        public List<GuardToolStepState> ToolSteps { get; } = [];
        public GuardUserTaskState? CurrentUserTask { get; set; }
        public List<GuardUserTaskState> UserTasks { get; } = [];
        public List<GuardFrame> Frames { get; } = [];
        public string? PendingVariable { get; set; }
        public HashSet<string> Declared { get; } = new(StringComparer.Ordinal);
        public List<GuardVariableReference> References { get; } = [];
        public HashSet<string> Topics { get; } = new(StringComparer.Ordinal);
        public HashSet<string> CalledKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> DecisionKeys { get; } = new(StringComparer.Ordinal);
        public HashSet<string> ErrorCatches { get; } = new(StringComparer.Ordinal);
        public List<(string Id, string Topic)> ErrorHandledTasks { get; } = [];
    }
}
