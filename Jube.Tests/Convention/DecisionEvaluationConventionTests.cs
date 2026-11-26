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
using System.IO;
using System.Linq;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class DecisionEvaluationConventionTests
    {
        private static readonly string[] roots =
            ["Jube.Service", "Jube.App", "Jube.Data", "Jube.Engine", "Jube.Process", "Jube.AskJooby"];

        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        [Fact]
        public void OnlyTheDecisionEvaluatorEvaluatesADecisionOnTheEngineSoEveryEvaluationIsLogged()
        {
            var separator = Path.DirectorySeparatorChar;

            var callers = roots
                .SelectMany(root => Directory.EnumerateFiles(Path.Combine(SolutionRoot(), root), "*.cs",
                    SearchOption.AllDirectories))
                .Where(p => !p.Contains($"{separator}obj{separator}") && !p.Contains($"{separator}bin{separator}"))
                .Where(p => File.ReadAllText(p).Contains(".EvaluateDecisionAsync(", StringComparison.Ordinal))
                .Select(p => Path.GetRelativePath(SolutionRoot(), p).Replace('\\', '/'))
                .OrderBy(p => p, StringComparer.Ordinal)
                .ToList();

            callers.Should().Equal("Jube.Service/Process/ProcessDecisionEvaluator.cs");
        }
    }
}
