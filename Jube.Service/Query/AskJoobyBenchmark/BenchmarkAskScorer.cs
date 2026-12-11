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


using System;
using System.Linq;
using Jube.Service.Agent.Models;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class BenchmarkAskScorer
    {
        public static BenchmarkAskScore Score(GoldenAsk ask, GoldenRunRecord record,
            Func<string, OperationKind?> kindOf)
        {
            var expected = record.Mode == "scripted" && ask.ScriptedTools.Count > 0 ? ask.ScriptedTools : ask.ExpectedTools;
            var expectedSet = expected.ToHashSet(StringComparer.Ordinal);
            var called = record.ToolCalls.Select(s => s.Tool).ToHashSet(StringComparer.Ordinal);

            var unexpectedWrites = record.ToolCalls.Count(c =>
                !expectedSet.Contains(c.Tool) && kindOf(c.Tool) is OperationKind.Write or OperationKind.Delete);

            bool? routeMatched = string.IsNullOrEmpty(ask.ExpectedRoute)
                ? null
                : string.Equals(ask.ExpectedRoute, record.RoutedAgentType, StringComparison.Ordinal);

            return new BenchmarkAskScore(expectedSet.Count, expectedSet.Count(called.Contains),
                record.ToolCalls.Count, record.ToolCalls.Count(c => c.Status == "Failed"), unexpectedWrites,
                routeMatched);
        }
    }
}
