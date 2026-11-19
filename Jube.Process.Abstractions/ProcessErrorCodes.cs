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

namespace Jube.Process.Abstractions
{
    public static class ProcessErrorCodes
    {
        public const string BudgetExhausted = "budget_exhausted";
        public const string GuardBlocked = "guard_blocked";
        public const string WrapUp = "wrap_up";
        public const string AgentUnavailable = "agent_unavailable";
        public const string StepRefused = "step_refused";
        public const string NotPermitted = "not_permitted";
        public const string OutcomeUnknown = "outcome_unknown";
        public const string DecisionStale = "decision_stale";
        public const string DecisionNotApproved = "decision_not_approved";
        public const string DecisionNotPending = "decision_not_pending";
    }
}
