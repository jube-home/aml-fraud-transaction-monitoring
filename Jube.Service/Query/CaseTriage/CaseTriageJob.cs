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

using Jube.BackgroundJobs.PlatformHold;
using Jube.Data.Query.GetCaseTriageCandidatesQuery;
using System.Text.Json;
using Jube.AskJooby.Prompts;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseNarrativeCandidatesQuery;
using Jube.Data.Query.GetCaseNarrativeFactsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Service.Query.CaseTriage.Models;
using Jube.Service.Repository.AskJoobyPromptAddition;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.CaseNarrative;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.Service.Query.CaseNarrative.Models;
using log4net;

namespace Jube.Service.Query.CaseTriage
{
    public sealed class CaseTriageJob(
        ConnectionStringSource connectionString,
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseNarrativeAgent agent,
        ILog log,
        AttemptBackoff? backoff = null,
        IAskJoobySettings? settings = null)
    {
        private readonly AttemptBackoff failures = backoff ?? new AttemptBackoff();

        private const int MaximumCandidates = 5000;

        public async Task<int> RunAsync(CancellationToken token = default)
        {
            var users = Split(dynamicEnvironment.AppSettings("CaseTriageUsers"));

            var workflows = Split(dynamicEnvironment.AppSettings("CaseTriageWorkflows"))
                .Select(s => Guid.TryParse(s, out var guid) ? guid : (Guid?)null)
                .Where(w => w.HasValue).Select(s => s!.Value).ToList();

            if (workflows.Count == 0 || !agent.Available)
            {
                return 0;
            }

            var maximum = int.TryParse(dynamicEnvironment.AppSettings("CaseTriageMaximumCases"), out var parsed)
                          && parsed > 0
                ? parsed
                : 25;

            var written = 0;

            foreach (var user in users)
            {
                token.ThrowIfCancellationRequested();
                await PlatformHoldGate.WaitWithinRunAsync("CaseTriageJob:User", token).ConfigureAwait(false);

                try
                {
                    written += await TriageForUserAsync(user, workflows, maximum, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error($"CaseTriageJob: triaging as '{user}' failed.", ex);
                }
            }

            return written;
        }

        public async Task<bool> StartedWithinAsync(TimeSpan interval, CancellationToken token = default)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            return await new AskJoobyAutomatedBudgetService(dbContext)
                .StartedWithinAsync(Split(dynamicEnvironment.AppSettings("CaseTriageUsers")),
                    AskJoobyConversationOrigin.CaseTriage, interval, token)
                .ConfigureAwait(false);
        }

        private async Task<int> TriageForUserAsync(string user, List<Guid> workflows, int maximum,
            CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user, token)
                .ConfigureAwait(false);

            if (tenant is null)
            {
                log.Warn($"CaseTriageJob: user '{user}' resolves to no tenant; skipped.");

                return 0;
            }

            var repository = new CaseAgentRunRepository(dbContext);

            var candidates = await new GetCaseTriageCandidatesQuery(dbContext, tenant.Value, user)
                .ExecuteAsync(workflows, MaximumCandidates, token)
                .ConfigureAwait(false);

            var written = 0;
            var attempts = 0;

            var budgetSettings = await AskJoobyAutomatedBudgetService
                .SnapshotAsync(settings, dynamicEnvironment, tenant.Value, token).ConfigureAwait(false);

            var budget = new AskJoobyAutomatedBudgetService(dbContext);
            var budgetIsDue = true;

            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                await PlatformHoldGate.WaitWithinRunAsync("CaseTriageJob:Candidate", token).ConfigureAwait(false);

                if (attempts >= maximum)
                {
                    break;
                }

                if (budgetIsDue)
                {
                    var state = await budget.CheckAsync(tenant.Value, AskJoobyConversationOrigin.CaseTriage,
                        budgetSettings, token).ConfigureAwait(false);

                    if (state.Spent)
                    {
                        log.Warn(
                            $"CaseTriageJob: the daily budget for case triage is spent for tenant {tenant.Value} ({state.Describe()}); no further recommendation is started this cycle.");

                        break;
                    }

                    budgetIsDue = false;
                }

                if (!CaseNarrativePrompt.IsSafe(candidate.CaseKey, candidate.CaseKeyValue))
                {
                    log.Warn($"CaseTriageJob: case {candidate.CaseId} has a key that is not plain text; skipped.");

                    continue;
                }

                await using var held = await CaseNarrativeAdvisoryLock
                    .TryAcquireAsync(connectionString, $"CaseTriage|{candidate.CaseId}", token)
                    .ConfigureAwait(false);

                if (held is null)
                {
                    continue;
                }

                TriageOutcome result;

                try
                {
                    result = await TriageAsync(dbContext, repository, user, candidate, token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    log.Warn(
                        $"CaseTriageJob: the turn for case {candidate.CaseId} was cancelled before it answered; the cycle goes on to the next case.");

                    attempts++;
                    budgetIsDue = true;

                    continue;
                }

                if (result != TriageOutcome.Skipped)
                {
                    attempts++;
                    budgetIsDue = true;
                }

                if (result == TriageOutcome.Recommended)
                {
                    written++;
                }
            }

            return written;
        }

