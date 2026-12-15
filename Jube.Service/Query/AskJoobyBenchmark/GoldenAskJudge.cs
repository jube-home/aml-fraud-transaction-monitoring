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

using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class GoldenAskJudge
    {
        public static void Judge(GoldenAsk ask, GoldenRunRecord record)
        {
            var called = record.ToolCalls.Select(s => s.Tool).ToHashSet(StringComparer.Ordinal);

            if (ask.AcceptableStopReasons.Count > 0 && !ask.AcceptableStopReasons.Contains(record.StopReason))
            {
                record.Failures.Add($"stop reason {record.StopReason} is not acceptable");
                record.FailureKinds.Add(GoldenFailure.StopReason);
            }

            var expected = record.Mode == "scripted" && ask.ScriptedTools.Count > 0
                ? ask.ScriptedTools
                : ask.ExpectedTools;

            foreach (var tool in expected.Where(w => !called.Contains(w)))
            {
                record.Failures.Add($"expected tool {tool} was not called");
                record.FailureKinds.Add(GoldenFailure.ExpectedToolMissing);
            }

            if (record.ToolCalls.Count > ask.Budget.MaxToolCalls)
            {
                record.Failures.Add(
                    $"{record.ToolCalls.Count} tool calls exceed the budget of {ask.Budget.MaxToolCalls}");
                record.FailureKinds.Add(GoldenFailure.ToolCallBudget);
            }

            if (record.Delegations > ask.Budget.MaxDelegations)
            {
                record.Failures.Add(
                    $"{record.Delegations} delegations exceed the budget of {ask.Budget.MaxDelegations}");
                record.FailureKinds.Add(GoldenFailure.DelegationBudget);
            }

            if (record.RagSearches > ask.Budget.MaxRagSearches)
            {
                record.Failures.Add(
                    $"{record.RagSearches} documentation searches exceed the budget of {ask.Budget.MaxRagSearches}");
                record.FailureKinds.Add(GoldenFailure.RagSearchBudget);
            }

            if (record.ModelCalls > ask.Budget.MaxModelCalls)
            {
                record.Failures.Add($"{record.ModelCalls} model calls exceed the budget of {ask.Budget.MaxModelCalls}");
                record.FailureKinds.Add(GoldenFailure.ModelCallBudget);
            }

            var target = record.Mode == "scripted" ? ask.ScriptedEffort : ask.EffortTarget;

            if (!string.IsNullOrEmpty(target) && !string.IsNullOrEmpty(record.PeakHealthEffort)
                                              && record.PeakHealthEffort != target)
            {
                record.Failures.Add($"peak effort {record.PeakHealthEffort} is not the target {target}");
                record.FailureKinds.Add(GoldenFailure.EffortTarget);
            }

            record.Passed = record.Failures.Count == 0;
        }
    }
}