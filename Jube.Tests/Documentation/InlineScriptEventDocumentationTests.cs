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
using Jube.Engine.Attributes.Events;
using Jube.Engine.InlineScriptEvents;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Documentation
{
    [Trait("Category", "Unit")]
    public sealed class InlineScriptEventDocumentationTests
    {
        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "docs")))
            {
                directory = directory.Parent;
            }

            return directory.Required().FullName;
        }

        private static string Page()
        {
            return File.ReadAllText(Path.Combine(Root(), "docs", "Configuration", "Models", "InlineScriptEvents",
                "index.md")).Replace("\r\n", "\n");
        }

        [Fact]
        public void EveryExampleOfTheSandboxIsListedOnThePageAsItIsInTheFile()
        {
            var page = Page();
            var examples = Path.Combine(Root(), "Jube.Sandbox", "Examples");

            foreach (var file in Directory.GetFiles(examples, "*.cs", SearchOption.AllDirectories))
            {
                var code = File.ReadAllText(file).Replace("\r\n", "\n");
                var listing = code[code.IndexOf("using ", StringComparison.Ordinal)..].TrimEnd('\n');
                var relative = Path.GetRelativePath(examples, file).Replace('\\', '/');

                page.Should().Contain($"```csharp\n{listing}\n```", $"{relative} must be listed as it is in the file");
                page.Should().Contain($"`Jube.Sandbox/Examples/{relative}`");
            }
        }

        [Fact]
        public void EveryEventHasASectionAndARowInTheTableOfEvents()
        {
            var page = MarkdownText.Unpadded(Page());

            var attributes = typeof(InlineScriptEventAttribute).Assembly.GetTypes()
                .Where(t => !t.IsAbstract && typeof(InlineScriptEventAttribute).IsAssignableFrom(t))
                .Select(t => t.Name)
                .ToList();

            attributes.Should().HaveCount(Enum.GetValues<InlineScriptEventKind>().Length);

            foreach (var attribute in attributes)
            {
                page.Should().Contain($"\n### {attribute}\n");
                page.Should().Contain($"| [{attribute}](#{attribute.ToLowerInvariant()}) |");
            }
        }

        [Fact]
        public void ThePhasesGivenForEachEventAreThePhasesTheEngineRaises()
        {
            var page = MarkdownText.Unpadded(Page());

            foreach (var (kind, descriptor) in InlineScriptEventCatalogue.All)
            {
                var section = page[page.IndexOf($"\n### {kind}Event\n", StringComparison.Ordinal)..];
                var phases = section[section.IndexOf("| Phases | ", StringComparison.Ordinal)..].Split('\n')[0];

                var expected = descriptor is { Before: true, After: true }
                    ? "Before and After"
                    : descriptor.Before
                        ? "Before only"
                        : "After only";

                phases.Should().StartWith($"| Phases | {expected}", $"{kind}Event");
            }
        }
    }
}
