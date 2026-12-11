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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class ReplayGateConventionTests
    {
        private static readonly Regex scatteredCheck = new(
            "ReprocessingRuleInstanceId\\s*\\??\\s*\\.\\s*(HasValue|Value)\\b",
            RegexOptions.Compiled);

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
        public void NoEngineCodeOutsideTheReplayGateTestsTheReprocessingInstanceIdDirectly()
        {
            var engine = Path.Combine(SolutionRoot(), "Jube.Engine");
            var gate = Path.Combine("EntityAnalysisModelInvoke", "Replay") + Path.DirectorySeparatorChar;

            var offenders = Directory.EnumerateFiles(engine, "*.cs", SearchOption.AllDirectories)
                .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                            && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar)
                            && !f.Contains(gate))
                .Where(f => scatteredCheck.IsMatch(File.ReadAllText(f)))
                .Select(f => Path.GetRelativePath(engine, f))
                .ToList();

            offenders.Should().BeEmpty(
                "a stage must ask context.Effects (ReplayEffects) whether an effect is allowed instead of testing the reprocessing instance id, so that every effect of a replay is declared in ReplayDeclarations");
        }
    }
}
