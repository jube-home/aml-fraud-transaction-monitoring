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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class BackgroundJobRegistryConventionTests
    {
        private static readonly string[] skippedDirectories = ["bin", "obj", "node_modules", ".git", ".idea", ".vs"];

        private static readonly Regex staticRegistryUse = new(
            @"(?<![\w.])(BackgroundJobs|BackgroundQueues)\.(Register|Find|All|Names|SampleAll|Unregister|ErrorSink|DefaultRunningWarnAfter|ErrorLogInterval)\b",
            RegexOptions.Compiled);

        private static readonly Regex staticJobField = new(@"\bstatic\s+(readonly\s+)?BackgroundJob\b",
            RegexOptions.Compiled);

        private static readonly Regex settableStatic = new(@"BackgroundJobErrors\.SqlStateReader",
            RegexOptions.Compiled);

        private static IEnumerable<string> ProductionSources()
        {
            var root = PenTestPaths.RepositoryRoot;

            foreach (var project in Directory.EnumerateDirectories(root, "Jube.*", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(project);

                if (name is "Jube.Tests" or "Jube.LoadTest" || name.StartsWith("Jube.Tests", StringComparison.Ordinal))
                {
                    continue;
                }

                foreach (var file in Walk(project))
                {
                    yield return file;
                }
            }
        }

        private static IEnumerable<string> Walk(string directory)
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs"))
            {
                yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (skippedDirectories.Contains(Path.GetFileName(child), StringComparer.Ordinal))
                {
                    continue;
                }

                foreach (var file in Walk(child))
                {
                    yield return file;
                }
            }
        }

        private static List<string> Offenders(Regex pattern)
        {
            return
            [
                .. ProductionSources()
                    .Where(path => pattern.IsMatch(File.ReadAllText(path)))
                    .Select(path => Path.GetRelativePath(PenTestPaths.RepositoryRoot, path))
                    .OrderBy(path => path, StringComparer.Ordinal)
            ];
        }

        [Fact]
        public void NoProductionCodeReachesTheJobAndQueueRegistriesThroughStatics()
        {
            Offenders(staticRegistryUse).Should().BeEmpty(
                "the registries are instances (IBackgroundJobRegistry) passed through the engine's Services, the host "
                + "container or a constructor, and their options are set once when the registry is built");
        }

        [Fact]
        public void NoProductionTypeHoldsAJobInAStaticField()
        {
            Offenders(staticJobField).Should().BeEmpty(
                "a job belongs to the registry that created it, so it is registered from the injected "
                + "IBackgroundJobRegistry and held in an instance field");
        }

        [Fact]
        public void TheSqlStateReaderIsAnOptionOfTheRegistryAndNotASettableStatic()
        {
            Offenders(settableStatic).Should().BeEmpty(
                "the SQL state reader is BackgroundJobOptions.SqlStateReader, given to the registry when it is built");
        }
    }
}