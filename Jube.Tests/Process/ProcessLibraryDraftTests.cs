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

using System.Linq;
using System.Text;
using FluentAssertions;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessLibraryDraftTests
    {
        [Fact]
        public void EveryDraftPassesTheDeploymentGuard()
        {
            var guard = new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default);

            foreach (var draft in ProcessLibrary.DemonstrationDrafts)
            {
                var inspected = guard.Inspect(new ProcessDefinitionSubmission(1, draft.Kind, draft.Name,
                    Encoding.UTF8.GetBytes(draft.Xml)));

                inspected.Findings.Select(f => f.Code).Should().BeEmpty(draft.Key);
                inspected.IsAccepted.Should().BeTrue(draft.Key);
                inspected.Definition!.DefinitionKey.Should().Be(draft.Key);
            }
        }

        [Fact]
        public void TheLibraryAndItsDraftsShowEveryProcessType()
        {
            ProcessLibrary.Definitions.Concat(ProcessLibrary.DemonstrationDrafts)
                .Select(d => d.ProcessTypeId).Where(t => t is not null).Distinct()
                .Should().BeEquivalentTo(new int?[]
                {
                    ProcessTypeRules.Case, ProcessTypeRules.Approval, ProcessTypeRules.AskJooby,
                    ProcessTypeRules.Transaction
                });
        }
    }
}
