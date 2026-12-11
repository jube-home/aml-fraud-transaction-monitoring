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
using System.Reflection;
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Test.Security.PenTest;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class NoHostedServiceConventionTests
    {
        private const string HowToRunBackgroundWork =
            "Background work is a plain class with a StartAsync(CancellationToken) method, registered with "
            + "AddSingleton and started from a ComposeJobs list in Startup, with BackgroundJobLoop.RunAsync for a "
            + "periodic job. The framework must not start it.";

        private static readonly Regex hostedService = new(
            @"\bIHostedService\b|\bIHostedLifecycleService\b|\bBackgroundService\b|\bAddHostedService\b",
            RegexOptions.Compiled);

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees"
        };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static IEnumerable<string> ProductionSources()
        {
            return Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly)
                .Where(w => Path.GetFileName(w) != "Jube.Tests")
                .SelectMany(Walk);
        }

        private static IEnumerable<string> Walk(string directory)
        {
            foreach (var file in Directory.EnumerateFiles(directory, "*.cs"))
            {
                yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (excludedDirectories.Contains(Path.GetFileName(child)))
                {
                    continue;
                }

                foreach (var file in Walk(child))
                {
                    yield return file;
                }
            }
        }

        private static IEnumerable<Type> JubeTypes()
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var dll in Directory.EnumerateFiles(AppContext.BaseDirectory, "Jube.*.dll"))
            {
                var name = Path.GetFileNameWithoutExtension(dll);

                if (name.StartsWith("Jube.Test", StringComparison.Ordinal) || !seen.Add(name))
                {
                    continue;
                }

                Type[] types;

                try
                {
                    types = Assembly.LoadFrom(dll).GetTypes();
                }
                catch (ReflectionTypeLoadException ex)
                {
                    types = [.. ex.Types.OfType<Type>()];
                }
                catch (Exception ex) when (ex is BadImageFormatException or FileLoadException or FileNotFoundException)
                {
                    continue;
                }

                foreach (var type in types)
                {
                    yield return type;
                }
            }
        }

        [Fact]
        public void NoJubeTypeIsAHostedService()
        {
            var types = JubeTypes().ToList();

            types.Should().Contain(t => t.Name == "SvirfdStartup", "the scan must find the product types");

            types.Where(w => w.IsClass && typeof(IHostedService).IsAssignableFrom(w))
                .Select(s => s.FullName)
                .Should().BeEmpty(HowToRunBackgroundWork);
        }

        [Fact]
        public void NoJubeSourceDeclaresOrRegistersAHostedService()
        {
            var sources = ProductionSources().ToList();

            sources.Should().Contain(w => w.EndsWith("Startup.cs", StringComparison.Ordinal));

            sources.Where(w => hostedService.IsMatch(File.ReadAllText(w)))
                .Select(s => Path.GetRelativePath(Root, s).Replace('\\', '/'))
                .Should().BeEmpty(HowToRunBackgroundWork);
        }

        [Theory]
        [InlineData("public sealed class Probe : IHostedService")]
        [InlineData("public sealed class Probe : IHostedLifecycleService")]
        [InlineData("public sealed class Probe(ILog log) : BackgroundService")]
        [InlineData("services.AddHostedService<Probe>();")]
        [InlineData("services.AddHostedService(_ => new Probe());")]
        public void TheSourceScanSeesEveryShapeOfAHostedService(string source)
        {
            hostedService.IsMatch(source).Should().BeTrue();
        }
    }
}
