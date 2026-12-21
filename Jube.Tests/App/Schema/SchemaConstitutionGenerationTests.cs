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
using FluentAssertions;
using Jube.App.Schema;
using Jube.Schema.Constitution.Models;
using Jube.Schema.Rendering;
using Jube.Test.Schema.Rendering;
using Xunit;

namespace Jube.Test.App.Schema
{
    [Trait("Category", "Unit")]
    public sealed class SchemaConstitutionGenerationTests : IDisposable
    {
        private readonly string root =
            Path.Combine(Path.GetTempPath(), "jube-schema-command-" + Guid.NewGuid().ToString("N"));

        public SchemaConstitutionGenerationTests()
        {
            Directory.CreateDirectory(root);
        }

        public void Dispose()
        {
            Directory.Delete(root, true);
        }

        private static ConstitutionResult Result()
        {
            var joined = SyntheticPages.Joined("""CREATE TABLE "A" ("Id" integer PRIMARY KEY)""");

            return new ConstitutionResult(joined.Description, joined, SchemaPageBuilder.Build(joined),
                new Dictionary<string, double> { ["read"] = 1, ["join"] = 2 });
        }

        private static (int Code, List<string> Output, List<string> Errors) Run(Dictionary<string, string> environment,
            params string[] args)
        {
            var output = new List<string>();
            var errors = new List<string>();

            var code = SchemaConstitutionGeneration.Run(args, output.Add, errors.Add, environment.GetValueOrDefault,
                Result);

            return (code, output, errors);
        }

        [Theory]
        [InlineData("--schema-constitute", true)]
        [InlineData("--schema-check", true)]
        [InlineData("--rag-corpus", false)]
        [InlineData("--wire-generate", false)]
        [InlineData("--urls", false)]
        public void OnlyTheTwoSchemaFlagsTakeTheApplicationOutOfServingMode(string flag, bool handled)
        {
            SchemaConstitutionGeneration.Handles([flag, root]).Should().Be(handled);
        }

        [Fact]
        public void ARepositoryRootThatIsNotADirectoryIsRefusedWithExitCodeTwo()
        {
            var (code, _, errors) = Run([], "--schema-constitute", Path.Combine(root, "missing"));

            code.Should().Be(2);
            errors.Should().ContainSingle().Which.Should().Contain("repository root");
            Run([], "--schema-constitute").Code.Should().Be(2);
        }

        [Fact]
        public void GeneratingWritesThePagesUnderDocsSchemaThenReportsThemCurrentTheSecondTime()
        {
            var first = Run([], "--schema-constitute", root);
            var second = Run([], "--schema-constitute", root);

            first.Code.Should().Be(0);
            first.Output.Should().Contain(l => l.Contains("wrote 3", StringComparison.Ordinal));
            first.Output.Should().Contain(l =>
                l.Contains("RESULT: the schema pages were regenerated", StringComparison.Ordinal));
            Directory.EnumerateFiles(Path.Combine(root, "docs", "Schema"), "*.md", SearchOption.AllDirectories).Should()
                .HaveCount(3);

            second.Output.Should().Contain(l => l.Contains("wrote 0", StringComparison.Ordinal));
            second.Output.Should()
                .Contain(l => l.Contains("RESULT: the schema pages are current", StringComparison.Ordinal));
        }

        [Fact]
        public void TheBannerNamesThePhaseTimingsAndSaysNoDatabaseIsRead()
        {
            var (_, output, _) = Run([], "--schema-constitute", root);

            output.Should().Contain(l => l.Contains("no database is read", StringComparison.Ordinal));
            output.Should().Contain(l => l.Contains("Timings (ms): read 1, join 2.", StringComparison.Ordinal));
        }

        [Fact]
        public void CheckingNeverWritesAndReportsStalePagesAsAWarningInTheFormatMsBuildReadsWithExitCodeZero()
        {
            var (code, output, errors) = Run([], "--schema-check", root);

            code.Should().Be(0);
            errors.Should().BeEmpty();
            output.Should().Contain(l =>
                l.StartsWith("Jube.Schema : warning JUBESCHEMA001:", StringComparison.Ordinal));
            Directory.Exists(Path.Combine(root, "docs")).Should().BeFalse();
        }

        [Fact]
        public void StrictCurrentTurnsTheStaleWarningIntoAnErrorWithExitCodeOne()
        {
            var (code, _, errors) = Run([], "--schema-check", root, "--strict-current");

            code.Should().Be(1);
            errors.Should().ContainSingle().Which.Should().StartWith("Jube.Schema : error JUBESCHEMA001:");
        }

        [Fact]
        public void WithContinuousIntegrationSetTheGenerateFlagOnlyChecksAndWritesNothing()
        {
            var (code, output, _) =
                Run(new Dictionary<string, string> { ["CI"] = "true" }, "--schema-constitute", root);

            code.Should().Be(0);
            output.Should().Contain(l => l.Contains("check starting", StringComparison.Ordinal));
            Directory.Exists(Path.Combine(root, "docs")).Should().BeFalse();
        }

        [Fact]
        public void CheckingSaysCurrentOnlyWhenThePagesMatchAndAHandEditMakesThemStaleAgain()
        {
            Run([], "--schema-constitute", root);

            Run([], "--schema-check", root).Output.Should()
                .Contain(l => l.Contains("are current", StringComparison.Ordinal));

            File.AppendAllText(Path.Combine(root, "docs", "Schema", "index.md"), "edited\n");

            Run([], "--schema-check", root).Output.Should()
                .Contain(l => l.Contains("JUBESCHEMA001", StringComparison.Ordinal));
        }

        [Fact]
        public void AHandWrittenPageAtAGeneratedPathStopsTheRunWithErrorZeroAndExitCodeOne()
        {
            var path = Path.Combine(root, "docs", "Schema", "index.md");

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, "---\ntitle: Mine\n---\n");

            var (code, _, errors) = Run([], "--schema-constitute", root);

            code.Should().Be(1);
            errors.Should().ContainSingle().Which.Should().Contain("JUBESCHEMA000").And.Contain("hand-written");
        }

        [Fact]
        public void TheApplicationHandlesTheFlagBeforeTheWebHostIsBuiltAndReturnsInsteadOfServing()
        {
            var source =
                File.ReadAllText(Path.Combine(Security.PenTest.PenTestPaths.RepositoryRoot, "Jube.App", "Program.cs"));

            var handled = source.IndexOf("Schema.SchemaConstitutionGeneration.Handles(args)", StringComparison.Ordinal);
            var host = source.IndexOf("CreateHostBuilder(args).Build()", StringComparison.Ordinal);

            handled.Should().BeGreaterThan(0).And.BeLessThan(host);
            source[handled..host].Should().Contain("return;");
        }
    }
}