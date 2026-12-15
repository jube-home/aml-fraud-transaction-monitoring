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
using Jube.AskJooby.Prompts;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query.GetCaseNarrativeCandidatesQuery;
using Jube.Data.Query.GetCaseNarrativeFactsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Service.Repository.AskJoobyPromptAddition;
using Jube.Service.Query.AskJoobyAutomatedBudget;
using Jube.Service.Query.CaseNarrative.Interfaces;
using Jube.Service.Query.CaseNarrative.Models;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.AskJooby.Settings.Interfaces;
using log4net;

namespace Jube.Service.Query.CaseNarrative
{
    public sealed class CaseNarrativeJob(
        ConnectionStringSource connectionString,
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ICaseNarrativeAgent agent,
        ILog log,
        AttemptBackoff? backoff = null,
        IAskJoobySettings? settings = null)
    {
        private readonly AttemptBackoff failures = backoff ?? new AttemptBackoff();

        private const int MaximumCandidates = 5000;
        private const int MaximumAnswerLength = 20000;

        public async Task<int> RunNarrativesAsync(CancellationToken token = default)
        {
            if (!agent.Available)
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug("CaseNarrativeJob: AskJooby is not available on this node; the cycle is stepped over.");
                }

                return 0;
            }

            var users = (dynamicEnvironment.AppSettings("CaseNarrativeUsers") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            var maximum = Setting("CaseNarrativeMaximumCases", 5);
            var written = 0;

            foreach (var user in users)
            {
                token.ThrowIfCancellationRequested();
                await PlatformHoldGate.WaitWithinRunAsync("CaseNarrativeJob:User", token).ConfigureAwait(false);

                try
                {
                    written += await NarrateForUserAsync(user, maximum, token).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    log.Error($"CaseNarrativeJob: narrating as '{user}' failed.", ex);
                }
            }

            return written;
        }

        public async Task<bool> StartedWithinAsync(TimeSpan interval, CancellationToken token = default)
        {
            var users = (dynamicEnvironment.AppSettings("CaseNarrativeUsers") ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            return await new AskJoobyAutomatedBudgetService(dbContext)
                .StartedWithinAsync(users, AskJoobyConversationOrigin.CaseNarrative, interval, token)
                .ConfigureAwait(false);
        }

        private async Task<int> NarrateForUserAsync(string user, int maximum, CancellationToken token)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user, token)
                .ConfigureAwait(false);

            if (tenant is null)
            {
                log.Warn($"CaseNarrativeJob: user '{user}' resolves to no tenant; skipped.");

                return 0;
            }

            var candidates = await new GetCaseNarrativeCandidatesQuery(dbContext)
                .ExecuteAsync(tenant.Value, user, 0, MaximumCandidates, token: token).ConfigureAwait(false);

            var repository = new CaseNoteRepository(dbContext, user);
            var written = 0;
            var attempts = 0;

            var budgetSettings = await AskJoobyAutomatedBudgetService
                .SnapshotAsync(settings, dynamicEnvironment, tenant.Value, token).ConfigureAwait(false);

            var budget = new AskJoobyAutomatedBudgetService(dbContext);
            var budgetIsDue = true;

