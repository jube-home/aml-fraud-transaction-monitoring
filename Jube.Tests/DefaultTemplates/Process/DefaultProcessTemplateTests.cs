/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProcessTemplateTests(DatabaseFixture fx)
    {
        private static readonly string[] expectedKeys =
        [
            "decision-review", "decision-two-reviews", "approval-review", "escalate-on-breach", "request-information",
            "triage-new-case", "platform-health-review", "review_routing", "sanctions-hit-adjudication",
            "source-of-funds-request", "enhanced-due-diligence", "adverse-media-and-pep-review", "periodic-kyc-refresh",
            "suspicious-activity-report-filing", "card-fraud-customer-confirmation", "chargeback-handling",
            "dormant-account-reactivation", "model-change-control", "rule-tuning-approval", "case-qa-sampling",
            "alert-backlog-escalation", "payment-hold-decision", "intake-form-routing", "case-evidence-snapshot",
            "case-summary-by-language-model"
        ];

        private static readonly ProcessDefinitionGuard guard = new(tools: ProcessToolRegistry.Default);

        private async Task<List<DefaultProcessDefinition>> TemplatesAsync()
        {
            await using var dbContext = fx.GetDbContext();

            return
            [
                .. (await new DefaultProcessDefinitionRepository(dbContext).GetAsync())
                .Where(w => !w.Key.StartsWith("zz-default-process-", StringComparison.Ordinal))
            ];
        }

        [Fact]
        public async Task TheTemplateSeedHoldsEveryLibraryProcessAndNothingElseAsync()
        {
            var templates = await TemplatesAsync();

            templates.Select(s => s.Key).Should().BeEquivalentTo(expectedKeys);
            templates.Should().HaveCount(25);
            templates.Select(s => s.Key).Should().NotContain([
                ProcessLibrary.AskJoobyQuestionDraftKey, ProcessLibrary.FlaggedTransactionDraftKey
            ]);
        }

        [Fact]
        public async Task EveryTemplateHasAStableGuidWithinTheColumnLimitsAndIsProductDataAsync()
        {
            foreach (var template in await TemplatesAsync())
            {
                template.Guid.Should()
                    .Be(DefaultProcessTemplateSource.TemplateGuid((byte)template.KindId, template.Key));
                template.Key.Length.Should().BeLessThanOrEqualTo(64);
                template.Name.Length.Should().BeInRange(1, 100);
                template.Description.Length.Should().BeInRange(1, 900);
                template.CreatedUser.Should().Be("Administrator");
                template.Deleted.Should().Be(0);
            }
        }

        [Fact]
        public async Task EveryTemplatePassesTheGuardAndItsStoredOutputsAreWhatTheGuardComputesNowAsync()
        {
            foreach (var template in await TemplatesAsync())
            {
                var inspected = guard.Inspect(new ProcessDefinitionSubmission(0, (ProcessDefinitionKind)template.KindId,
                    template.Name, Encoding.UTF8.GetBytes(template.Content)));

                inspected.IsAccepted.Should().BeTrue(template.Key);

                var guarded = inspected.Definition!;

                template.ContentHash.Should().Be(guarded.ContentHash, template.Key);
                template.GuardVersion.Should().Be(guarded.GuardVersion, template.Key);
                template.HistoryTimeToLiveDays.Should().Be(guarded.HistoryTimeToLiveDays, template.Key);
                template.TopicsJson.Should()
                    .Be(Jube.Service.Repository.ProcessDefinition.ProcessDefinitionMapper.ToJson(guarded.Topics),
                        template.Key);
                template.CalledKeysJson.Should()
                    .Be(
                        Jube.Service.Repository.ProcessDefinition.ProcessDefinitionMapper.ToJson(
                            guarded.CalledDefinitionKeys), template.Key);
                template.DecisionKeysJson.Should()
                    .Be(Jube.Service.Repository.ProcessDefinition.ProcessDefinitionMapper.ToJson(guarded.DecisionKeys),
                        template.Key);
            }
        }

        [Fact]
        public async Task EveryProcessAndDecisionAProcessCallsIsItselfATemplateAsync()
        {
            var templates = await TemplatesAsync();
            var processKeys = templates.Where(w => w.KindId == 1).Select(s => s.Key).ToHashSet();
            var decisionKeys = templates.Where(w => w.KindId == 2).Select(s => s.Key).ToHashSet();

            foreach (var template in templates)
            {
                foreach (var called in Json(template.CalledKeysJson))
                {
                    processKeys.Should().Contain(called, $"{template.Key} calls {called}");
                }

                foreach (var decision in Json(template.DecisionKeysJson))
                {
                    decisionKeys.Should().Contain(decision, $"{template.Key} refers to {decision}");
                }
            }
        }

        [Fact]
        public async Task EveryCandidateGroupNamesOnlyTheRolesTheDefaultRolesProvideAsync()
        {
            var roles = new HashSet<string>(StringComparer.Ordinal)
            {
                "Administrator", "Process Reviewer", "Process Supervisor", "Process Analyst"
            };

            foreach (var template in await TemplatesAsync())
            {
                foreach (Match match in Regex.Matches(template.Content, "candidateGroups=\"([^\"]*)\""))
                {
                    foreach (var group in match.Groups[1].Value.Split(',',
                                 StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                    {
                        roles.Should().Contain(group, $"{template.Key} routes a task to {group}");
                    }
                }
            }
        }

        [Fact]
        public async Task NoTemplateNamesTheExampleModelItsWorkflowOrAFormThatProvisioningDoesNotCreateAsync()
        {
            var forms = new[] { ProcessLibrary.PlatformHealthStartFormGuid, ProcessScenarioLibrary.IntakeFormGuid };
            var needingForms = new List<string>();

            foreach (var template in await TemplatesAsync())
            {
                template.Content.Should().NotContain("90c425fd-101a-420b-91d1-cb7a24a969cc", template.Key);
                template.Content.Should().NotContain("Detailed Account Financial Transactions", template.Key);

                if (forms.Any(a => template.Content.Contains(a, StringComparison.OrdinalIgnoreCase)))
                {
                    needingForms.Add(template.Key);
                }
            }

            needingForms.Should()
                .BeEquivalentTo(ProcessLibrary.PlatformHealthReviewKey, ProcessScenarioLibrary.IntakeFormKey);
        }

        private static IEnumerable<string> Json(string? json)
        {
            return string.IsNullOrWhiteSpace(json)
                ? []
                : Newtonsoft.Json.JsonConvert.DeserializeObject<List<string>>(json) ?? [];
        }
    }
}