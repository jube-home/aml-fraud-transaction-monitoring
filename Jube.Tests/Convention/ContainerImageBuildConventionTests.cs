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
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Unit")]
    public sealed class ContainerImageBuildConventionTests
    {
        private static readonly string[] scannedExtensions = [".cs", ".md", ".markdown", ".yml", ".yaml"];

        private static readonly string[] skippedDirectories =
        [
            "bin", "obj", "node_modules", "TestResults", "packages", "Accord.Core", "Accord.Genetic",
            "Accord.MachineLearning", "Accord.Math", "Accord.Math.Core", "Accord.Neuro", "Accord.Statistics"
        ];

        private static string SolutionRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Join(directory.FullName, "Jube.App", "Jube.App.csproj")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static IEnumerable<string> ScannerInput(string root)
        {
            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                var directory = stack.Pop();

                foreach (var sub in Directory.EnumerateDirectories(directory))
                {
                    var name = Path.GetFileName(sub);
                    var relative = Path.GetRelativePath(root, sub).Replace('\\', '/');

                    if (name.StartsWith('.') || skippedDirectories.Contains(name) || relative == "Jube.App/Rag/Corpus")
                    {
                        continue;
                    }

                    stack.Push(sub);
                }

                foreach (var file in Directory.EnumerateFiles(directory)
                             .Where(file => scannedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase)))
                {
                    yield return Path.GetRelativePath(root, file).Replace('\\', '/');
                }
            }
        }

        private static bool Ignored(IReadOnlyList<(bool Negated, Regex Pattern)> rules, string path)
        {
            var ignored = false;

            foreach (var (negated, pattern) in rules)
            {
                if (pattern.IsMatch(path))
                {
                    ignored = !negated;
                }
            }

            return ignored;
        }

        private static List<(bool Negated, Regex Pattern)> Rules(string file)
        {
            var rules = new List<(bool, Regex)>();

            foreach (var raw in File.ReadAllLines(file).Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#'))
            {
                var negated = raw[0] == '!';
                var text = negated ? raw[1..] : raw;
                text = text.TrimEnd('/');

                // codeql[cs/stringbuilder-creation-in-loop]
                var expression = new System.Text.StringBuilder("^");

                for (var i = 0; i < text.Length; i++)
                {
                    switch (text[i])
                    {
                        case '*' when i + 1 < text.Length && text[i + 1] == '*':
                            if (i + 2 < text.Length && text[i + 2] == '/')
                            {
                                expression.Append("(?:.*/)?");
                                i += 2;
                            }
                            else
                            {
                                expression.Append(".*");
                                i += 1;
                            }

                            break;
                        case '*':
                            expression.Append("[^/]*");
                            break;
                        default:
                            expression.Append(Regex.Escape(text[i].ToString()));
                            break;
                    }
                }

                expression.Append("(?:/.*)?$");
                rules.Add((negated, new Regex(expression.ToString(), RegexOptions.Compiled)));
            }

            return rules;
        }

        [Fact]
        public void TheImageBuildContextLetsEverythingTheChunkerScansThrough()
        {
            var root = SolutionRoot();
            var rules = Rules(Path.Join(root, "Jube.App", "Dockerfile.dockerignore"));

            var input = ScannerInput(root).ToList();

            input.Count.Should().BeGreaterThan(1000);

            input.Where(path => Ignored(rules, path)).Should().BeEmpty(
                "the image build chunks the same files at the same paths as a developer build, or it computes different hashes");
        }

        [Fact]
        public void TheImageBuildContextCarriesTheCorpusAndTheOtherDockerfilesContextsDoNot()
        {
            var root = SolutionRoot();

            Ignored(Rules(Path.Join(root, "Jube.App", "Dockerfile.dockerignore")),
                    "Jube.App/Rag/Corpus/docs/x.md/index.msgpack")
                .Should().BeFalse();

            Ignored(Rules(Path.Join(root, ".dockerignore")), "Jube.App/Rag/Corpus/docs/x.md/index.msgpack")
                .Should().BeTrue();

            Ignored(Rules(Path.Join(root, ".dockerignore")), "docs/index.md").Should().BeTrue();
        }

        [Fact]
        public void TheDockerfileRestoresFromAPatternThatCannotRotAndShipsTheCorpusAsItsOwnLayerBeforeTheApplication()
        {
            var dockerfile = File.ReadAllText(Path.Join(SolutionRoot(), "Jube.App", "Dockerfile"));

            dockerfile.Should().Contain("COPY --parents Directory.Build.props **/*.csproj ./");
            Regex.IsMatch(dockerfile, "COPY \\[\"[^\"]*\\.csproj\"").Should().BeFalse();

            var corpus = dockerfile.IndexOf("COPY --link --chown=$APP_UID:$APP_UID", StringComparison.Ordinal);
            var application = dockerfile.IndexOf("COPY --from=publish /app/publish .", StringComparison.Ordinal);

            corpus.Should().BeGreaterThan(0);
            corpus.Should().BeLessThan(application);
            dockerfile.Should().Contain("/app/Rag/Corpus/");
            dockerfile.Should().Contain("ARG RagStrictCurrent=false");
            dockerfile.Should().Contain("ARG RagStrictVectors=false");
            Regex.Count(dockerfile,
                    Regex.Escape("-p:SchemaCheck=$RagStrictCurrent -p:SchemaStrictCurrent=$RagStrictCurrent"))
                .Should().Be(2, "both the build and the publish check the schema pages in a strict image build");
            dockerfile.Should().Contain("COPY --exclude=Jube.App/Rag/Corpus . .");
            dockerfile.Should().NotContain("AskJoobyEmbeddingApiKey");
        }
    }
}