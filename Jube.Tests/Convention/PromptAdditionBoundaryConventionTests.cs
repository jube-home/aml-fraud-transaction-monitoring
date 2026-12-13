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
using Xunit;

namespace Jube.Test.Convention
{
    [Trait("Category", "Convention")]
    public sealed class PromptAdditionBoundaryConventionTests
    {
        private static string Root()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Jube.Data", "Jube.Data.csproj")))
            {
                directory = directory.Parent;
            }

            return directory!.FullName;
        }

        private static string[] Sources(string project)
        {
            return
            [
                .. Directory.EnumerateFiles(Path.Combine(Root(), project), "*.cs", SearchOption.AllDirectories)
                    .Where(w => !w.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar)
                                && !w.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar))
            ];
        }

        [Fact]
        public void NoAgentToolCanReadOrWritePromptAdditionsSoAnInjectedAgentCannotRewriteItsOwnGuidance()
        {
            var offenders = Sources("Jube.Service").Concat(Sources("Jube.AskJooby"))
                .Where(w => w.Contains("AskJoobyPromptAddition", StringComparison.Ordinal)
                            || w.Contains("PromptAddition", StringComparison.Ordinal))
                .Where(w => File.ReadAllText(w).Contains("[ServiceOperation", StringComparison.Ordinal)
                            || File.ReadAllText(w).Contains("AgentToolDefinition", StringComparison.Ordinal))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [Fact]
        public void TheValidatorAndTheGuardPromptsAreNeverBuiltWithPromptAdditions()
        {
            var validator =
                File.ReadAllText(Path.Combine(Root(), "Jube.AskJooby", "Security", "AskJoobyInjectionGuard.cs"));

            validator.Should().NotContain("PromptAddition");

            var service = File.ReadAllText(Path.Combine(Root(), "Jube.Service", "AskJoobyConversation",
                "AskJoobyConversationService.cs"));

            var validatorMethod =
                service[
                    service.IndexOf("IAsyncEnumerable<AgentStreamItem> RunValidatorSubAgentStreamingAsync(",
                        StringComparison.Ordinal)..];
            validatorMethod =
                validatorMethod[
                    ..validatorMethod.IndexOf("Task<GovernedMove> MoveNextGovernedAsync(", StringComparison.Ordinal)];

            validatorMethod.Should().NotContain("PromptAdditions");
        }

        [Fact]
        public void NothingReadsTheSupersededErrataTableAnyMore()
        {
            var offenders = Sources("Jube.Service").Concat(Sources("Jube.AskJooby")).Concat(Sources("Jube.App"))
                .Where(w => !w.Contains("DynamicSqlTableAccess", StringComparison.Ordinal))
                .Where(w => Regex.IsMatch(File.ReadAllText(w), @"AskJoobyErrata\b|\bErrata\b"))
                .ToList();

            offenders.Should().BeEmpty();
        }

        [Fact]
        public void PromptAdditionTablesAreDeniedToAgentWrittenSql()
        {
            var validator = File.ReadAllText(Path.Combine(Root(), "Jube.Data", "Reporting", "PostgresSqlValidator.cs"));

            validator.Should().Contain("\"AskJoobyPromptAddition\"").And.Contain("\"AskJoobyPromptAdditionVersion\"");
        }

        [Fact]
        public void TheNarrativeAndTriageJobsAppendTheirAdditionsAfterTheFixedPromptNeverBeforeIt()
        {
            var narrative = File.ReadAllText(Path.Combine(Root(), "Jube.Service", "Query", "CaseNarrative",
                "CaseNarrativeJob.cs"));
            var triage =
                File.ReadAllText(Path.Combine(Root(), "Jube.Service", "Query", "CaseTriage", "CaseTriageJob.cs"));

            narrative.Should().Contain("PromptAdditionComposer.Append(CaseNarrativePrompt.Narrative");
            narrative.Should().Contain("PromptAdditionComposer.Append(CaseNarrativePrompt.Retry(problems)");
            triage.Should().Contain("PromptAdditionComposer.Append(");
            triage.Should().Contain("CaseTriagePrompt.DefinitionHash(prompt)");
        }
    }
}