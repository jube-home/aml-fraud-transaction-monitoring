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
using FluentAssertions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Engine.InlineScriptEvents;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Sandbox
{
    [Trait("Category", "Unit")]
    public sealed class SandboxExampleTests
    {
        private static string ExamplesDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "Jube.Sandbox")))
            {
                directory = directory.Parent;
            }

            return Path.Combine(directory.Required().FullName, "Jube.Sandbox", "Examples");
        }

        private static List<(string File, EntityAnalysisModelInlineScript Script)> Compiled()
        {
            return
            [
                .. Directory.GetFiles(ExamplesDirectory(), "*.cs", SearchOption.AllDirectories)
                    .OrderBy(file => file, StringComparer.Ordinal)
                    .Select((file, index) => (Path.GetFileName(file),
                        InlineScriptTestCompiler.CompileValid(index + 1, File.ReadAllText(file))))
            ];
        }

        [Fact]
        public void EveryExampleLoadsThroughTheCompilerOfTheEngine()
        {
            var compiled = Compiled();

            compiled.Should().NotBeEmpty();

            foreach (var (file, script) in compiled)
            {
                script.HookErrors.Should().BeEmpty($"{file} must load");

                (script.Hooks.Count + script.EntityAnalysisModelInlineScriptEvents.Count).Should()
                    .BePositive($"{file} must declare an event");
            }
        }

        [Fact]
        public void TheExamplesCoverEveryEvent()
        {
            Compiled().SelectMany(c => c.Script.Hooks).Select(h => h.Kind).Distinct().Should()
                .BeEquivalentTo(Enum.GetValues<InlineScriptEventKind>());
        }

        [Fact]
        public void EveryExampleIsNamedAfterItsFileAndCarriesNoComments()
        {
            foreach (var file in Directory.GetFiles(ExamplesDirectory(), "*.cs", SearchOption.AllDirectories))
            {
                var code = File.ReadAllText(file);
                var body = code[code.IndexOf("using ", StringComparison.Ordinal)..];

                body.Should().Contain($"public class {Path.GetFileNameWithoutExtension(file)} : IInlineScript");
                body.Split('\n').Should().NotContain(line => line.TrimStart().StartsWith("//") || line.Contains(" //"),
                    $"{Path.GetFileName(file)} is explained in the documentation");
            }
        }

        [Fact]
        public void ThePropertiesOfTheExamplesAreNullableSoThatAnUnsetValueIsNotAddedToThePayload()
        {
            foreach (var file in Directory.GetFiles(ExamplesDirectory(), "*.cs", SearchOption.AllDirectories))
            {
                var code = File.ReadAllText(file);

                foreach (var line in code.Split('\n').Where(l => l.Contains("{ get; set; }")))
                {
                    line.Should().Contain("? ", $"{Path.GetFileName(file)} declares {line.Trim()}");
                }
            }
        }
    }
}