            foreach (var candidate in candidates)
            {
                token.ThrowIfCancellationRequested();
                await PlatformHoldGate.WaitWithinRunAsync("CaseNarrativeJob:Candidate", token).ConfigureAwait(false);

                if (attempts >= maximum)
                {
                    break;
                }

                if (budgetIsDue)
                {
                    var state = await budget.CheckAsync(tenant.Value, AskJoobyConversationOrigin.CaseNarrative,
                        budgetSettings, token).ConfigureAwait(false);

                    if (state.Spent)
                    {
                        log.Warn(
                            $"CaseNarrativeJob: the daily budget for case narratives is spent for tenant {tenant.Value} ({state.Describe()}); no further narrative is started this cycle.");

                        break;
                    }

                    budgetIsDue = false;
                }

                if (!CaseNarrativePrompt.IsSafe(candidate.CaseKey, candidate.CaseKeyValue))
                {
                    log.Warn($"CaseNarrativeJob: case {candidate.CaseId} has a key that is not plain text; skipped.");

                    continue;
                }

                await using var held = await CaseNarrativeAdvisoryLock
                    .TryAcquireAsync(connectionString, $"CaseNarrative|{candidate.CaseId}", token)
                    .ConfigureAwait(false);

                if (held is null)
                {
                    continue;
                }

                NarrateOutcome result;

                try
                {
                    result = await NarrateAsync(dbContext, repository, user, candidate, false, token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (!token.IsCancellationRequested)
                {
                    log.Warn(
                        $"CaseNarrativeJob: the turn for case {candidate.CaseId} was cancelled before it answered; the cycle goes on to the next case.");

                    attempts++;
                    budgetIsDue = true;

                    continue;
                }

                if (result != NarrateOutcome.Skipped)
                {
                    attempts++;
                    budgetIsDue = true;
                }

                if (result == NarrateOutcome.Saved)
                {
                    written++;
                }
            }

            return written;
        }

        public async Task<CaseNarrativeRefreshOutcome> RefreshCaseAsync(string user, int caseId,
            CancellationToken token = default)
        {
            if (!agent.Available)
            {
                return CaseNarrativeRefreshOutcome.Unavailable;
            }

            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                connectionString, log);

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, user, token)
                .ConfigureAwait(false);

            if (tenant is null)
            {
                return CaseNarrativeRefreshOutcome.NotEligible;
            }

            var candidate = (await new GetCaseNarrativeCandidatesQuery(dbContext)
                .ExecuteAsync(tenant.Value, user, 0, 1, caseId, token).ConfigureAwait(false)).FirstOrDefault();

            if (candidate is null || !CaseNarrativePrompt.IsSafe(candidate.CaseKey, candidate.CaseKeyValue))
            {
                return CaseNarrativeRefreshOutcome.NotEligible;
            }

            var repository = new CaseNoteRepository(dbContext, user);

            if (await repository.ExistsFixedNarrativeByCaseIdAsync(caseId, token).ConfigureAwait(false))
            {
                return CaseNarrativeRefreshOutcome.Fixed;
            }

            await using var held = await CaseNarrativeAdvisoryLock
                .TryAcquireAsync(connectionString, $"CaseNarrative|{candidate.CaseId}", token)
                .ConfigureAwait(false);

            if (held is null)
            {
                return CaseNarrativeRefreshOutcome.Busy;
            }

