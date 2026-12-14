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
    public sealed class TokenNameEscapeConventionTests
    {
        private const string HowToEscapeAName =
            "A name that is used as a token is escaped once, at write, with Jube.Data.Naming.TokenName.Escape in C# "
            + "or naming/tokenName.ts in the Vue application. Do not add another space or character replace; the "
            + "sites allowed here are kept on purpose, each for the reason named beside it, and only ever shrink.";

        private static readonly Regex serverEscape = new(
            """Replace\(\s*"\s"\s*,\s*"_"\s*\)|Replace\(\s*'\s'\s*,\s*'_'\s*\)|\[\^A-Za-z0-9_\]|\[\^a-zA-Z0-9_\]""",
            RegexOptions.Compiled);

        private static readonly Regex browserEscape = new(
            """replace(All)?\(\s*(/\\s\+?/g|/ /g|'\s'|"\s")\s*,\s*['"]_['"]\s*\)|\[\^A-Za-z0-9_\]|\[\^a-zA-Z0-9_\]""",
            RegexOptions.Compiled);

        private const string GatewayRuleLabel =
            "Rule H: a gateway rule's name is a label stored as typed (it is not escaped at write) and is read as the "
            + "key of its performance counters; TokenName would also replace a hyphen or a dot, which would rename the "
            + "counter of an existing gateway rule.";

        private const string ModelLabel =
            "Rule H: a model's name is a label stored as typed (it is not escaped at write); the engine reads a space "
            + "as _ in it, and TokenName would also replace a hyphen or a dot, which would rename an existing model "
            + "in the engine's own state.";

        private const string ProcessVariablePrefix =
            "Owner decision: the process variable prefix comes from the BPMN activity id at run time, not a stored "
            + "name. The C# rule lives once in Jube.Process.Abstractions.ProcessVariableNames, which the worker, the "
            + "guard and the services call; the editor keeps one ASCII mirror, held to it by a shared fixture.";

        private const string FormFieldName =
            "A version 1 template's field name becomes a form field name, which FormCompiler holds to ASCII; "
            + "TokenName would keep letters of other alphabets and a leading _, which the compiler refuses.";

        private const string InternalKey =
            "Not a stored name: Ask Jooby planning folds free text into an internal lookup key.";

        private const string PreFlattenMigration =
            "A pre-flatten migration helper that wrote its own script names once; it is not run on new code.";

        private static readonly Dictionary<string, (int Count, string Justification)> allowedServerEscapes =
            new(StringComparer.Ordinal)
            {
                ["Jube.AskJooby/Planning/PlanText.cs"] = (1, InternalKey),
                ["Jube.Engine/EntityAnalysisModelManager/EntityAnalysisModel/Context/Extensions/SyncEntityAnalysisModelGatewayRulesExtensions.cs"] =
                    (1, GatewayRuleLabel),
                ["Jube.Engine/EntityAnalysisModelManager/EntityAnalysisModel/Context/Utilities/EntityAnalysisModelRecordMapper.cs"] =
                    (1, ModelLabel),
                ["Jube.Migrations/Branches/AbstractionCalculationCoderOnly/AbstractionCalculationScriptBuilder.cs"] =
                    (1, PreFlattenMigration),
                ["Jube.Process/Abstractions/ProcessVariableNames.cs"] = (1, ProcessVariablePrefix),
                ["Jube.Service/Charts/Datasource/Template/VersionOneTemplateReader.cs"] = (1, FormFieldName)
            };

        private static readonly Dictionary<string, (int Count, string Justification)> allowedBrowserEscapes =
            new(StringComparer.Ordinal)
            {
                ["Jube.App/Vue/src/process/editor/conditions.ts"] = (1, ProcessVariablePrefix)
            };

        private static readonly HashSet<string> excludedDirectories = new(StringComparer.Ordinal)
        {
            "bin", "obj", "node_modules", ".claude", ".git", ".idea", ".vs", "worktrees", "__tests__", "generated"
        };

        private static string Root => PenTestPaths.RepositoryRoot;

        private static IEnumerable<string> ServerSources()
        {
            return Directory.EnumerateDirectories(Root, "Jube.*", SearchOption.TopDirectoryOnly)
                .Where(w => Path.GetFileName(w) != "Jube.Tests")
                .SelectMany(directory => Walk(directory, "*.cs"));
        }

        private static IEnumerable<string> BrowserSources()
        {
            var source = Path.Combine(Root, "Jube.App", "Vue", "src");

            return Walk(source, "*.ts").Concat(Walk(source, "*.vue"));
        }

        private static IEnumerable<string> Walk(string directory, string pattern)
        {
            foreach (var file in Directory.EnumerateFiles(directory, pattern))
            {
                yield return file;
            }

            foreach (var child in Directory.EnumerateDirectories(directory))
            {
                if (excludedDirectories.Contains(Path.GetFileName(child)))
                {
                    continue;
                }

                foreach (var file in Walk(child, pattern))
                {
                    yield return file;
                }
            }
        }

        private static Dictionary<string, int> Escapes(IEnumerable<string> files, Regex pattern)
        {
            return files
                .Select(file => (Path: Path.GetRelativePath(Root, file).Replace('\\', '/'),
                    Count: pattern.Count(File.ReadAllText(file))))
                .Where(w => w.Count > 0)
                .ToDictionary(k => k.Path, v => v.Count, StringComparer.Ordinal);
        }

        private static Dictionary<string, int> Counts(Dictionary<string, (int Count, string Justification)> allowances)
        {
            return allowances.ToDictionary(k => k.Key, v => v.Value.Count, StringComparer.Ordinal);
        }

        [Fact]
        public void NoServerCodeEscapesANameOutsideTheKeptSites()
        {
            var found = Escapes(ServerSources(), serverEscape);

            found.Should().ContainKey("Jube.AskJooby/Planning/PlanText.cs", "the scan must find the product sources");
            found.Should().BeEquivalentTo(Counts(allowedServerEscapes), HowToEscapeAName);
        }

        [Fact]
        public void NoBrowserCodeEscapesANameOutsideTheKeptSites()
        {
            var found = Escapes(BrowserSources(), browserEscape);

            found.Should().BeEquivalentTo(Counts(allowedBrowserEscapes), HowToEscapeAName);
        }

        [Fact]
        public void EveryAllowedEscapeNamesItsJustification()
        {
            allowedServerEscapes.Concat(allowedBrowserEscapes)
                .Should().OnlyContain(o => o.Value.Count > 0 && !string.IsNullOrWhiteSpace(o.Value.Justification));
        }
    }
}