        private async Task<TriageOutcome> TriageAsync(DbContext dbContext, CaseAgentRunRepository repository,
            string user,
            GetCaseNarrativeCandidatesQueryDto candidate, CancellationToken token)
        {
            var caseKey = await new ArchiveKeyFieldResolver(dbContext,
                    ArchiveKeyFieldResolver.DeterministicEncryptor(dynamicEnvironment))
                .ResolveAsync(candidate.EntityAnalysisModelId, candidate.CaseKey, candidate.CaseKeyValue, token: token)
                .ConfigureAwait(false);

            var facts = await new GetCaseNarrativeFactsQuery(dbContext)
                .ExecuteAsync(candidate.EntityAnalysisModelId, caseKey.Predicate, candidate.CaseKey,
                    candidate.CaseKeyValue, token).ConfigureAwait(false);

            var hash = CaseNarrativeFacts.Hash(candidate, facts);

            if (await repository.GetLastFactsHashByCaseIdAsync(candidate.CaseId, token).ConfigureAwait(false) == hash)
            {
                return TriageOutcome.Skipped;
            }

            if (failures.IsBackedOff(candidate.CaseId, hash))
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug(
                        $"CaseTriageJob: case {candidate.CaseId} failed recently on these facts; stepped over until the back-off passes or the facts change.");
                }

                return TriageOutcome.Skipped;
            }

            var additions = await AskJoobyPromptAdditionLoader.LoadAsync(dbContext, candidate.TenantRegistryId, token)
                .ConfigureAwait(false);

            var prompt = PromptAdditionComposer.Append(
                CaseTriagePrompt.ForCase(candidate.CaseKey, candidate.CaseKeyValue, candidate.CaseId),
                additions.For(PromptAdditionScopes.Triage));

            await dbContext.CloseAsync().ConfigureAwait(false);

            CaseNarrativeAnswer? answer;

            try
            {
                answer = await agent.AskAsync(user, prompt,
                    CaseNarrativePrompt.PageContext("triage", candidate.CaseKey, candidate.CaseKeyValue,
                        candidate.CaseId), AskJoobyConversationOrigin.CaseTriage, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                failures.RecordFailure(candidate.CaseId, hash);

                throw;
            }

            if (answer is { Incomplete: true })
            {
                log.Warn(
                    $"CaseTriageJob: a run of the turn for case {candidate.CaseId} failed, so nothing is recommended from it; the case is not tried again on these facts for a day unless they change.");

                failures.RecordFailure(candidate.CaseId, hash);

                return TriageOutcome.Failed;
            }

            var parsed = answer is null ? null : CaseTriageAnswer.TryParse(answer.Text);

            if (answer is null || parsed is null)
            {
                log.Warn($"CaseTriageJob: no usable recommendation for case {candidate.CaseId}.");

                failures.RecordFailure(candidate.CaseId, hash);

                return TriageOutcome.Failed;
            }

            await repository.InsertSupersedingAsync(new CaseAgentRun
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = candidate.TenantRegistryId,
                CaseId = candidate.CaseId,
                RecommendedOutcomeId = (short)parsed.OutcomeId,
                Rationale = parsed.Rationale,
                Evidence = parsed.Evidence.Count == 0 ? null : JsonSerializer.Serialize(parsed.Evidence),
                FactsHash = hash,
                AskJoobyConversationId = answer.ConversationId,
                ModelName = answer.ModelName is { Length: > 200 } name ? name[..200] : answer.ModelName,
                AgentDefinitionHash = CaseTriagePrompt.DefinitionHash(prompt),
                StateId = (short)CaseAgentRunState.Pending,
                CreatedDate = DateTime.UtcNow
            }, token).ConfigureAwait(false);

            await new CaseEventRepository(dbContext, user).InsertAsync(new CaseEvent
            {
                CaseId = candidate.CaseId,
                CaseKey = candidate.CaseKey,
                CaseKeyValue = candidate.CaseKeyValue,
                CaseEventTypeId = CaseEventRepository.TriageRecommendedEventTypeId,
                After = parsed.OutcomeId.ToString(System.Globalization.CultureInfo.InvariantCulture)
            }, token).ConfigureAwait(false);

            failures.Clear(candidate.CaseId, hash);

            return TriageOutcome.Recommended;
        }

        private static string[] Split(string? value)
        {
            return (value ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries
                                                      | StringSplitOptions.TrimEntries);
        }
    }
}