            return await NarrateAsync(dbContext, repository, user, candidate, true, token).ConfigureAwait(false)
                   == NarrateOutcome.Saved
                ? CaseNarrativeRefreshOutcome.Written
                : CaseNarrativeRefreshOutcome.Failed;
        }

        private async Task<NarrateOutcome> NarrateAsync(DbContext dbContext, CaseNoteRepository repository, string user,
            GetCaseNarrativeCandidatesQueryDto candidate, bool force, CancellationToken token)
        {
            if (await repository.ExistsFixedNarrativeByCaseIdAsync(candidate.CaseId, token).ConfigureAwait(false))
            {
                if (log.IsDebugEnabled)
                {
                    log.Debug($"CaseNarrativeJob: case {candidate.CaseId} has a fixed narrative; stepped over.");
                }

                return NarrateOutcome.Skipped;
            }

            var caseKey = await new ArchiveKeyFieldResolver(dbContext,
                    ArchiveKeyFieldResolver.DeterministicEncryptor(dynamicEnvironment))
                .ResolveAsync(candidate.EntityAnalysisModelId, candidate.CaseKey, candidate.CaseKeyValue, token: token)
                .ConfigureAwait(false);

            var facts = await new GetCaseNarrativeFactsQuery(dbContext)
                .ExecuteAsync(candidate.EntityAnalysisModelId, caseKey.Predicate, candidate.CaseKey,
                    candidate.CaseKeyValue, token).ConfigureAwait(false);

            var hash = CaseNarrativeFacts.Hash(candidate, facts);
            var latest = await repository.GetLastNarrativeByCaseIdAsync(candidate.CaseId, token).ConfigureAwait(false);

            switch (force)
            {
                case false when latest?.FactsHash == hash:
                    return NarrateOutcome.Skipped;
                case false when failures.IsBackedOff(candidate.CaseId, hash):
                {
                    if (log.IsDebugEnabled)
                    {
                        log.Debug(
                            $"CaseNarrativeJob: case {candidate.CaseId} was refused or failed recently on these facts; stepped over until the back-off passes or the facts change.");
                    }

                    return NarrateOutcome.Skipped;
                }
            }

            var context = CaseNarrativePrompt.PageContext("narrative", candidate.CaseKey, candidate.CaseKeyValue,
                candidate.CaseId);

            var additions = await AskJoobyPromptAdditionLoader.LoadAsync(dbContext, candidate.TenantRegistryId, token)
                .ConfigureAwait(false);

            var guidance = additions.For(PromptAdditionScopes.Narrative);

            await dbContext.CloseAsync().ConfigureAwait(false);

            var slippage = settings is null
                ? CaseNarrativeText.DefaultSlippage
                : (await settings.SnapshotAsync(candidate.TenantRegistryId, token).ConfigureAwait(false))
                .Real("AskJoobyNarrativeLengthSlippage");

            CaseNarrativeAnswer? answer;
            string text;
            IReadOnlyList<string> problems;

            try
            {
                answer = await agent.AskAsync(user, PromptAdditionComposer.Append(CaseNarrativePrompt.Narrative,
                        guidance), context, AskJoobyConversationOrigin.CaseNarrative, token)
                    .ConfigureAwait(false);

                text = CaseNarrativeText.Clean(answer?.Text);
                problems = CaseNarrativeText.Problems(text, slippage);

                if (answer is not null && problems.Count > 0 && !string.IsNullOrWhiteSpace(text))
                {
                    answer = await agent.AskAsync(user,
                            PromptAdditionComposer.Append(CaseNarrativePrompt.Retry(problems), guidance), context,
                            AskJoobyConversationOrigin.CaseNarrative, token)
                        .ConfigureAwait(false);

                    text = CaseNarrativeText.Clean(answer?.Text);
                    problems = CaseNarrativeText.Problems(text, slippage);
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                failures.RecordFailure(candidate.CaseId, hash);

                throw;
            }

            if (answer is { Incomplete: true })
            {
                log.Warn(
                    $"CaseNarrativeJob: a run of the turn for case {candidate.CaseId} failed, so no narrative is written from it; the case is not tried again on these facts for a day unless they change or a refresh is asked for.");

                failures.RecordFailure(candidate.CaseId, hash);

                return NarrateOutcome.Failed;
            }

            if (answer is null || string.IsNullOrWhiteSpace(text))
            {
                log.Warn($"CaseNarrativeJob: AskJooby gave no narrative for case {candidate.CaseId}.");

                failures.RecordFailure(candidate.CaseId, hash);

                return NarrateOutcome.Failed;
            }

            if (problems.Count > 0)
            {
                log.Warn($"CaseNarrativeJob: the narrative for case {candidate.CaseId} was refused twice: " +
                         string.Join("; ", problems));

                failures.RecordFailure(candidate.CaseId, hash);

                return NarrateOutcome.Failed;
            }

            var saved = await repository.InsertNarrativeAsync(new CaseNote
            {
                Note = Clip(text),
                CaseKey = candidate.CaseKey,
                CaseKeyValue = candidate.CaseKeyValue,
                CaseId = candidate.CaseId,
                FactsHash = hash,
                PromptAdditionsHash = additions.HashFor(PromptAdditionScopes.Narrative),
                AskJoobyConversationId = answer.ConversationId
            }, force, token).ConfigureAwait(false);

            failures.Clear(candidate.CaseId, hash);

            return saved is not null ? NarrateOutcome.Saved : NarrateOutcome.Failed;
        }

        private static string Clip(string text)
        {
            var trimmed = text.Trim();

            return trimmed.Length > MaximumAnswerLength ? trimmed[..MaximumAnswerLength] : trimmed;
        }

        private int Setting(string name, int fallback)
        {
            return int.TryParse(dynamicEnvironment.AppSettings(name), out var parsed) && parsed > 0
                ? parsed
                : fallback;
        }
    }
}